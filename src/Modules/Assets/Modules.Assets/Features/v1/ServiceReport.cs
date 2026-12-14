using GhaylAssets.Modules.Assets.Contracts.v1;

namespace GhaylAssets.Modules.Assets.Features.v1;

internal sealed record ServiceInterval(string Kind, DateTimeOffset Start, DateTimeOffset? End);
internal sealed record ServiceSummary(bool Complete, DateTimeOffset? Start = null, DateTimeOffset? End = null,
    decimal? CustodyHours = null, decimal? WorkshopHours = null, decimal? Utilization = null,
    IReadOnlyDictionary<string, decimal>? Totals = null, IReadOnlyList<ServiceInterval>? Intervals = null,
    bool MoreIntervals = false, int? ChargeCount = null,
    int? CompletedCorrectiveRepairs = null, decimal? MeanCorrectiveRepairHours = null);

// Consume an ordered journal prefix, keeping only the last 100 intervals in memory.
// A holder is a custody proxy, not a measurement of actual equipment operation.
internal sealed class ServiceReport
{
    private readonly Dictionary<string, decimal> _totals = new(StringComparer.Ordinal);
    private readonly Queue<ServiceInterval> _intervals = new();
    private int _sequence;
    private int _chargeCount;
    private DateTimeOffset _start;
    private DateTimeOffset _last;
    private DateTimeOffset? _issued;
    private DateTimeOffset? _intake;
    private bool _retired;
    private bool _more;
    private long _custody;
    private long _workshop;
    private string? _intakeType;
    private long _correctiveTicks;
    private int _completedCorrective;
    private bool _typesComplete = true;

    internal bool TryAppend(int sequence, Movement? item)
    {
        if (item is null || _retired || sequence != _sequence + 1 || item.At == default ||
            item.At < _last || item.Actor == Guid.Empty || string.IsNullOrEmpty(item.Action) ||
            (sequence == 1) != (item.Action == "register") ||
            (item.Action == "charge") != (item.Charge is not null)) return false;
        switch (item.Action)
        {
            case "register":
                _start = item.At;
                break;
            case "issue" when _issued is null && _intake is null:
                _issued = item.At;
                break;
            case "transfer" when _issued is not null:
                break;
            case "checkin" when _issued is { } issued:
                _custody += Close("custody", issued, item.At);
                _issued = null;
                break;
            case "intake" when _issued is null && _intake is null:
                _intake = item.At;
                _intakeType = item.ServiceType;
                break;
            case "charge" when _intake is not null && item.Charge is { } line && Rules.ValidCharge(line):
                var value = Rules.LineTotal(line);
                if (value <= 0) return false;
                _totals[line.Currency] = _totals.GetValueOrDefault(line.Currency) + value;
                _chargeCount++;
                break;
            case "finish" when _intake is { } intake:
                var ticks = Close("workshop", intake, item.At);
                _workshop += ticks;
                // A legacy or conflicting pair makes the denominator unknown.
                if (_intakeType != item.ServiceType || _intakeType is not ("corrective" or "preventive"))
                    _typesComplete = false;
                else if (_intakeType == "corrective")
                {
                    _correctiveTicks += ticks;
                    _completedCorrective++;
                }
                _intakeType = null;
                _intake = null;
                break;
            case "retire" when _issued is null && _intake is null:
                _retired = true;
                break;
            case "corrective" or "preventive" or "move" or "classify" or "missing" or "found" or "plan" or "cancelPlan":
                break;
            default:
                return false;
        }
        _last = item.At;
        _sequence++;
        return true;
    }

    private long Close(string kind, DateTimeOffset from, DateTimeOffset until)
    {
        if (_intervals.Count == 100)
        {
            _intervals.Dequeue();
            _more = true;
        }
        _intervals.Enqueue(new ServiceInterval(kind, from, until));
        return (until - from).Ticks;
    }

    internal ServiceSummary Snapshot(int version, DateTimeOffset now, bool showCosts)
    {
        if (_sequence == 0 || version != _sequence || now < _last) return new(false);
        var end = _retired ? _last : now;
        var elapsed = (end - _start).Ticks;
        var custody = _custody + (_issued is { } issued ? (end - issued).Ticks : 0);
        var workshop = _workshop + (_intake is { } intake ? (end - intake).Ticks : 0);
        var periods = _intervals.ToList();
        if (_issued.HasValue) periods.Add(new("custody", _issued.Value, null));
        if (_intake.HasValue) periods.Add(new("workshop", _intake.Value, null));
        periods.Reverse();
        return new(true, _start, end,
            decimal.Round((decimal)custody / TimeSpan.TicksPerHour, 4),
            decimal.Round((decimal)workshop / TimeSpan.TicksPerHour, 4),
            elapsed == 0 ? null : decimal.Round(100m * custody / elapsed, 2),
            showCosts ? new Dictionary<string, decimal>(_totals, StringComparer.Ordinal) : null,
            periods.Take(100).ToArray(), _more || periods.Count > 100, showCosts ? _chargeCount : null,
            _typesComplete ? _completedCorrective : null,
            _typesComplete && _completedCorrective > 0
                ? decimal.Round((decimal)_correctiveTicks / TimeSpan.TicksPerHour / _completedCorrective, 4)
                : null);
    }
}
