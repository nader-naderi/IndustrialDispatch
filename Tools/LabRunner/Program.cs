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
            if (play.Phase != ContractPhase.Won || !play.World.Metrics.Conserved || !play.SourceGoalsMet)
                throw new InvalidOperationException($"Contract cannot be completed: {contract.Id}");
            var row=new Dictionary<string,object?> {["id"]=contract.Id,["result"]=play.Result,["hash"]=play.World.StateHash(),
                ["conserved"]=play.World.Metrics.Conserved,["blockedMoves"]=play.World.Metrics.BlockedMoves,
                ["depots"]=contract.DepotGoals.Select(goal=>new {goal.X,goal.Y,goal.Minimum,delivered=play.World.DeliveredAt(goal.X,goal.Y)})};
            if(contract.SourceGoals.Count>0)row["sources"]=contract.SourceGoals.Select(goal=>new {goal.X,goal.Y,goal.Minimum,delivered=play.World.SourceAt(goal.X,goal.Y).Delivered});
            solved.Add(row);
        }
        Console.WriteLine(JsonSerializer.Serialize(solved, new JsonSerializerOptions { WriteIndented = true }));
        return 0;
    }
    if(args.Length==3&&args[0]=="--compare"&&int.TryParse(args[2],out int comparisonTicks)&&comparisonTicks is >=1 and <=1000000)
    {
        var scenario=Scenario.Load(args[1]);
        var points=new List<(int X,int Y)>();
        var inspection=new DispatchWorld(scenario);
        for(int y=0;y<scenario.Height;y++)for(int x=0;x<scenario.Width;x++)
            if(inspection.TileAt(x,y).Kind==TileKind.Source)points.Add((x,y));
        object Run(ArbitrationPolicy policy)
        {
            var samples=new List<double>();
            DispatchWorld world=null!;
            // One fresh warmup, five fresh measured replicas. Both policies
            // do the same invariant check and use identical instrumented code.
            for(int trial=0;trial<6;trial++)
            {
                world=new DispatchWorld(scenario,policy);var clock=Stopwatch.StartNew();
                for(int t=0;t<comparisonTicks;t++){world.Step();if(!world.Metrics.Conserved)throw new InvalidOperationException("Cargo conservation violated.");}
                clock.Stop();if(trial>0)samples.Add(clock.Elapsed.TotalMilliseconds);
            }
            samples.Sort();
            var sources=points.Select(p=>world.SourceAt(p.X,p.Y)).ToArray();
            if(sources.Sum(s=>s.Spawned)!=world.Metrics.Spawned||sources.Sum(s=>s.Delivered)!=world.Metrics.Delivered||sources.Sum(s=>s.BlockedMoves)!=world.Metrics.BlockedMoves)
                throw new InvalidOperationException("Source accounting violated.");
            return new {policy=policy.ToString(),metrics=world.Metrics,hash=world.StateHash(),sources,
                deliverySpread=sources.Max(s=>s.Delivered)-sources.Min(s=>s.Delivered),
                medianElapsedMilliseconds=samples[2],minElapsedMilliseconds=samples[0],maxElapsedMilliseconds=samples[4]};
        }
        Console.WriteLine(JsonSerializer.Serialize(new{scenario=scenario.Name,ticks=comparisonTicks,sourcePeriod=scenario.SourcePeriod,
            trials=5,warmup=1,results=new[]{Run(ArbitrationPolicy.RowMajor),Run(ArbitrationPolicy.RoundRobin)}},new JsonSerializerOptions{WriteIndented=true}));
        return 0;
    }
    if (args.Length != 2 || !int.TryParse(args[1], out int ticks) || ticks is < 1 or > 1000000)
    {
        Console.Error.WriteLine("Usage: LabRunner <scenario.json> <ticks:1–1000000> | LabRunner --campaign <levels folder> | LabRunner --compare <scenario.json> <ticks>");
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
