using System.Text.Json;
using IndustrialDispatch.Simulation;
using Xunit;

namespace IndustrialDispatch.Tests;
public sealed class RouteInspectionTests
{
    private static DispatchWorld World(params string[] rows) =>
        new(Scenario.Parse(JsonSerializer.Serialize(new {name="Route",ticksPerSecond=8,sourcePeriod=2,rows})));
    private static ContractSession First() =>
        new(CampaignCatalog.Load(Path.Combine(AppContext.BaseDirectory,"Levels"))[0]);

    [Theory]
    [InlineData("R>X",RouteEnd.Depot,2)]
    [InlineData("R.X",RouteEnd.Gap,1)]
    [InlineData("R#X",RouteEnd.Wall,1)]
    [InlineData("LX",RouteEnd.OffMap,1)]
    [InlineData("RRX",RouteEnd.Source,1)]
    [InlineData("R<X",RouteEnd.Loop,2)]
    public void TraceClassifiesEachEndpoint(string row, RouteEnd expected, int steps)
    {
        var world=World(row);
        var first=RouteInspection.Inspect(world)[0];
        Assert.Equal(expected,first.Status);
        Assert.Equal(steps,first.Steps);
        Assert.Equal(expected==RouteEnd.Depot,first.Connected);
    }

    [Fact] public void ClosedBeltCycleTerminatesWithoutChangingWorld()
    {
        var world=World("RvX",".^.");
        var hash=world.StateHash();
        var route=Assert.Single(RouteInspection.Inspect(world));
        Assert.Equal(RouteEnd.Loop,route.Status);
        Assert.Equal(new GridCell(1,0),route.End);
        Assert.Equal(hash,world.StateHash());
    }

    [Fact] public void RepairUpdatesCoverageWithoutConsumingTimeOrHints()
    {
        var play=First();
        Assert.Equal(0,RouteInspection.Inspect(play.World).Count(r=>r.Connected));
        foreach(var hint in play.Contract.Hints)
            Assert.True(play.TryEdit(hint.X,hint.Y,hint.Direction));
        Assert.All(RouteInspection.Inspect(play.World),r=>Assert.True(r.Connected));
        Assert.Equal(0,play.World.Metrics.Tick);
        Assert.Equal(0,play.HintsUsed);
    }

    [Fact] public void UndoRestoresStockAndTopologyWithoutDuplicateHistory()
    {
        var play=First();
        var hash=play.World.StateHash();
        Assert.True(play.TryEdit(4,1,Direction.East));
        Assert.True(play.TryEdit(4,1,Direction.East));
        Assert.Equal(1,play.EditRevision);
        Assert.True(play.Undo());
        Assert.False(play.CanUndo);
        Assert.Equal(hash,play.World.StateHash());
        Assert.Equal(play.Contract.BeltBudget,play.BeltsRemaining);
    }

    [Fact] public void UndoRestoresOriginalDirectionAndRemoval()
    {
        var play=First();
        Assert.True(play.TryEdit(2,1,Direction.North));
        Assert.True(play.TryEdit(2,1,null));
        Assert.True(play.Undo());
        Assert.Equal(new Tile(TileKind.Belt,Direction.North),play.World.TileAt(2,1));
        Assert.True(play.Undo());
        Assert.Equal(new Tile(TileKind.Belt,Direction.East),play.World.TileAt(2,1));
    }

    [Fact] public void UndoDoesNotCrossTickOrRefundHints()
    {
        var play=First();
        Assert.NotNull(play.RequestHint());
        Assert.True(play.TryEdit(4,1,Direction.East));
        Assert.True(play.Undo());
        Assert.Equal(1,play.HintsUsed);
        Assert.True(play.TryEdit(4,1,Direction.East));
        play.ToggleRun();
        Assert.False(play.Undo());
        play.Advance();
        play.ToggleRun();
        Assert.False(play.CanUndo);
        Assert.True(play.TryEdit(5,1,Direction.East));
        Assert.True(play.Undo());
        Assert.True(play.World.Metrics.Conserved);
    }

    [Fact] public void FailedEditsDoNotAddUndoEntries()
    {
        var play=First();
        Assert.Equal(EditResult.Locked,play.Edit(1,1,Direction.West));
        Assert.False(play.CanUndo);
        Assert.Equal(0,play.EditRevision);
    }

    [Fact] public void UndoHistoryIsBounded()
    {
        var play=First();
        for(int i=0;i<300;i++)
            Assert.True(play.TryEdit(2,1,i%2==0?Direction.North:Direction.South));
        int undone=0;
        while(play.Undo()) undone++;
        Assert.Equal(256,undone);
    }
}
