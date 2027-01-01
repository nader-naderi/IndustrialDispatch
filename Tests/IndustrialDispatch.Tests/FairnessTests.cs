using IndustrialDispatch.Simulation;
using Xunit;

namespace IndustrialDispatch.Tests;
public sealed class FairnessTests
{
    private static Scenario Junction()=>Scenario.Load(Path.Combine(AppContext.BaseDirectory,"Scenarios","junction.json"));
    private static DispatchWorld Run(ArbitrationPolicy policy,int ticks=1000)
    {
        var w=new DispatchWorld(Junction(),policy);
        for(int i=0;i<ticks;i++){w.Step();Assert.True(w.Metrics.Conserved);}
        return w;
    }
    [Theory]
    [InlineData(ArbitrationPolicy.RowMajor)]
    [InlineData(ArbitrationPolicy.RoundRobin)]
    public void PerSourceConservationAndPressure(ArbitrationPolicy policy)
    {
        var w=Run(policy);
        var a=w.SourceAt(1,1);var b=w.SourceAt(1,3);
        Assert.Equal(w.Metrics.Spawned,a.Spawned+b.Spawned);
        Assert.Equal(w.Metrics.Delivered,a.Delivered+b.Delivered);
        Assert.Equal(w.Metrics.InTransit,a.InTransit+b.InTransit);
        Assert.Equal(w.Metrics.BlockedMoves,a.BlockedMoves+b.BlockedMoves);
        Assert.True(a.MaxConsecutiveWait>0||b.MaxConsecutiveWait>0);
    }
    [Fact]
    public void RotatingGrantMakesProgressForBothAndKeepsThroughput()
    {
        var row=Run(ArbitrationPolicy.RowMajor);var fair=Run(ArbitrationPolicy.RoundRobin);
        var rowA=row.SourceAt(1,1);var rowB=row.SourceAt(1,3);
        var fairA=fair.SourceAt(1,1);var fairB=fair.SourceAt(1,3);
        Assert.True(Math.Abs(fairA.Delivered-fairB.Delivered)<Math.Abs(rowA.Delivered-rowB.Delivered));
        Assert.True(fairA.Delivered>100&&fairB.Delivered>100);
        Assert.InRange(fair.Metrics.Delivered,row.Metrics.Delivered-2,row.Metrics.Delivered+2);
        Assert.Equal(fair.StateHash(),Run(ArbitrationPolicy.RoundRobin).StateHash());
    }
    [Fact]
    public void WaitTracksCurrentCargoNotAnEmptyCell()
    {
        var w=new DispatchWorld(Scenario.Parse("""{"name":"blocked","ticksPerSecond":8,"sourcePeriod":1,"rows":["R.X"]}"""));
        w.Step();w.Step();w.Step();Assert.Equal(2,w.WaitAt(0,0));
        Assert.True(w.TrySetBelt(1,0,Direction.East));w.Step();
        Assert.Equal(0,w.WaitAt(1,0));
        Assert.Equal(0,w.WaitAt(0,0)); // newly spawned freight, not old pressure
        Assert.Equal(2,w.SourceAt(0,0).MaxConsecutiveWait);
    }
    [Fact]
    public void FairContractHasSourceQuotasAndOldProgressUnlocksIt()
    {
        var c=CampaignCatalog.Load(Path.Combine(AppContext.BaseDirectory,"Levels"));
        var level=c[8];Assert.Equal(ArbitrationPolicy.RoundRobin,level.Scenario.Policy);Assert.Equal(2,level.SourceGoals.Count);
        var p=new CampaignProgress();for(int i=0;i<8;i++)p.Record(c[i].Id,new ContractResult(1000,3,20,30,3,0));
        Assert.Equal(8,p.FirstUnfinished(c));
        var n=new CampaignNavigation(c,p);n.Focus(1);n.Activate();Assert.Equal(8,n.Selection);
        n.MovePage(-1);Assert.Equal(0,n.Selection);n.MovePage(1);Assert.Equal(8,n.Selection);
        Assert.Equal(new MenuDecision(MenuAction.StartContract,8),n.Activate());
    }
    [Fact]
    public void AggregateTotalIsInsufficientWhenSourceQuotaMissed()
    {
        // The lower source is intentionally blocked and upper can hit the total;
        // source A and B each own half of the aggregate target.
        var c=Contract.Parse("""
        {"id":"quota","title":"Quota","brief":"Split cargo","deliveryGoal":4,"tickLimit":20,"goldTickTarget":15,"beltBudget":0,
        "scenario":{"name":"quota","ticksPerSecond":8,"sourcePeriod":1,"rows":["R>X","R.."]},
        "sourceGoals":[{"x":0,"y":0,"minimum":2},{"x":0,"y":1,"minimum":2}]}
        """);
        var play=new ContractSession(c);play.ToggleRun();
        for(int i=0;i<20;i++)play.Advance();
        Assert.True(play.World.Metrics.Delivered>=4);Assert.False(play.SourceGoalsMet);Assert.Equal(ContractPhase.Lost,play.Phase);
    }
    [Theory]
    [InlineData(2,0,1)]
    [InlineData(0,0,0)]
    [InlineData(0,0,5)]
    public void SourceQuotasAreValidated(int x,int y,int minimum)
    {
        var json=System.Text.Json.JsonSerializer.Serialize(new {id="test",title="Test",brief="Test",deliveryGoal=4,tickLimit=20,goldTickTarget=15,beltBudget=0,
            scenario=new {name="Test",ticksPerSecond=8,sourcePeriod=1,rows=new[]{"R>X"}},sourceGoals=new[]{new {x,y,minimum}}});
        Assert.Throws<InvalidDataException>(()=>Contract.Parse(json));
    }
}
