using IndustrialDispatch.Simulation;
using Xunit;

namespace IndustrialDispatch.Tests;
public sealed class FrontEndTests
{
    private static CampaignCatalog Catalog()=>CampaignCatalog.Load(Path.Combine(AppContext.BaseDirectory,"Levels"));
    private static ContractResult Result=>new(1234,3,22,30,3,0);
    [Fact]
    public void HomeContinueResumesFirstUnfinished()
    {
        var c=Catalog();var p=new CampaignProgress();p.Record(c[0].Id,Result);
        var m=new CampaignNavigation(c,p);
        Assert.Equal(new MenuDecision(MenuAction.StartContract,1),m.Activate());
        Assert.Equal(CampaignScreen.Playing,m.Screen);
    }
    [Fact]
    public void ContractSelectRejectsLockedContractAndAllowsReplay()
    {
        var c=Catalog();var p=new CampaignProgress();p.Record(c[0].Id,Result);
        var m=new CampaignNavigation(c,p);m.Focus(1);m.Activate();
        Assert.Equal(CampaignScreen.Contracts,m.Screen);
        m.Focus(2);Assert.Equal(MenuAction.Locked,m.Activate().Action);
        Assert.Equal(CampaignScreen.Contracts,m.Screen);
        m.Focus(0);Assert.Equal(new MenuDecision(MenuAction.StartContract,0),m.Activate());
    }
    [Fact]
    public void NavigationWrapsAndBackDoesNotQuitOrStart()
    {
        var m=new CampaignNavigation(Catalog(),new CampaignProgress());
        m.Move(-1);Assert.Equal(3,m.Selection);m.Move(1);Assert.Equal(0,m.Selection);
        m.Focus(2);m.Activate();Assert.Equal(CampaignScreen.Settings,m.Screen);
        Assert.Equal(new MenuDecision(MenuAction.SettingsEdit,0),m.Activate());
        m.Focus(3);Assert.Equal(MenuAction.ApplySettings,m.Activate().Action);
        m.Back();Assert.Equal(CampaignScreen.Home,m.Screen);
        m.Activate();m.OpenPause();m.Back();Assert.Equal(CampaignScreen.Playing,m.Screen);
        m.OpenPause();m.Focus(1);m.Activate();Assert.Equal(CampaignScreen.Home,m.Screen);
    }
    [Theory]
    [InlineData(1280,800,0,0,1280,800)]
    [InlineData(960,600,0,0,960,600)]
    [InlineData(1600,900,80,0,1440,900)]
    [InlineData(800,800,0,150,800,500)]
    public void LetterboxFitAndInverseMapping(int w,int h,int x,int y,int vw,int vh)
    {
        var v=CanvasViewport.Fit(w,h);Assert.Equal(new CanvasViewport(x,y,vw,vh),v);
        Assert.True(v.TryMap(x+vw/2,y+vh/2,out int lx,out int ly));
        Assert.Equal(640,lx);Assert.Equal(400,ly);
        Assert.False(v.TryMap(x+vw,y,out _,out _));
        Assert.False(v.TryMap(x,y+vh,out _,out _));
    }
    [Fact]
    public void LetterboxRejectsBarsAndEmptyWindow()
    {
        Assert.False(CanvasViewport.Fit(1600,900).TryMap(5,500,out _,out _));
        Assert.False(CanvasViewport.Fit(800,800).TryMap(500,5,out _,out _));
        Assert.False(CanvasViewport.Fit(0,0).TryMap(0,0,out _,out _));
    }
    [Theory]
    [InlineData(Direction.West,120,Direction.North)]
    [InlineData(Direction.North,-120,Direction.West)]
    [InlineData(Direction.North,240,Direction.South)]
    [InlineData(Direction.East,-240,Direction.West)]
    [InlineData(Direction.East,0,Direction.East)]
    [InlineData(Direction.East,1,Direction.South)]
    public void CompassWheelCyclesAndWraps(Direction from,int delta,Direction to)
        => Assert.Equal(to,CompassBrush.Scroll(from,delta));

    [Fact]
    public void SettingsCycleAndFitDisplay()
    {
        var pref=DisplayPreferences.Default;Assert.Equal((1280,800),pref.WindowSize);
        Assert.Equal(0,pref.CycleSize(-1).Preset);Assert.Equal(2,pref.CycleSize(1).Preset);
        Assert.Equal(0,pref.CycleSize(1).CycleSize(1).Preset);
        Assert.Equal(1,pref.CycleSize(1).ForDisplay(1366,800).Preset);
        Assert.Equal(0,pref.ForDisplay(1024,768).Preset);
    }
    [Fact]
    public void SettingsLoadSaveAndCorruptionDoNotTouchProgress()
    {
        string folder=Path.Combine(Path.GetTempPath(),"dispatch-prefs-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try {
            string progress=Path.Combine(folder,"progress.json");
            var p=new CampaignProgress();p.Record(Catalog()[0].Id,Result);new ProgressStore(progress).Save(p);
            string before=File.ReadAllText(progress);
            var store=new DisplayPreferencesStore(Path.Combine(folder,"settings.json"));
            Assert.Equal(DisplayPreferences.Default,store.Load().Value);
            var pref=new DisplayPreferences(0,false,true);store.Save(pref);
            Assert.Equal(pref,store.Load().Value);Assert.Null(store.Load().Warning);
            File.WriteAllText(store.Path,"{broken");Assert.Equal(DisplayPreferences.Default,store.Load().Value);
            Assert.NotNull(store.Load().Warning);Assert.Equal(before,File.ReadAllText(progress));
            Assert.Equal("{broken",File.ReadAllText(store.Path));
        } finally {Directory.Delete(folder,true);}
    }
}
