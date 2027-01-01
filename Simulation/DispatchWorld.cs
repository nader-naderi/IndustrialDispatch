using System.Security.Cryptography;

namespace IndustrialDispatch.Simulation;

public readonly record struct DispatchMetrics(long Tick, long Spawned, long Delivered, int InTransit, long BlockedMoves)
{
    public bool Conserved => Spawned == Delivered + InTransit;
}

public readonly record struct SourceMetrics(int X, int Y, long Spawned, long Delivered, long BlockedMoves, long MaxConsecutiveWait)
{
    public long InTransit => Spawned - Delivered;
}

public interface IReadOnlyDispatchWorld
{
    int Width { get; }
    int Height { get; }
    int TicksPerSecond { get; }
    string Name { get; }
    DispatchMetrics Metrics { get; }
    bool Contains(int x, int y);
    Tile TileAt(int x, int y);
    long CargoAt(int x, int y);
    long DeliveredAt(int x, int y);
    ArbitrationPolicy Policy { get; }
    SourceMetrics SourceAt(int x,int y);
    long WaitAt(int x,int y);
    string StateHash();
}

/// <summary>
/// A fixed-tick, single-threaded simulation. Decisions read tick-start occupancy;
/// row-major or per-destination round-robin resolves contention. Sources spawn after moves.
/// </summary>
public sealed class DispatchWorld : IReadOnlyDispatchWorld
{
    private readonly Scenario _scenario;
    private readonly Tile[] _tiles;
    private long[] _current;
    private long[] _next;
    private readonly int[] _winner, _lastWinner, _targets;
    private int[] _origin, _nextOrigin;
    private long[] _wait, _nextWait;
    private readonly long[] _sourceSpawned, _sourceDelivered, _sourceBlocked, _sourceMaxWait;
    public ArbitrationPolicy Policy { get; }
    private readonly long[] _depotDeliveries;
    private long _tick, _spawned, _delivered, _blocked;
    private int _inTransit;
    public DispatchWorld(Scenario scenario, ArbitrationPolicy? policy = null)
    {
        _scenario = scenario ?? throw new ArgumentNullException(nameof(scenario));
        _tiles = scenario.CopyTiles();
        _current = new long[_tiles.Length];
        _next = new long[_tiles.Length];
        Policy=policy??scenario.Policy;
        if(!Enum.IsDefined(Policy))throw new ArgumentOutOfRangeException(nameof(policy));
        int size=_tiles.Length;
        _winner=new int[size];_lastWinner=new int[size];_targets=new int[size];
        Array.Fill(_lastWinner,-1);
        _origin=new int[size];_nextOrigin=new int[size];_wait=new long[size];_nextWait=new long[size];
        _sourceSpawned=new long[size];_sourceDelivered=new long[size];_sourceBlocked=new long[size];_sourceMaxWait=new long[size];
        _depotDeliveries = new long[_tiles.Length];
    }

    public int Width => _scenario.Width;
    public int Height => _scenario.Height;
    public int TicksPerSecond => _scenario.TicksPerSecond;
    public string Name => _scenario.Name;
    public DispatchMetrics Metrics => new(_tick, _spawned, _delivered, _inTransit, _blocked);
    public bool Contains(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
    private int Index(int x, int y) => Contains(x, y) ? y * Width + x : throw new ArgumentOutOfRangeException(nameof(x), "Outside map.");
    public Tile TileAt(int x, int y) => _tiles[Index(x, y)];
    public long CargoAt(int x, int y) => _current[Index(x, y)];
    /// <summary>Cumulative deliveries at this cell; non-depot cells always return zero.</summary>
    public long DeliveredAt(int x, int y) => _depotDeliveries[Index(x, y)];

    public long WaitAt(int x,int y) { int i=Index(x,y);return _current[i]==0?0:_wait[i]; }
    public SourceMetrics SourceAt(int x,int y)
    {
        int i=Index(x,y);
        if(_tiles[i].Kind!=TileKind.Source)throw new ArgumentException("Expected a source cell.");
        return new(x,y,_sourceSpawned[i],_sourceDelivered[i],_sourceBlocked[i],_sourceMaxWait[i]);
    }

    public bool TrySetBelt(int x, int y, Direction? direction)
    {
        if (!Contains(x, y) || direction.HasValue && !Enum.IsDefined(direction.Value)) return false;
        int i = Index(x, y);
        if (_tiles[i].Kind is not (TileKind.Floor or TileKind.Belt)) return false;
        // Never allow an edit to destroy cargo.
        if (direction is null && _current[i] != 0) return false;
        _tiles[i] = direction is null ? new(TileKind.Floor) : new(TileKind.Belt, direction.Value);
        return true;
    }

    private int Target(int i)
    {
        Tile tile=_tiles[i];
        if(tile.Kind is not (TileKind.Belt or TileKind.Source))throw new InvalidOperationException("Invalid occupied tile.");
        var (dx,dy)=tile.Direction switch
        {
            Direction.North=>(0,-1),Direction.East=>(1,0),Direction.South=>(0,1),Direction.West=>(-1,0),
            _=>throw new InvalidOperationException("Invalid direction.")
        };
        int x=i%Width+dx,y=i/Width+dy;
        if(!Contains(x,y))return -1;
        int target=y*Width+x;
        return _current[target]==0&&_tiles[target].Kind is TileKind.Belt or TileKind.Sink?target:-1;
    }

    // Row-major remains the first eligible contender. Round-robin chooses the
    // earliest eligible index strictly after the last grant, wrapping if needed.
    // The ordering is by input cell, not cargo ID; empty/ineligible approaches
    // never consume a turn. Grants are remembered independently per destination.
    private bool Prefer(int candidate,int previous,int target)
    {
        if(previous<0)return true;
        if(Policy==ArbitrationPolicy.RowMajor)return false;
        int last=_lastWinner[target];
        bool ahead=candidate>last,priorAhead=previous>last;
        return ahead&&!priorAhead||ahead==priorAhead&&candidate<previous;
    }

    public void Step()
    {
        _tick++;
        Array.Copy(_current,_next,_current.Length);
        Array.Fill(_winner,-1);
        // First pass: observe only tick-start occupancy, compute all grants.
        for(int i=0;i<_current.Length;i++)
        {
            if(_current[i]==0)continue;
            int target=Target(i);_targets[i]=target;
            if(target>=0&&Prefer(i,_winner[target],target))_winner[target]=i;
        }
        // Second pass: commit grants and account for every blocked movement.
        for(int i=0;i<_current.Length;i++)
        {
            long cargo=_current[i];
            if(cargo==0)continue;
            int origin=_origin[i],target=_targets[i];
            if(target<0||_winner[target]!=i)
            {
                _blocked++;_sourceBlocked[origin]++;
                long wait=_wait[i]+1;
                _nextOrigin[i]=origin;_nextWait[i]=wait;
                _sourceMaxWait[origin]=Math.Max(_sourceMaxWait[origin],wait);
                continue;
            }
            _lastWinner[target]=i;
            _next[i]=0;
            if(_tiles[target].Kind==TileKind.Sink)
            {
                _delivered++;_depotDeliveries[target]++;_sourceDelivered[origin]++;_inTransit--;
            }
            else
            {
                _next[target]=cargo;_nextOrigin[target]=origin;_nextWait[target]=0;
            }
        }
        if(_tick%_scenario.SourcePeriod==0)
            for(int i=0;i<_tiles.Length;i++)
                if(_tiles[i].Kind==TileKind.Source&&_next[i]==0)
                {
                    _next[i]=++_spawned;_sourceSpawned[i]++;_nextOrigin[i]=i;_nextWait[i]=0;_inTransit++;
                }
        (_current,_next)=(_next,_current);
        (_origin,_nextOrigin)=(_nextOrigin,_origin);
        (_wait,_nextWait)=(_nextWait,_wait);
    }

    /// <summary>Legacy v0.1 transport fingerprint (excludes wall-clock time and v0.4 per-depot counters).</summary>
    public string StateHash()
    {
        using var buffer = new MemoryStream();
        using (var writer = new BinaryWriter(buffer, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(Width); writer.Write(Height); writer.Write(TicksPerSecond);
            writer.Write(_scenario.SourcePeriod); writer.Write(_tick);
            writer.Write(_spawned); writer.Write(_delivered); writer.Write(_blocked); writer.Write(_inTransit);
            for (int i = 0; i < _tiles.Length; i++)
            {
                writer.Write((byte)_tiles[i].Kind); writer.Write((byte)_tiles[i].Direction); writer.Write(_current[i]);
            }
            // Preserve the original fingerprint byte-for-byte for row-major.
            // New policy includes the actual arbitration and pressure state.
            if(Policy==ArbitrationPolicy.RoundRobin)
            {
                writer.Write("round-robin-v1");
                for(int i=0;i<_tiles.Length;i++)
                {
                    writer.Write(_lastWinner[i]);writer.Write(_current[i]==0?-1:_origin[i]);writer.Write(_current[i]==0?0:_wait[i]);
                    writer.Write(_sourceSpawned[i]);writer.Write(_sourceDelivered[i]);writer.Write(_sourceBlocked[i]);writer.Write(_sourceMaxWait[i]);
                }
            }
        }
        return Convert.ToHexString(SHA256.HashData(buffer.ToArray())).ToLowerInvariant();
    }
}
