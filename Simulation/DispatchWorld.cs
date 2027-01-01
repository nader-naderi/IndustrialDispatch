using System.Security.Cryptography;

namespace IndustrialDispatch.Simulation;

public readonly record struct DispatchMetrics(long Tick, long Spawned, long Delivered, int InTransit, long BlockedMoves)
{
    public bool Conserved => Spawned == Delivered + InTransit;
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
    string StateHash();
}

/// <summary>
/// A fixed-tick, single-threaded simulation. Decisions read tick-start occupancy;
/// row-major order resolves destination contention. Sources spawn after moves.
/// </summary>
public sealed class DispatchWorld : IReadOnlyDispatchWorld
{
    private readonly Scenario _scenario;
    private readonly Tile[] _tiles;
    private long[] _current;
    private long[] _next;
    private readonly bool[] _reserved;
    private readonly long[] _depotDeliveries;
    private long _tick, _spawned, _delivered, _blocked;
    private int _inTransit;
    public DispatchWorld(Scenario scenario)
    {
        _scenario = scenario ?? throw new ArgumentNullException(nameof(scenario));
        _tiles = scenario.CopyTiles();
        _current = new long[_tiles.Length];
        _next = new long[_tiles.Length];
        _reserved = new bool[_tiles.Length];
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

    public void Step()
    {
        _tick++;
        Array.Copy(_current, _next, _current.Length);
        Array.Clear(_reserved);
        for (int i = 0; i < _current.Length; i++)
        {
            long cargo = _current[i];
            if (cargo == 0) continue;
            Tile tile = _tiles[i];
            if (tile.Kind is not (TileKind.Belt or TileKind.Source)) throw new InvalidOperationException("Invalid occupied tile.");
            int x = i % Width, y = i / Width;
            (int dx, int dy) = tile.Direction switch
            {
                Direction.North => (0, -1), Direction.East => (1, 0),
                Direction.South => (0, 1), Direction.West => (-1, 0),
                _ => throw new InvalidOperationException("Invalid direction.")
            };
            x += dx; y += dy;
            if (!Contains(x, y)) { _blocked++; continue; }
            int target = Index(x, y);
            if (_reserved[target] || _current[target] != 0 ||
                _tiles[target].Kind is not (TileKind.Belt or TileKind.Sink))
            {
                _blocked++; continue;
            }
            _reserved[target] = true;
            _next[i] = 0;
            if (_tiles[target].Kind == TileKind.Sink) { _delivered++; _depotDeliveries[target]++; _inTransit--; }
            else _next[target] = cargo;
        }
        if (_tick % _scenario.SourcePeriod == 0)
        {
            for (int i = 0; i < _tiles.Length; i++)
                if (_tiles[i].Kind == TileKind.Source && _next[i] == 0)
                {
                    _next[i] = ++_spawned;
                    _inTransit++;
                }
        }
        (_current, _next) = (_next, _current);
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
        }
        return Convert.ToHexString(SHA256.HashData(buffer.ToArray())).ToLowerInvariant();
    }
}
