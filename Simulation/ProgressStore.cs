using System.Text.Json;
using System.Text.Json.Serialization;

namespace IndustrialDispatch.Simulation;

public readonly record struct BestResult(int Stars, int Score, long Ticks);
public sealed class CampaignProgress
{
    private readonly Dictionary<string, BestResult> _best = new(StringComparer.Ordinal);
    public IReadOnlyDictionary<string, BestResult> Best { get; }
    public CampaignProgress() => Best = new System.Collections.ObjectModel.ReadOnlyDictionary<string, BestResult>(_best);
    public bool IsUnlocked(CampaignCatalog catalog, int index)
    {
        if(index<0||index>=catalog.Count)return false;
        for(int i=0;i<index;i++)if(!_best.ContainsKey(catalog[i].Id))return false;
        return true;
    }
    public int FirstUnfinished(CampaignCatalog catalog)
    {
        for (int i=0;i<catalog.Count;i++) if (!_best.ContainsKey(catalog[i].Id)) return i;
        return catalog.Count - 1;
    }
    public void Record(string id, ContractResult result)
    {
        if (result.Stars is < 1 or > 3 || result.Score < 0 || result.Ticks <= 0) throw new ArgumentException("Invalid result.");
        var next = new BestResult(result.Stars, result.Score, result.Ticks);
        if (!_best.TryGetValue(id, out var current) || next.Stars > current.Stars ||
            (next.Stars == current.Stars && (next.Score > current.Score || next.Score == current.Score && next.Ticks < current.Ticks)))
            _best[id] = next;
    }
    internal void LoadBest(string id, BestResult result) => _best[id] = result;
}

public sealed class ProgressStore
{
    private sealed record SaveFile(int Version, Dictionary<string, BestResult>? Best);
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };
    public string Path { get; }
    public ProgressStore(string path) => Path = System.IO.Path.GetFullPath(path);
    public (CampaignProgress Progress, string? Warning) Load()
    {
        bool primaryExists=File.Exists(Path);
        if(primaryExists)
        {
            try { return (ReadValid(Path),null); }
            catch(Exception ex) when(ex is IOException or InvalidDataException or JsonException or UnauthorizedAccessException) { }
        }
        // A missing primary can indicate interrupted migration or a restored
        // backup. Reading never modifies either file.
        string backup=Path+".bak";
        bool backupExists=!Path.EndsWith(".bak",StringComparison.Ordinal)&&File.Exists(backup);
        if(backupExists)
        {
            try {return (ReadValid(backup),"RECOVERED PREVIOUS SAVE");}
            catch(Exception ex) when(ex is IOException or InvalidDataException or JsonException or UnauthorizedAccessException) { }
        }
        return (new CampaignProgress(),primaryExists||backupExists?"SAVE INVALID - STARTING NEW PROGRESS":null);
    }

    private static CampaignProgress ReadValid(string path)
    {
        if(new FileInfo(path).Length>1024*1024)throw new InvalidDataException();
        var save=JsonSerializer.Deserialize<SaveFile>(File.ReadAllText(path),Options);
        if(save is null||save.Version!=1||save.Best is null||save.Best.Count>64)throw new InvalidDataException();
        var progress=new CampaignProgress();
        foreach(var entry in save.Best)
        {
            if(string.IsNullOrWhiteSpace(entry.Key)||entry.Key.Length>40||
                entry.Value.Stars is <1 or >3||entry.Value.Score<0||entry.Value.Ticks<=0)
                throw new InvalidDataException();
            progress.LoadBest(entry.Key,entry.Value);
        }
        return progress;
    }

    public void Save(CampaignProgress progress)
    {
        ArgumentNullException.ThrowIfNull(progress);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
        string temporary = Path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            var data = JsonSerializer.SerializeToUtf8Bytes(new SaveFile(1, progress.Best.ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.Ordinal)), Options);
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            { stream.Write(data); stream.Flush(flushToDisk: true); }
            if (File.Exists(Path))
            {
                // A valid older copy gives us a recovery path if later data is corrupt.
                // Do not overwrite a valid backup with a known-invalid primary.
                var loaded = Load();
                if (loaded.Warning is null) File.Copy(Path, Path + ".bak", overwrite: true);
            }
            File.Move(temporary, Path, overwrite: true);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
}
