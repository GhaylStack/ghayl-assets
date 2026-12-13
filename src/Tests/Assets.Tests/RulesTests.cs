using GhaylAssets.Modules.Assets.Contracts.v1;
using GhaylAssets.Modules.Assets.Features.v1;
using Xunit;

namespace Assets.Tests;

public sealed class RulesTests
{
    private static readonly Guid Actor = Guid.NewGuid();
    private static readonly DateTimeOffset Now = new(2026, 6, 9, 20, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 6, 10);

    [Fact]
    public void ScopeAndDate()
    {
        Assert.True(Records.Allowed("acme", "acme", Actor));
        Assert.False(Records.Allowed("acme", "globex", Actor));
        Assert.False(Records.Allowed("root", "root", Actor));
        Assert.False(Records.Allowed(null, null, Actor));
        Assert.False(Records.Allowed("acme", "acme", Guid.Empty));
        Assert.Equal(Today, Rules.Today(Now));
        Assert.Equal(Today.AddDays(-1), Rules.Today(Now.AddMinutes(-1)));
        Assert.Equal("LT-007", Rules.Normalize(" lt-007 "));
        Assert.Null(Rules.Normalize("a/b"));
    }

    [Fact]
    public void CustodySurvivesFaultAndServiceRequiresReturn()
    {
        var start = Rules.Apply(null, new Change("LT", 0, "register", "Laptop", "Muscat"), Actor, Now)!;
        var issue = new Change("LT", 1, "issue", "Staff-41");
        var held = Rules.Apply(start, issue, Actor, Now)!;
        Assert.Null(Rules.Apply(held, issue with { Text = "Staff-42" }, Actor, Now));
        var fault = Rules.Apply(held, new Change("LT", 2, "corrective", "Screen", Due: Today), Actor, Now)!;
        Assert.Equal("Staff-41", fault.Holder);
        var intake = new Change("LT", 4, "intake");
        Assert.Null(Rules.Apply(fault, intake, Actor, Now));
        var returned = Rules.Apply(fault, new Change("LT", 3, "checkin"), Actor, Now)!;
        var shop = Rules.Apply(returned, intake, Actor, Now)!;
        Assert.Null(Rules.Apply(shop, issue, Actor, Now));
        var finish = new Change("LT", 5, "finish", "Screen replaced");
        Assert.Null(Rules.Apply(shop, finish with { Text = "" }, Actor, Now));
        Assert.Null(Rules.Apply(shop, finish, Actor, Now.AddDays(-1)));
        var closer = Guid.NewGuid();
        var ready = Rules.Apply(shop, finish, closer, Now)!;
        var completion = ready.History[^1];
        Assert.Equal(closer, completion.Actor);
        Assert.Equal(Actor, completion.Technician);
        Assert.Equal("corrective", completion.ServiceType);
        Assert.Equal(Today, completion.Due);
        Assert.Null(ready.Technician);
        Assert.Null(ready.ServiceType);
        Assert.Null(Rules.Apply(ready, finish, Actor, Now));
        Assert.Null(ready.Due);
        Assert.Equal("ready", ready.Status);
        Assert.Equal(6, ready.History.Count);
    }

    [Fact]
    public void TransferAndInventoryAreAuditedAndRetirementIsFinal()
    {
        var start = Rules.Apply(null, new("LT", 0, "register", "Laptop", "Office", Category: "IT"), Actor, Now)!;
        var moved = Rules.Apply(start, new("LT", 1, "move", Location: "Store"), Actor, Now)!;
        Assert.Equal("Office", moved.History[0].Location);
        Assert.Equal("Store", moved.Location);
        var held = Rules.Apply(moved, new("LT", 2, "issue", "Ali"), Actor, Now)!;
        Assert.Null(Rules.Apply(held, new("LT", 3, "transfer", " ali "), Actor, Now));
        var sent = Rules.Apply(held, new("LT", 3, "transfer", "Sara"), Actor, Now)!;
        Assert.Equal("Sara", sent.Holder);
        Assert.Equal("Ali", sent.History[^2].Note);
        var retire = new Change("LT", 4, "retire", "End of life");
        Assert.Null(Rules.Apply(sent, retire, Actor, Now));
        var returned = Rules.Apply(sent, new("LT", 4, "checkin"), Actor, Now)!;
        var missing = Rules.Apply(returned, new("LT", 5, "missing", "Shelf empty"), Actor, Now)!;
        Assert.Null(Rules.Apply(missing, new("LT", 6, "issue", "Ali"), Actor, Now));
        var found = Rules.Apply(missing, new("LT", 6, "found", "Located"), Actor, Now)!;
        var retired = Rules.Apply(found, retire, Actor, Now)!;
        Assert.Equal("retired", retired.Status);
        Assert.Null(Rules.Apply(retired, new("LT", 8, "issue", "Ali"), Actor, Now));
        Assert.All(retired.History, movement => Assert.Equal(Actor, movement.Actor));
    }

    [Fact]
    public void PreventiveRecurrenceUsesLocalCompletionDate()
    {
        var start = Rules.Apply(null, new("LT", 0, "register", "Laptop", "Office"), Actor, Now)!;
        var plan = new Change("LT", 1, "plan", Due: Today, IntervalDays: 30);
        Assert.Null(Rules.Apply(start, plan with { IntervalDays = 0 }, Actor, Now));
        var planned = Rules.Apply(start, plan, Actor, Now)!;
        var scheduled = Rules.Apply(planned, new("LT", 2, "preventive", "Inspect", Due: Today), Actor, Now)!;
        var shop = Rules.Apply(scheduled, new("LT", 3, "intake"), Actor, Now)!;
        var done = Rules.Apply(shop, new("LT", 4, "finish", "Done"), Actor, Now.AddDays(1))!;
        Assert.Equal(Today.AddDays(31), done.NextService);
        Assert.Null(Rules.Apply(done, new("LT", 5, "cancelPlan"), Actor, Now.AddDays(1))!.NextService);
    }

    [Fact]
    public void ReturnAfterMovementOneThousandRemainsPossible()
    {
        var start = Rules.Apply(null, new("LT", 0, "register", "Laptop", "Store"), Actor, Now)!;
        var full = start with { History = Enumerable.Repeat(start.History[0], 999).ToArray() };
        var issued = Rules.Apply(full, new("LT", 999, "issue", "Staff"), Actor, Now)!;
        var returned = Rules.Apply(issued, new("LT", 1000, "checkin"), Actor, Now)!;
        Assert.Equal(1001, returned.History.Count);
        Assert.Null(returned.Holder);
        Assert.Equal("Staff", returned.History[^1].PreviousHolder);
    }
}
