using GhaylAssets.Modules.Assets.Contracts.v1;

namespace GhaylAssets.Modules.Assets.Features.v1;

internal static class Rules
{
    private static readonly TimeZoneInfo Muscat = TimeZoneInfo.FindSystemTimeZoneById("Asia/Muscat");

    internal static DateOnly Today(DateTimeOffset instant) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, Muscat).DateTime);

    internal static string? Normalize(string? code)
    {
        var value = code?.Trim().ToUpperInvariant();
        return value is { Length: > 0 and <= 64 } && value.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_')
            ? value : null;
    }

    private static bool Valid(string? text) =>
        !string.IsNullOrWhiteSpace(text) && text.Length <= 160 && !text.Any(char.IsControl);

    internal static Document? Apply(Document? current, Change change, Guid actor, DateTimeOffset now)
    {
        var note = change.Text?.Trim() ?? string.Empty;
        if (current is null)
        {
            if (change.Action != "register" || !Valid(note) || !Valid(change.Location)) return null;
            return new Document(note, change.Location!.Trim(), null, "ready", null,
                [new Movement("register", note, null, actor, now)]);
        }

        if (current.History.Count >= 1000) return null;
        Document? next = change.Action switch
        {
            "issue" when current.Holder is null && current.Status == "ready" && Valid(note) =>
                current with { Holder = note },
            "checkin" when current.Holder is not null => current with { Holder = null },
            "corrective" or "preventive" when current.Status == "ready" &&
                change.Due is { Year: >= 1900 } && Valid(note) =>
                current with { Status = "scheduled", Due = change.Due },
            "intake" when current.Status == "scheduled" && current.Holder is null =>
                current with { Status = "workshop" },
            "finish" when current.Status == "workshop" && Valid(note) && now >= current.History[^1].At =>
                current with { Status = "ready", Due = null },
            _ => null
        };

        if (next is null) return null;
        var detail = change.Action is "checkin" or "intake" ? string.Empty : note;
        var movement = new Movement(change.Action, detail, next.Due, actor, now);
        return next with { History = [.. current.History, movement] };
    }
}
