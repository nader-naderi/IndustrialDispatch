using IndustrialDispatch.Simulation;
using Xunit;

namespace IndustrialDispatch.Tests;
public sealed class QualityTests
{
    private static CampaignCatalog Catalog()=>CampaignCatalog.Load(Path.Combine(AppContext.BaseDirectory,"Levels"));
    private static ContractResult Result=>new(1180,3,22,30,3,0);
    private static void Temporary(Action<string> act)
    {
        string dir=Path.Combine(Path.GetTempPath(),"dispatch-quality-"+Guid.NewGuid());Directory.CreateDirectory(dir);
        try{act(dir);}finally{Directory.Delete(dir,true);}
    }
    [Theory]
    [InlineData("""{"Version":2,"Preset":1,"RouteGuide":true,"ReducedMotion":false}""")]
    [InlineData("""{"Version":1,"Preset":5,"RouteGuide":true,"ReducedMotion":false}""")]
    [InlineData("""{"Version":1,"Preset":1,"RouteGuide":true}""")]
    public void SemanticallyInvalidSettingsAreSafeAndUnmodified(string json)
        =>Temporary(dir=>{
            string path=Path.Combine(dir,"settings.json");File.WriteAllText(path,json);
            var (pref,warning)=new DisplayPreferencesStore(path).Load();
            Assert.Equal(DisplayPreferences.Default,pref);Assert.NotNull(warning);Assert.Equal(json,File.ReadAllText(path));
        });
    [Theory]
    [InlineData("""{"Version":2,"Best":{}}""")]
    [InlineData("""{"Version":1,"Best":{"repair":{"Stars":9,"Score":1000,"Ticks":20}}}""")]
    [InlineData("""{"Version":1,"Best":null}""")]
    public void SemanticallyInvalidSaveRecoversBackupWithoutOverwriting(string json)
        =>Temporary(dir=>{
            string path=Path.Combine(dir,"progress.json");var old=new CampaignProgress();old.Record("repair",Result);
            new ProgressStore(path+".bak").Save(old);string backup=File.ReadAllText(path+".bak");File.WriteAllText(path,json);
            var store=new ProgressStore(path);var (progress,warning)=store.Load();
            Assert.Equal("RECOVERED PREVIOUS SAVE",warning);Assert.Equal(3,progress.Best["repair"].Stars);
            Assert.Equal(json,File.ReadAllText(path));store.Save(progress);
            Assert.Equal(backup,File.ReadAllText(path+".bak"));Assert.Null(store.Load().Warning);
        });
    [Fact]
    public void MissingPrimaryRecoversValidBackup()
        =>Temporary(dir=>{
            string path=Path.Combine(dir,"progress.json");var old=new CampaignProgress();old.Record("repair",Result);
            new ProgressStore(path+".bak").Save(old);
            var (progress,warning)=new ProgressStore(path).Load();
            Assert.Equal("RECOVERED PREVIOUS SAVE",warning);Assert.Equal(3,progress.Best["repair"].Stars);
            Assert.False(File.Exists(path));
        });
    [Fact]
    public void MissingPrimaryInvalidBackupReturnsSafeWarning()
        =>Temporary(dir=>{
            string path=Path.Combine(dir,"progress.json");File.WriteAllText(path+".bak","bad");
            var (progress,warning)=new ProgressStore(path).Load();
            Assert.Empty(progress.Best);Assert.NotNull(warning);Assert.Equal("bad",File.ReadAllText(path+".bak"));
        });
    [Fact]
    public void SparseProgressDoesNotUnlockPastFirstGap()
    {
        var c=Catalog();var p=new CampaignProgress();p.Record(c[1].Id,Result);
        Assert.True(p.IsUnlocked(c,0));Assert.False(p.IsUnlocked(c,2));Assert.Equal(0,p.FirstUnfinished(c));
        p.Record(c[0].Id,Result);Assert.True(p.IsUnlocked(c,2));Assert.Equal(2,p.FirstUnfinished(c));
    }
    [Theory]
    [InlineData(800,480,768,480)]
    [InlineData(640,480,640,400)]
    [InlineData(1366,800,1280,800)]
    public void WindowFitNeverExceedsDisplay(int w,int h,int expectW,int expectH)
        =>Assert.Equal((expectW,expectH),DisplayPreferences.Default.WindowFit(w,h));
    [Fact]
    public void ContractGridArrowsRespectPageEdgesAndEmptyCards()
    {
        var nav=new CampaignNavigation(Catalog(),new CampaignProgress());nav.Focus(1);nav.Activate();
        nav.MoveCard(-1,0);Assert.Equal(0,nav.Selection);
        nav.MoveCard(1,0);Assert.Equal(1,nav.Selection);
        nav.MoveCard(0,1);Assert.Equal(3,nav.Selection);
        nav.MovePage(1);Assert.Equal(8,nav.Selection);
        nav.MoveCard(1,0);nav.MoveCard(0,1);Assert.Equal(8,nav.Selection);
        nav.MovePage(-1);Assert.Equal(0,nav.Selection);
    }
    [Theory]
    [InlineData(ContractPhase.Planning,0,0,0,false)]
    [InlineData(ContractPhase.Planning,0,1,0,true)]
    [InlineData(ContractPhase.Planning,0,0,1,true)]
    [InlineData(ContractPhase.Running,5,0,0,true)]
    [InlineData(ContractPhase.Paused,5,0,0,true)]
    [InlineData(ContractPhase.Won,30,3,0,false)]
    [InlineData(ContractPhase.Lost,48,3,0,false)]
    public void DiscardGuardProtectsIncompleteWork(ContractPhase phase,long ticks,int edits,int hints,bool expected)
        =>Assert.Equal(expected,ShiftDiscardGuard.NeedsConfirmation(phase,ticks,edits,hints));
}
