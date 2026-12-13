using GhaylAssets.Modules.Assets.Contracts.v1;

namespace GhaylAssets.Modules.Assets.Features.v1;

internal static class Rules
{
    private static readonly TimeZoneInfo Muscat = TimeZoneInfo.FindSystemTimeZoneById("Asia/Muscat");

    internal static DateOnly Today(DateTimeOffset instant) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, Muscat).DateTime);

    internal static string? Normalize(string? code)
    {
        var value = code?.Trim();
        return value is { Length: > 0 and <= 64 } && value.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_')
            ? value.ToUpperInvariant() : null;
    }

    private static bool Valid(string? text) =>
        !string.IsNullOrWhiteSpace(text) && text.Length <= 160 && !text.Any(char.IsControl);

    internal static Document? Apply(Document? current, Change change, Guid actor, DateTimeOffset now)
    {
        var note = change.Text?.Trim() ?? string.Empty;
        if (change.Category is not null && !Valid(change.Category)) return null;
        if (current is null)
        {
            if (change.Action != "register" || !Valid(note) || !Valid(change.Location)) return null;
            return new Document(note, change.Location!.Trim(), null, "ready", null,
                [new Movement("register", note, null, actor, now, change.Location.Trim(), change.Category?.Trim())],
                change.Category?.Trim());
        }

        if (current.Status == "retired" || now < current.History[^1].At) return null;
        if (current.Exception is not null && change.Action is "issue" or "transfer" or "intake" or "finish") return null;
        Document? next = change.Action switch
        {
            "transfer" when current.Holder is not null && current.Status == "ready" && Valid(note) &&
                !string.Equals(current.Holder, note, StringComparison.OrdinalIgnoreCase) => current with { Holder = note },
            "move" when current.Status != "workshop" && Valid(change.Location) && change.Location!.Trim() != current.Location =>
                current with { Location = change.Location.Trim() },
            "classify" when change.Category is not null && change.Category.Trim() != current.Category =>
                current with { Category = change.Category.Trim() },
            "missing" when current.Exception is null && Valid(note) => current with { Exception = note },
            "found" when current.Exception is not null && Valid(note) => current with { Exception = null },
            "retire" when current.Status == "ready" && current.Holder is null && current.Exception is null && Valid(note) =>
                current with { Status = "retired", IntervalDays = null, NextService = null },
            "plan" when change.IntervalDays is >= 1 and <= 3650 && change.Due is { Year: >= 1900 and <= 9998 } =>
                current with { IntervalDays = change.IntervalDays, NextService = change.Due },
            "cancelPlan" when current.IntervalDays is not null => current with { IntervalDays = null, NextService = null },
            "issue" when current.Holder is null && current.Status == "ready" && Valid(note) =>
                current with { Holder = note },
            "checkin" when current.Holder is not null => current with { Holder = null },
            "corrective" or "preventive" when current.Status == "ready" &&
                change.Due is { Year: >= 1900 } && Valid(note) =>
                current with { Status = "scheduled", Due = change.Due, ServiceType = change.Action },
            "intake" when current.Status == "scheduled" && current.Holder is null =>
                current with { Status = "workshop", Technician = actor },
            "finish" when current.Status == "workshop" && Valid(note) && now >= current.History[^1].At =>
                current with
                {
                    Status = "ready", Due = null, ServiceType = null, Technician = null,
                    NextService = current.IntervalDays is int days &&
                        current.ServiceType == "preventive"
                        ? Today(now).AddDays(days) : current.NextService
                },
            _ => null
        };

        if (next is null) return null;
        var detail = change.Action is "checkin" or "intake" or "plan" or "cancelPlan" or "move" or "classify" ? string.Empty : note;
        // Completion clears the live ticket, but the journal must still identify the work and its original technician.
        var service = change.Action == "finish" ? current : next;
        var movement = new Movement(change.Action, detail, change.Action == "plan" ? next.NextService : service.Due,
            actor, now, next.Location, next.Category, next.IntervalDays, current.Holder, next.Holder,
            service.ServiceType, service.Technician);
        return next with { History = [.. current.History, movement] };
    }
}
