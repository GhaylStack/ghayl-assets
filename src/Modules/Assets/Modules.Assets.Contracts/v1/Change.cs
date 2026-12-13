using System.Text.Json.Serialization;

namespace GhaylAssets.Modules.Assets.Contracts.v1;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record Change(string Code, int Version, string Action, string? Text = null,
    string? Location = null, DateOnly? Due = null, string? Category = null, int? IntervalDays = null, Guid? OperationId = null);

public sealed record Movement(string Action, string Note, DateOnly? Due, Guid Actor, DateTimeOffset At, string? Location = null, string? Category = null, int? IntervalDays = null,
    string? PreviousHolder = null, string? Holder = null, string? ServiceType = null, Guid? Technician = null);

public sealed record Document(string Name, string Location, string? Holder, string Status,
    DateOnly? Due, IReadOnlyList<Movement> History, string? Category = null, string? Exception = null,
    int? IntervalDays = null, DateOnly? NextService = null, string? ServiceType = null, Guid? Technician = null);
