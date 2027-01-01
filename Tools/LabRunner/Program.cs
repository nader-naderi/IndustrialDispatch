using System.Diagnostics;
using System.Text.Json;
using IndustrialDispatch.Simulation;

try
{
    if (args.Length == 2 && args[0] == "--campaign")
    {
        var catalog = CampaignCatalog.Load(args[1]);
        var solved = new List<object>();
        foreach (Contract contract in catalog.Levels)
        {
            var play = new ContractSession(contract);
            foreach (RouteHint route in contract.Hints)
                if (!play.TryEdit(route.X, route.Y, route.Direction)) throw new InvalidOperationException($"Reference route rejected: {contract.Id}");
            play.ToggleRun();
            for (int i=0;i<contract.TickLimit;i++) play.Advance();
            if (play.Phase != ContractPhase.Won || !play.World.Metrics.Conserved)
                throw new InvalidOperationException($"Contract cannot be completed: {contract.Id}");
            solved.Add(new { id = contract.Id, result = play.Result, hash = play.World.StateHash(),
                conserved = play.World.Metrics.Conserved, blockedMoves = play.World.Metrics.BlockedMoves,
                depots = contract.DepotGoals.Select(goal => new {
                    goal.X, goal.Y, goal.Minimum, delivered = play.World.DeliveredAt(goal.X, goal.Y) }) });
        }
        Console.WriteLine(JsonSerializer.Serialize(solved, new JsonSerializerOptions { WriteIndented = true }));
        return 0;
    }
    if (args.Length != 2 || !int.TryParse(args[1], out int ticks) || ticks is < 1 or > 1000000)
    {
        Console.Error.WriteLine("Usage: LabRunner <scenario.json> <ticks:1–1000000> | LabRunner --campaign <levels folder>");
        return 2;
    }
    var world = new DispatchWorld(Scenario.Load(args[0]));
    var timer = Stopwatch.StartNew();
    for (int i = 0; i < ticks; i++)
    {
        world.Step();
        if (!world.Metrics.Conserved) throw new InvalidOperationException("Cargo conservation violated.");
    }
    timer.Stop();
    Console.WriteLine(JsonSerializer.Serialize(new
    {
        scenario = world.Name,
        metrics = world.Metrics,
        hash = world.StateHash(),
        elapsedMilliseconds = timer.Elapsed.TotalMilliseconds,
        ticksPerSecond = ticks / Math.Max(timer.Elapsed.TotalSeconds, 1e-9)
    }, new JsonSerializerOptions { WriteIndented = true }));
    return 0;
}
catch (Exception ex) when (ex is IOException or JsonException or InvalidOperationException)
{
    Console.Error.WriteLine(ex.Message);
    return 1;
}
