using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using IndustrialDispatch.Simulation;

namespace IndustrialDispatch;

public sealed partial class CampaignGame
{
    private readonly FeedbackParticles _particles=new();
    private readonly SoundEffect?[] _sounds=new SoundEffect?[5];
    private readonly double[] _soundCooldown=new double[5];
    private bool _audioUnavailable;
    private long[] _depotSeen=Array.Empty<long>();
    private int _audioPlayed,_audioAttempts,_peakParticles;
    private void ResetFeedback()
    {
        _particles.Clear();
        _depotSeen=new long[_session.World.Width*_session.World.Height];
    }
    private void UpdateFeedback(float delta)
    {
        for(int i=0;i<_soundCooldown.Length;i++)_soundCooldown[i]=Math.Max(0,_soundCooldown[i]-delta);
        if(_preferences.ReducedMotion)_particles.Clear();else _particles.Update(delta);
    }
    private void Cue(FeedbackCue cue)
    {
        if(!_preferences.SoundEffects||_audioUnavailable)return;
        int i=(int)cue;
        if(_soundCooldown[i]>0)return;
        _soundCooldown[i]=cue==FeedbackCue.Rejected?.22:.075;
        _audioAttempts++;
        try
        {
            var sound=_sounds[i]??=new SoundEffect(FeedbackSamples.Create(cue),FeedbackSamples.SampleRate,AudioChannels.Mono);
            if(sound.Play(.30f,0f,0f))_audioPlayed++;
        }
        catch(Exception ex)
        {
            // Audio is optional. The device may be absent, disconnected or
            // unavailable in virtual environments; simulation cannot depend on it.
            _audioUnavailable=true;Console.Error.WriteLine("SFX unavailable; gameplay continues: "+ex.GetType().Name);
        }
    }
    private void BurstAt(int x,int y,bool delivery)
    {
        if(_preferences.ReducedMotion)return;
        _particles.Burst(GridX+x*Cell+Cell/2,GridY+y*Cell+Cell/2,delivery);
        _peakParticles=Math.Max(_peakParticles,_particles.ActiveCount);
    }
    private void DeliveryFeedback()
    {
        var world=_session.World;
        for(int y=0;y<world.Height;y++)for(int x=0;x<world.Width;x++)
        {
            if(world.TileAt(x,y).Kind!=TileKind.Sink)continue;
            int i=y*world.Width+x;long total=world.DeliveredAt(x,y);
            if(total>_depotSeen[i]){_depotSeen[i]=total;BurstAt(x,y,true);Cue(FeedbackCue.Delivery);}
        }
    }
    private void DrawFeedback()
    {
        if(_preferences.ReducedMotion)return;
        foreach(var p in _particles.Slots)
        {
            if(p.Life<=0)continue;
            float fraction=p.Life/p.Duration;
            int size=2+(int)(4*fraction);
            Fill(new Rectangle((int)p.X,(int)p.Y,size,size),(p.Delivery?Yellow:Mint)*fraction);
        }
    }
    private void DisposeFeedback()
    {
        foreach(var sound in _sounds)
            try {sound?.Dispose();} catch(Exception){}
    }
}
