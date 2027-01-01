using System.Text.Json;
using System.Text.Json.Serialization;

namespace IndustrialDispatch.Simulation;

public enum TileKind { Floor, Wall, Belt, Source, Sink }
public enum ArbitrationPolicy { RowMajor, RoundRobin }
public enum Direction { North, East, South, West }
public readonly record struct Tile(TileKind Kind, Direction Direction = Direction.North)
{
    public static Tile Parse(char symbol) => symbol switch
    {
        '.' => new(TileKind.Floor), '#' => new(TileKind.Wall), 'X' => new(TileKind.Sink),
        '^' => new(TileKind.Belt, Direction.North), '>' => new(TileKind.Belt, Direction.East),
        'v' => new(TileKind.Belt, Direction.South), '<' => new(TileKind.Belt, Direction.West),
        'U' => new(TileKind.Source, Direction.North), 'R' => new(TileKind.Source, Direction.East),
        'D' => new(TileKind.Source, Direction.South), 'L' => new(TileKind.Source, Direction.West),
        _ => throw new InvalidDataException($"Unknown map symbol '{symbol}'.")
    };
}

/// <summary>A validated, immutable level definition. All gameplay settings reside in JSON.</summary>
public sealed class Scenario
{
    private readonly Tile[] _tiles;
    private Scenario(string name, int width, int height, int ticksPerSecond, int sourcePeriod, Tile[] tiles, ArbitrationPolicy policy)
    {
        Name = name; Width = width; Height = height;
        TicksPerSecond = ticksPerSecond; SourcePeriod = sourcePeriod; _tiles = tiles; Policy=policy;
    }
    public string Name { get; }
    public int Width { get; }
    public int Height { get; }
    public int TicksPerSecond { get; }
    public int SourcePeriod { get; }
    public ArbitrationPolicy Policy { get; }
    internal Tile[] CopyTiles() => (Tile[])_tiles.Clone();

    private sealed record ScenarioDto(string? Name, int TicksPerSecond, int SourcePeriod, string[]? Rows, ArbitrationPolicy Policy=ArbitrationPolicy.RowMajor);
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Converters = { new JsonStringEnumConverter(allowIntegerValues:false) }
    };

    public static Scenario Load(string path) => Parse(File.ReadAllText(path));
    public static Scenario Parse(string json)
    {
        var dto = JsonSerializer.Deserialize<ScenarioDto>(json, Options)
            ?? throw new InvalidDataException("A scenario object is required.");
        if (string.IsNullOrWhiteSpace(dto.Name) || dto.Name.Length > 80)
            throw new InvalidDataException("Name must contain 1–80 characters.");
        if (dto.TicksPerSecond is < 1 or > 60 || dto.SourcePeriod is < 1 or > 10000)
            throw new InvalidDataException("TicksPerSecond must be 1–60; SourcePeriod must be 1–10000.");
        if (dto.Rows is null || dto.Rows.Length is < 1 or > 128 || dto.Rows[0] is null)
            throw new InvalidDataException("A map must contain 1–128 rows.");
        int width = dto.Rows[0].Length;
        if (width is < 1 or > 128 || dto.Rows.Any(row => row is null || row.Length != width))
            throw new InvalidDataException("All rows must have the same width, 1–128.");
        var tiles = dto.Rows.SelectMany(row => row.Select(Tile.Parse)).ToArray();
        if (!tiles.Any(tile => tile.Kind == TileKind.Source) || !tiles.Any(tile => tile.Kind == TileKind.Sink))
            throw new InvalidDataException("At least one source and one sink are required.");
        return new Scenario(dto.Name, width, dto.Rows.Length, dto.TicksPerSecond, dto.SourcePeriod, tiles, dto.Policy);
    }
}
