using System.Diagnostics;
using System.Text.Json;
using IndustrialDispatch.Simulation;

try
{
    if (args.Length != 2 || !int.TryParse(args[1], out int ticks) || ticks is < 1 or > 1000000)
    {
        Console.Error.WriteLine("Usage: LabRunner <scenario.json> <ticks:1–1000000>");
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
