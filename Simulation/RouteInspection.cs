namespace IndustrialDispatch.Simulation;

public enum RouteEnd { Depot, Gap, Wall, OffMap, Source, Loop }
public readonly record struct GridCell(int X, int Y);
public readonly record struct SourceRoute(GridCell Source, GridCell End, RouteEnd Status, int Steps)
{
    public bool Connected => Status == RouteEnd.Depot;
}

/// <summary>Read-only topology inspection, independent of cargo occupancy or time.
/// A connected route is not a forecast of throughput or guaranteed victory.</summary>
public static class RouteInspection
{
    public static IReadOnlyList<SourceRoute> Inspect(IReadOnlyDispatchWorld world)
    {
        ArgumentNullException.ThrowIfNull(world);
        List<SourceRoute> results = [];
        for (int y=0;y<world.Height;y++)
        for (int x=0;x<world.Width;x++)
            if (world.TileAt(x,y).Kind == TileKind.Source)
                results.Add(Trace(world,new GridCell(x,y)));
        return results.AsReadOnly();
    }

    private static SourceRoute Trace(IReadOnlyDispatchWorld world, GridCell source)
    {
        HashSet<GridCell> visited = [source];
        GridCell cell = source;
        int steps = 0;
        while (true)
        {
            var tile = world.TileAt(cell.X,cell.Y);
            cell = tile.Direction switch
            {
                Direction.North => cell with {Y=cell.Y-1},
                Direction.East => cell with {X=cell.X+1},
                Direction.South => cell with {Y=cell.Y+1},
                Direction.West => cell with {X=cell.X-1},
                _ => throw new InvalidOperationException("Invalid route direction.")
            };
            steps++;
            if (!world.Contains(cell.X,cell.Y))
                return new(source,cell,RouteEnd.OffMap,steps);
            if (!visited.Add(cell))
                return new(source,cell,RouteEnd.Loop,steps);
            var end = world.TileAt(cell.X,cell.Y).Kind;
            if (end != TileKind.Belt)
                return new(source,cell,end switch
                {
                    TileKind.Sink => RouteEnd.Depot,
                    TileKind.Floor => RouteEnd.Gap,
                    TileKind.Wall => RouteEnd.Wall,
                    TileKind.Source => RouteEnd.Source,
                    _ => throw new InvalidOperationException("Invalid route tile.")
                },steps);
        }
    }
}
