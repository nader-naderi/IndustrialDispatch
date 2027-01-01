using System.Text.Json;
using IndustrialDispatch.Simulation;
using Xunit;

namespace IndustrialDispatch.Tests;
public class DispatchTests
{
    private static Scenario Level(int period, params string[] rows) =>
        Scenario.Parse(JsonSerializer.Serialize(new { name = "Test", ticksPerSecond = 8, sourcePeriod = period, rows }));
    private static DispatchWorld Run(Scenario scenario, int ticks)
    {
        var world = new DispatchWorld(scenario);
        for (int i = 0; i < ticks; i++) { world.Step(); Assert.True(world.Metrics.Conserved); }
        return world;
    }

    [Fact] public void LaneTransfersExactlyOneCellPerTick()
    {
        var world = new DispatchWorld(Level(1, "R>X"));
        world.Step();
        Assert.Equal(1, world.CargoAt(0, 0)); Assert.Equal(0, world.CargoAt(1, 0));
        world.Step();
        Assert.Equal(1, world.CargoAt(1, 0)); Assert.Equal(2, world.CargoAt(0, 0));
        world.Step();
        Assert.Equal(1, world.Metrics.Delivered); Assert.Equal(2, world.CargoAt(0, 0));
        Assert.True(world.Metrics.Conserved);
    }

    [Fact] public void EmptyFloorBlocksCargoUntilRepaired()
    {
        var world = Run(Level(1, "R.X"), 12);
        Assert.Equal(0, world.Metrics.Delivered); Assert.Equal(1, world.Metrics.InTransit);
        Assert.True(world.TrySetBelt(1, 0, Direction.East));
        world.Step(); world.Step();
        Assert.Equal(1, world.Metrics.Delivered);
    }

    [Fact] public void ContentionUsesRowMajorPriorityAndNeverDuplicates()
    {
        var world = Run(Level(1, ".D.", "R>X"), 2);
        Assert.Equal(1, world.CargoAt(1, 1));
        Assert.Equal(2, world.CargoAt(0, 1));
        Assert.True(world.Metrics.Conserved);
        Assert.Equal(1, world.Metrics.BlockedMoves);
    }

    [Fact] public void OneSinkAcceptsAtMostOneDeliveryPerTick()
    {
        var world = Run(Level(1, ".D.", "RX."), 2);
        Assert.Equal(1, world.Metrics.Delivered); Assert.Equal(2, world.CargoAt(0, 1));
        Assert.True(world.Metrics.Conserved);
    }

    [Fact] public void CannotEditFixedOrOccupiedTiles()
    {
        var world = Run(Level(1, "R>X#"), 2);
        Assert.False(world.TrySetBelt(0, 0, Direction.East));
        Assert.False(world.TrySetBelt(2, 0, Direction.East));
        Assert.False(world.TrySetBelt(3, 0, Direction.East));
        Assert.False(world.TrySetBelt(-1, 0, Direction.East));
        Assert.False(world.TrySetBelt(1, 0, null));
        Assert.False(world.TrySetBelt(1, 0, (Direction)99));
        Assert.True(world.TrySetBelt(1, 0, Direction.East));
    }

    [Fact] public void BackflowIntoSourceDoesNotLoseCargo()
    {
        var world = Run(Level(1, "R<v", ".>^", "X.."), 300);
        Assert.True(world.Metrics.Conserved);
        Assert.Equal(0, world.Metrics.Delivered);
        Assert.True(world.Metrics.BlockedMoves > 0);
    }

    [Fact] public void OutOfBoundsDoesNotLoseCargo()
    {
        var world = Run(Level(1, "LX"), 100);
        Assert.Equal(0, world.Metrics.Delivered);
        Assert.Equal(1, world.Metrics.InTransit);
        Assert.Equal(99, world.Metrics.BlockedMoves);
    }

    [Fact] public void RepairConvertsBrokenTopologyToBaseline()
    {
        var world = new DispatchWorld(Scenario.Load(Path.Combine(AppContext.BaseDirectory, "Scenarios", "repair.json")));
        Assert.True(world.TrySetBelt(4, 1, Direction.East));
        Assert.True(world.TrySetBelt(5, 1, Direction.East));
        Assert.True(world.TrySetBelt(5, 3, Direction.East));
        var baseline = new DispatchWorld(Scenario.Load(Path.Combine(AppContext.BaseDirectory, "Scenarios", "parallel.json")));
        for (int i = 0; i < 1000; i++) { world.Step(); baseline.Step(); }
        Assert.Equal(baseline.StateHash(), world.StateHash());
        Assert.True(world.Metrics.Delivered > 0);
    }

    [Fact] public void IdenticalRandomEditStreamsAreReproducible()
    {
        var scenario = Scenario.Load(Path.Combine(AppContext.BaseDirectory, "Scenarios", "junction.json"));
        var a = new DispatchWorld(scenario); var b = new DispatchWorld(scenario);
        var random = new Random(111);
        for (int i = 0; i < 2000; i++)
        {
            int x = random.Next(a.Width), y = random.Next(a.Height), brush = random.Next(5);
            Direction? direction = brush == 4 ? null : (Direction)brush;
            Assert.Equal(a.TrySetBelt(x, y, direction), b.TrySetBelt(x, y, direction));
            a.Step(); b.Step();
            Assert.True(a.Metrics.Conserved);
        }
        Assert.Equal(a.StateHash(), b.StateHash());
    }

    [Fact] public void SourceCadenceIsDataDriven()
    {
        var world = Run(Level(4, "R>X"), 3);
        Assert.Equal(0, world.Metrics.Spawned);
        world.Step(); Assert.Equal(1, world.Metrics.Spawned);
    }

    [Theory]
    [InlineData("parallel.json")]
    [InlineData("junction.json")]
    [InlineData("repair.json")]
    public void PackagedScenarioReplaysExactly(string file)
    {
        var scenario = Scenario.Load(Path.Combine(AppContext.BaseDirectory, "Scenarios", file));
        var first = Run(scenario, 5000); var second = Run(scenario, 5000);
        Assert.Equal(first.Metrics, second.Metrics);
        Assert.Equal(first.StateHash(), second.StateHash());
        Assert.True(first.Metrics.Spawned > 0);
    }

    [Theory]
    [InlineData("parallel.json", 9992, 0, "17fc8feda935c863a5118781397fc3c1108bb38a211ad2fe92cca5a44d04fc0a")]
    [InlineData("junction.json", 4995, 54959, "757d03894600f350049d3a6591101db6b680fced7c0256b8c4a6c42fdc946816")]
    [InlineData("repair.json", 0, 69959, "4aa7b355494c8012d8d04ae2739afc06b984bc53c3710d370bd7753c5170cf81")]
    public void ReferenceExperimentsMatchGoldenHashes(string file, long delivered, long blocked, string hash)
    {
        var world = Run(Scenario.Load(Path.Combine(AppContext.BaseDirectory, "Scenarios", file)), 10000);
        Assert.Equal(delivered, world.Metrics.Delivered);
        Assert.Equal(blocked, world.Metrics.BlockedMoves);
        Assert.Equal(hash, world.StateHash());
    }

    [Theory]
    [InlineData("R?X")]
    [InlineData("R.")]
    [InlineData(".X")]
    [InlineData("")]
    public void RejectsInvalidMaps(string row) => Assert.Throws<InvalidDataException>(() => Level(1, row));

    [Fact] public void RejectsRaggedRows() => Assert.Throws<InvalidDataException>(() => Level(1, "R>X", ".."));
    [Fact] public void RejectsInvalidCadence() => Assert.Throws<InvalidDataException>(() => Level(0, "R>X"));
    [Fact] public void RejectsUnknownJsonFields() => Assert.Throws<JsonException>(() => Scenario.Parse("{\"name\":\"x\",\"ticksPerSecond\":8,\"sourcePeriod\":2,\"rows\":[\"RX\"],\"typo\":1}"));
    [Fact] public void HashIncludesTopologyAndProgress()
    {
        var first = new DispatchWorld(Level(1, "R.X"));
        var second = new DispatchWorld(Level(1, "R.X"));
        Assert.Equal(first.StateHash(), second.StateHash());
        second.TrySetBelt(1, 0, Direction.East);
        Assert.NotEqual(first.StateHash(), second.StateHash());
        first.Step(); Assert.NotEqual(first.StateHash(), new DispatchWorld(Level(1, "R.X")).StateHash());
    }
}
