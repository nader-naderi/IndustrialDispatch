using IndustrialDispatch.Simulation;
using System.Text.Json;
using Xunit;

namespace IndustrialDispatch.Tests;
public sealed class DepotGoalTests
{
    private static CampaignCatalog Load() => CampaignCatalog.Load(Path.Combine(AppContext.BaseDirectory, "Levels"));
    private static ContractSession Run(Contract c, bool singleLane = false)
    {
        var play = new ContractSession(c);
        foreach (var h in c.Hints)
            if (!singleLane || h.Y == 1) Assert.True(play.TryEdit(h.X,h.Y,h.Direction));
        play.ToggleRun();
        for (int tick=0;tick<c.TickLimit;tick++) play.Advance();
        return play;
    }

    [Fact]
    public void TotalCountCannotSubstituteForIndividualDepotQuotas()
    {
        var warehouse = Load()[5];
        var play = Run(warehouse, singleLane:true);
        Assert.Equal(24,play.World.Metrics.Delivered);
        Assert.True(play.World.Metrics.Delivered >= warehouse.DeliveryGoal);
        Assert.Equal(0,play.World.DeliveredAt(2,4));
        Assert.False(play.DepotGoalsMet);
        Assert.Equal(ContractPhase.Lost,play.Phase);
        Assert.True(play.World.Metrics.Conserved);
    }

    [Theory]
    [InlineData(5, ContractTheme.Warehouse, 2)]
    [InlineData(6, ContractTheme.City, 2)]
    [InlineData(7, ContractTheme.NightCity, 3)]
    public void NewContractHasThemeAndUniqueQuotasAndSolvesDeterministically(int index,ContractTheme theme,int count)
    {
        var contract=Load()[index];
        Assert.Equal(theme,contract.Theme);
        Assert.Equal(count,contract.DepotGoals.Count);
        var a=Run(contract); var b=Run(contract);
        Assert.Equal(ContractPhase.Won,a.Phase);
        Assert.Equal(3,a.Result!.Value.Stars);
        Assert.Equal(a.Result,b.Result);
        Assert.Equal(a.World.StateHash(),b.World.StateHash());
        Assert.Equal(a.World.Metrics.Delivered,contract.DepotGoals.Sum(g=>a.World.DeliveredAt(g.X,g.Y)));
        foreach(var goal in contract.DepotGoals)
        {
            Assert.True(a.World.DeliveredAt(goal.X,goal.Y)>=goal.Minimum);
            Assert.Equal(a.World.DeliveredAt(goal.X,goal.Y),b.World.DeliveredAt(goal.X,goal.Y));
        }
    }

    [Fact]
    public void LegacySaveUnlocksNewContractsWithoutSchemaMigration()
    {
        var catalog=Load(); var progress=new CampaignProgress();
        for(int i=0;i<5;i++) progress.Record(catalog[i].Id,Run(catalog[i]).Result!.Value);
        Assert.Equal(5,progress.FirstUnfinished(catalog));
        Assert.True(progress.IsUnlocked(catalog,5));
        Assert.False(progress.IsUnlocked(catalog,6));
    }

    [Theory]
    [InlineData(0,0,1)]
    [InlineData(2,0,0)]
    [InlineData(2,0,5)]
    [InlineData(30,0,1)]
    public void RejectsInvalidDepotQuota(int x,int y,int minimum)
    {
        string json=JsonSerializer.Serialize(new {
            id="bad",title="Bad",brief="Bad",deliveryGoal=4,tickLimit=20,goldTickTarget=18,beltBudget=4,
            scenario=new {name="Test",ticksPerSecond=8,sourcePeriod=2,rows=new[]{"R>X"}},
            depotGoals=new[]{new {x,y,minimum}}
        });
        Assert.Throws<InvalidDataException>(()=>Contract.Parse(json));
    }

    [Fact]
    public void RejectsDuplicateDepotQuota()
    {
        const string json="""
        {"id":"bad","title":"Bad","brief":"Bad","deliveryGoal":4,"tickLimit":20,"goldTickTarget":18,"beltBudget":4,"scenario":{"name":"Test","ticksPerSecond":8,"sourcePeriod":2,"rows":["R>X"]},"depotGoals":[{"x":2,"y":0,"minimum":1},{"x":2,"y":0,"minimum":1}]}
        """;
        Assert.Throws<InvalidDataException>(()=>Contract.Parse(json));
    }
}
