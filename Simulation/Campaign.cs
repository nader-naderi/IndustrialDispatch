using System.Text.Json;
using System.Text.Json.Serialization;

namespace IndustrialDispatch.Simulation;

public enum ContractTheme { Factory, Warehouse, City, NightCity }
public readonly record struct SourceGoal(int X, int Y, int Minimum);
public readonly record struct DepotGoal(int X, int Y, int Minimum);
public readonly record struct RouteHint(int X, int Y, Direction Direction);
public sealed class Contract
{
    private sealed record Dto(string? Id, string? Title, string? Brief, int DeliveryGoal, int TickLimit, int GoldTickTarget, int BeltBudget, JsonElement Scenario, RouteHint[]? Hints, ContractTheme Theme = ContractTheme.Factory, DepotGoal[]? DepotGoals = null, SourceGoal[]? SourceGoals = null);
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };
    public string Id { get; }
    public string Title { get; }
    public string Brief { get; }
    public int DeliveryGoal { get; }
    public int TickLimit { get; }
    public int GoldTickTarget { get; }
    public int BeltBudget { get; }
    public Scenario Scenario { get; }
    public IReadOnlyList<RouteHint> Hints { get; }
    public ContractTheme Theme { get; }
    public IReadOnlyList<DepotGoal> DepotGoals { get; }
    public IReadOnlyList<SourceGoal> SourceGoals { get; }

    private Contract(Dto dto, Scenario scenario)
    {
        Id = dto.Id!; Title = dto.Title!; Brief = dto.Brief!;
        DeliveryGoal = dto.DeliveryGoal; TickLimit = dto.TickLimit; GoldTickTarget = dto.GoldTickTarget; BeltBudget = dto.BeltBudget;
        Scenario = scenario; Hints = Array.AsReadOnly(dto.Hints ?? []);
        Theme = dto.Theme; DepotGoals = Array.AsReadOnly(dto.DepotGoals ?? []); SourceGoals=Array.AsReadOnly(dto.SourceGoals??[]);
    }
    public static Contract Load(string path) => Parse(File.ReadAllText(path));
    public static Contract Parse(string json)
    {
        Dto dto = JsonSerializer.Deserialize<Dto>(json, Options) ?? throw new InvalidDataException("Contract is required.");
        if (string.IsNullOrWhiteSpace(dto.Id) || dto.Id.Length > 40 || dto.Id.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-'))
            throw new InvalidDataException("Contract ID must be alphanumeric/dash, maximum 40.");
        if (string.IsNullOrWhiteSpace(dto.Title) || dto.Title.Length > 38 || string.IsNullOrWhiteSpace(dto.Brief) || dto.Brief.Length > 180)
            throw new InvalidDataException("Contract title and briefing are required and bounded.");
        if (dto.DeliveryGoal is < 1 or > 10000 || dto.TickLimit is < 1 or > 100000 || dto.BeltBudget is < 0 or > 10000 || dto.GoldTickTarget < 1 || dto.GoldTickTarget > dto.TickLimit)
            throw new InvalidDataException("Invalid contract constraints.");
        if (dto.Scenario.ValueKind != JsonValueKind.Object) throw new InvalidDataException("Scenario object is required.");
        Scenario scenario = Scenario.Parse(dto.Scenario.GetRawText());
        // Campaign boards must fit the current 14x8 presentation; the lab still supports 128x128.
        if (scenario.Width is > 14 || scenario.Height is > 8)
            throw new InvalidDataException("Campaign map exceeds 14x8.");
        var contract = new Contract(dto, scenario);
        var board = new ContractSession(contract);
        if (!Enum.IsDefined(dto.Theme) || contract.DepotGoals.Count > 3)
            throw new InvalidDataException("Invalid contract theme or more than three depot quotas.");
        var depots = new HashSet<(int,int)>();
        long minimumTotal = 0;
        foreach (var goal in contract.DepotGoals)
        {
            if (goal.Minimum <= 0 || !board.World.Contains(goal.X, goal.Y)
                || board.World.TileAt(goal.X, goal.Y).Kind != TileKind.Sink
                || !depots.Add((goal.X, goal.Y)))
                throw new InvalidDataException("Depot goals must reference unique sinks with positive minimums.");
            minimumTotal += goal.Minimum;
        }
        if (minimumTotal > contract.DeliveryGoal)
            throw new InvalidDataException("Depot minima cannot exceed the total delivery goal.");
        if(contract.SourceGoals.Count>3||contract.SourceGoals.Count>0&&contract.DepotGoals.Count>0)
            throw new InvalidDataException("A contract may have up to three source or depot quotas, not both.");
        var sources=new HashSet<(int,int)>();long sourceMinimum=0;
        foreach(var goal in contract.SourceGoals)
        {
            if(goal.Minimum<=0||!board.World.Contains(goal.X,goal.Y)||board.World.TileAt(goal.X,goal.Y).Kind!=TileKind.Source||!sources.Add((goal.X,goal.Y)))
                throw new InvalidDataException("Source goals must reference unique sources with positive minimums.");
            sourceMinimum+=goal.Minimum;
        }
        if(sourceMinimum>contract.DeliveryGoal)throw new InvalidDataException("Source minima cannot exceed total delivery goal.");
        var unique = new HashSet<(int, int)>();
        foreach (var hint in contract.Hints)
            if (!Enum.IsDefined(hint.Direction) || !unique.Add((hint.X,hint.Y)) || !board.TryEdit(hint.X, hint.Y, hint.Direction))
                throw new InvalidDataException("Hint references an invalid, fixed, duplicate or unaffordable cell.");
        return contract;
    }
}

public enum ContractPhase { Planning, Running, Paused, Won, Lost }
public enum EditResult { Accepted, Locked, OutOfBounds, BudgetExceeded, NotPlanning }
public readonly record struct ContractResult(int Score, int Stars, long Delivered, long Ticks, int BeltsUsed, int HintsUsed);

/// <summary>Game rules above the verified transport engine. All commands are deterministic.</summary>
public sealed class ContractSession
{
    private readonly Tile[] _initial;
    private readonly DispatchWorld _world;
    private readonly HashSet<(int,int)> _built = new();
    private readonly Stack<(int X,int Y,Direction? Before)> _undo = new();
    private const int UndoLimit = 256;
    public bool CanUndo => CanEdit && _undo.Count > 0;
    public int EditRevision { get; private set; }
    public Contract Contract { get; }
    public ContractPhase Phase { get; private set; } = ContractPhase.Planning;
    public IReadOnlyDispatchWorld World => _world;
    public int BeltsUsed => _built.Count;
    public int BeltsRemaining => Contract.BeltBudget - BeltsUsed;
    public int HintsUsed { get; private set; }
    public RouteHint? ActiveHint { get; private set; }
    public ContractResult? Result { get; private set; }
    public bool CanEdit => Phase is ContractPhase.Planning or ContractPhase.Paused;
    public bool DepotGoalsMet => Contract.DepotGoals.All(goal => _world.DeliveredAt(goal.X, goal.Y) >= goal.Minimum);
    public bool SourceGoalsMet => Contract.SourceGoals.All(goal=>_world.SourceAt(goal.X,goal.Y).Delivered>=goal.Minimum);
    public ContractSession(Contract contract)
    {
        Contract = contract ?? throw new ArgumentNullException(nameof(contract));
        _initial = contract.Scenario.CopyTiles();
        _world = new DispatchWorld(contract.Scenario);
    }
    public EditResult Edit(int x, int y, Direction? direction) => ApplyEdit(x,y,direction,remember:true);
    private EditResult ApplyEdit(int x, int y, Direction? direction, bool remember)
    {
        if (!CanEdit) return EditResult.NotPlanning;
        if (!_world.Contains(x,y)) return EditResult.OutOfBounds;
        var original = _initial[y * _world.Width + x];
        bool newBelt = original.Kind == TileKind.Floor && direction.HasValue;
        if (newBelt && !_built.Contains((x,y)) && BeltsRemaining == 0) return EditResult.BudgetExceeded;
        Tile before = _world.TileAt(x,y);
        if (!_world.TrySetBelt(x,y,direction)) return EditResult.Locked;
        if (before != _world.TileAt(x,y))
        {
            EditRevision++;
            if (remember)
            {
                // A bounded history, with no entries for held-button duplicate edits.
                if (_undo.Count >= UndoLimit)
                {
                    var newest = _undo.Take(UndoLimit-1).Reverse().ToArray();
                    _undo.Clear();
                    foreach (var entry in newest) _undo.Push(entry);
                }
                _undo.Push((x,y,before.Kind == TileKind.Belt ? before.Direction : null));
            }
        }
        if (newBelt) _built.Add((x,y)); else _built.Remove((x,y));
        if (ActiveHint is { } hint && hint.X == x && hint.Y == y && hint.Direction == direction) ActiveHint = null;
        return EditResult.Accepted;
    }
    public bool Undo()
    {
        if (!CanUndo) return false;
        var entry = _undo.Peek();
        if (ApplyEdit(entry.X,entry.Y,entry.Before,remember:false) != EditResult.Accepted)
            return false;
        _undo.Pop();
        return true;
    }
    public bool TryEdit(int x, int y, Direction? direction) => Edit(x,y,direction) == EditResult.Accepted;
    public bool ToggleRun()
    {
        if (Phase is ContractPhase.Won or ContractPhase.Lost) return false;
        Phase = Phase == ContractPhase.Running ? ContractPhase.Paused : ContractPhase.Running;
        return true;
    }
    public RouteHint? RequestHint()
    {
        if (!CanEdit) return null;
        if (ActiveHint is not null) return ActiveHint;
        foreach (var hint in Contract.Hints)
        {
            Tile current = _world.TileAt(hint.X, hint.Y);
            if (current.Kind != TileKind.Belt || current.Direction != hint.Direction)
            {
                HintsUsed++; return ActiveHint = hint;
            }
        }
        return null;
    }
    public void Advance()
    {
        if (Phase != ContractPhase.Running) return;
        Tick();
    }
    public bool SingleStep()
    {
        if (Phase is ContractPhase.Won or ContractPhase.Lost) return false;
        Phase = ContractPhase.Paused;
        Tick();
        return true;
    }
    private void Tick()
    {
        // Never undo changes across a simulation tick (cargo may have moved).
        _undo.Clear();
        _world.Step();
        var metrics = _world.Metrics;
        if (metrics.Delivered >= Contract.DeliveryGoal && DepotGoalsMet && SourceGoalsMet)
        {
            Phase = ContractPhase.Won;
            // Bronze = delivery goal; more stars reward time and independent planning.
            int stars = 1 + (metrics.Tick <= Contract.GoldTickTarget ? 1 : 0) + (HintsUsed == 0 ? 1 : 0);
            int score = Math.Max(0, 1000 + (int)(Contract.TickLimit - metrics.Tick) * 10 + BeltsRemaining * 25 - HintsUsed * 50);
            Result = new(score, stars, metrics.Delivered, metrics.Tick, BeltsUsed, HintsUsed);
        }
        else if (metrics.Tick >= Contract.TickLimit) Phase = ContractPhase.Lost;
    }
}

public sealed class CampaignCatalog
{
    private readonly Contract[] _levels;
    public IReadOnlyList<Contract> Levels { get; }
    private CampaignCatalog(Contract[] levels)
    {
        _levels = levels; Levels = Array.AsReadOnly(levels);
    }
    public static CampaignCatalog Load(string folder)
    {
        var levels = Directory.EnumerateFiles(folder, "*.json").OrderBy(p => p, StringComparer.Ordinal).Select(Contract.Load).ToArray();
        if (levels.Length is < 1 or > 32 || levels.Select(l => l.Id).Distinct(StringComparer.Ordinal).Count() != levels.Length)
            throw new InvalidDataException("Campaign requires 1–32 uniquely identified contracts.");
        return new CampaignCatalog(levels);
    }
    public int Count => _levels.Length;
    public Contract this[int index] => _levels[index];
}
