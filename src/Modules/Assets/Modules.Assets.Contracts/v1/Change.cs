using System.Text.Json.Serialization;

namespace GhaylAssets.Modules.Assets.Contracts.v1;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record Change(string Code, int Version, string Action, string? Text = null,
    string? Location = null, DateOnly? Due = null);

public sealed record Movement(string Action, string Note, DateOnly? Due, Guid Actor, DateTimeOffset At);

public sealed record Document(string Name, string Location, string? Holder, string Status,
    DateOnly? Due, IReadOnlyList<Movement> History);
