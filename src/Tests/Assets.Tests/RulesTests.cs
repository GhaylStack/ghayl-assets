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
        var ready = Rules.Apply(shop, finish, Actor, Now)!;
        Assert.Null(Rules.Apply(ready, finish, Actor, Now));
        Assert.Null(ready.Due);
        Assert.Equal("ready", ready.Status);
        Assert.Equal(6, ready.History.Count);
    }
}
