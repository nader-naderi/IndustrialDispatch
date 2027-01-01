using Xunit;
namespace IndustrialDispatch.Tests;
public sealed class FeedbackTests
{
    [Theory]
    [InlineData(FeedbackCue.Build)]
    [InlineData(FeedbackCue.Remove)]
    [InlineData(FeedbackCue.Rejected)]
    [InlineData(FeedbackCue.Delivery)]
    [InlineData(FeedbackCue.Complete)]
    public void OriginalTransientHasBoundedNonSilentDeterministicPcm(FeedbackCue cue)
    {
        byte[] samples=FeedbackSamples.Create(cue);
        Assert.Equal(samples,FeedbackSamples.Create(cue));
        Assert.InRange(samples.Length,2200,14000);
        Assert.Equal(0,samples.Length%2);
        Assert.Contains(samples,b=>b!=0);
        Assert.Equal(0,samples[0]);Assert.Equal(0,samples[1]);
    }
    [Fact]
    public void ParticlePoolIsBoundedAndExpires()
    {
        var pool=new FeedbackParticles();
        for(int i=0;i<1000;i++)pool.Burst(10,20,true);
        Assert.Equal(FeedbackParticles.Capacity,pool.ActiveCount);
        for(int i=0;i<3;i++)pool.Update(.25f);
        Assert.Equal(0,pool.ActiveCount);
        pool.Burst(10,20,false);Assert.Equal(5,pool.ActiveCount);
        pool.Clear();Assert.Equal(0,pool.ActiveCount);
    }
    [Fact]
    public void LegacySettingsDefaultSoundOn()
    {
        string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
        try {File.WriteAllText(path,"""{"Version":1,"Preset":0,"RouteGuide":false,"ReducedMotion":true}""");
            var store=new IndustrialDispatch.Simulation.DisplayPreferencesStore(path);var pref=store.Load();
            Assert.Null(pref.Warning);Assert.True(pref.Value.SoundEffects);Assert.True(pref.Value.ReducedMotion);
            store.Save(pref.Value with{SoundEffects=false});
            Assert.False(store.Load().Value.SoundEffects);
        } finally {File.Delete(path);}
    }
}
