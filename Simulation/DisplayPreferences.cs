using System.Text.Json;
using System.Text.Json.Serialization;

namespace IndustrialDispatch.Simulation;

/// <summary>Window and presentation settings, separate from the version-1 campaign progress file.</summary>
public readonly record struct DisplayPreferences(int Preset, bool RouteGuide, bool ReducedMotion, bool SoundEffects=true)
{
    public static DisplayPreferences Default => new(1,true,false);
    public static int PresetCount => 3;
    public bool Valid => Preset >= 0 && Preset < PresetCount;
    public (int Width, int Height) WindowSize => Preset switch
    {
        0 => (960,600), 2 => (1600,1000), _ => (1280,800)
    };
    /// <summary>Actual safe window dimensions, even below the smallest preset.</summary>
    public (int Width,int Height) WindowFit(int width,int height)
    {
        var size=ForDisplay(width,height).WindowSize;
        var fit=CanvasViewport.Fit(Math.Min(size.Width,Math.Max(1,width)),Math.Min(size.Height,Math.Max(1,height)));
        return (fit.Width,fit.Height);
    }
    public DisplayPreferences CycleSize(int direction) =>
        this with { Preset = ((Preset+Math.Sign(direction))%PresetCount+PresetCount)%PresetCount };
    public DisplayPreferences ForDisplay(int width,int height)
    {
        if(!Valid) return Default.ForDisplay(width,height);
        var choice=this;
        // An oversized saved preference falls back to the biggest smaller preset.
        while(choice.Preset>0&&(choice.WindowSize.Width>width||choice.WindowSize.Height>height))
            choice=choice with {Preset=choice.Preset-1};
        return choice;
    }
}

public sealed class DisplayPreferencesStore
{
    private sealed record FileData(int Version,int? Preset,bool? RouteGuide,bool? ReducedMotion,bool? SoundEffects=null);
    private static readonly JsonSerializerOptions Options = new(){WriteIndented=true,UnmappedMemberHandling=JsonUnmappedMemberHandling.Disallow};
    public string Path {get;}
    public DisplayPreferencesStore(string path)=>Path=System.IO.Path.GetFullPath(path);
    public (DisplayPreferences Value,string? Warning) Load()
    {
        try
        {
            if(!File.Exists(Path))return (DisplayPreferences.Default,null);
            if(new FileInfo(Path).Length>4096)throw new InvalidDataException();
            var data=JsonSerializer.Deserialize<FileData>(File.ReadAllText(Path),Options);
            if(data is null||data.Version!=1||data.Preset is null||data.RouteGuide is null||data.ReducedMotion is null)
                throw new InvalidDataException();
            var settings=new DisplayPreferences(data.Preset.Value,data.RouteGuide.Value,data.ReducedMotion.Value,data.SoundEffects??true);
            if(!settings.Valid)throw new InvalidDataException();
            return (settings,null);
        }
        catch(Exception ex) when(ex is IOException or InvalidDataException or JsonException or UnauthorizedAccessException)
        {return (DisplayPreferences.Default,"SETTINGS INVALID - USING DEFAULTS");}
    }
    public void Save(DisplayPreferences value)
    {
        if(!value.Valid)throw new ArgumentOutOfRangeException(nameof(value));
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
        string temporary=Path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try
        {
            var bytes=JsonSerializer.SerializeToUtf8Bytes(new FileData(1,value.Preset,value.RouteGuide,value.ReducedMotion,value.SoundEffects),Options);
            using(var file=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {file.Write(bytes);file.Flush(flushToDisk:true);}
            File.Move(temporary,Path,overwrite:true);
        }
        finally {if(File.Exists(temporary))File.Delete(temporary);}
    }
}

/// <summary>Fit a 16:10 render surface to a window without stretching; letterbox hit tests share the same transform.</summary>
public readonly record struct CanvasViewport(int X,int Y,int Width,int Height)
{
    public const int LogicalWidth=1280, LogicalHeight=800;
    public static CanvasViewport Fit(int width,int height)
    {
        if(width<=0||height<=0)return default;
        int w,h;
        if((long)width*LogicalHeight>(long)height*LogicalWidth)
        {h=height;w=(int)((long)height*LogicalWidth/LogicalHeight);}
        else {w=width;h=(int)((long)width*LogicalHeight/LogicalWidth);}
        return new((width-w)/2,(height-h)/2,Math.Max(1,w),Math.Max(1,h));
    }
    public bool TryMap(int x,int y,out int logicalX,out int logicalY)
    {
        logicalX=logicalY=-1;
        if(Width<=0||Height<=0||x<X||y<Y||x>=X+Width||y>=Y+Height)return false;
        logicalX=(int)((long)(x-X)*LogicalWidth/Width);
        logicalY=(int)((long)(y-Y)*LogicalHeight/Height);
        return true;
    }
}
