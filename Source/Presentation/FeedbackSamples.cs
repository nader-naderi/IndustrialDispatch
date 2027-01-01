using System;

namespace IndustrialDispatch;

/// <summary>Original, non-musical short noise transients; no external audio or melody.</summary>
public enum FeedbackCue { Build, Remove, Rejected, Delivery, Complete }
public static class FeedbackSamples
{
    public const int SampleRate=22050;
    public static byte[] Create(FeedbackCue cue)
    {
        int milliseconds=cue switch {FeedbackCue.Build=>65,FeedbackCue.Remove=>80,FeedbackCue.Rejected=>100,FeedbackCue.Delivery=>130,_=>280};
        int count=SampleRate*milliseconds/1000;
        byte[] pcm=new byte[count*2];uint state=0x9e3779b9u+(uint)cue;
        double low=0;
        for(int i=0;i<count;i++)
        {
            state^=state<<13;state^=state>>17;state^=state<<5;
            double noise=state/(double)uint.MaxValue*2-1;
            double time=i/(double)count;
            double alpha=cue switch {FeedbackCue.Build=>.18,FeedbackCue.Remove=>.08,FeedbackCue.Rejected=>.04,FeedbackCue.Delivery=>.45,_=>.28};
            low+=(noise-low)*alpha;
            double envelope=Math.Min(1,time*45)*Math.Pow(1-time,2);
            // A second damped burst on completion, not a pitched or musical cue.
            if(cue==FeedbackCue.Complete)envelope=Math.Max(envelope,time>.35?Math.Pow(1-time,2)*Math.Min(1,(time-.35)*30):0);
            short sample=(short)(Math.Clamp((cue==FeedbackCue.Remove?low:noise*.33+low*.67)*envelope,-1,1)*16000);
            pcm[i*2]=(byte)sample;pcm[i*2+1]=(byte)(sample>>8);
        }
        return pcm;
    }
}
/// <summary>Bounded presentation-only effect slots, overwritten oldest-first.</summary>
public sealed class FeedbackParticles
{
    public const int Capacity=96;
    public struct Particle { public float X,Y,VX,VY,Life,Duration; public bool Delivery; }
    private readonly Particle[] _slots=new Particle[Capacity];private int _next;
    public ReadOnlySpan<Particle> Slots=>_slots;
    public int ActiveCount {get {int n=0;foreach(var p in _slots)if(p.Life>0)n++;return n;}}
    public void Clear(){Array.Clear(_slots);_next=0;}
    public void Burst(float x,float y,bool delivery)
    {
        int count=delivery?12:5;
        for(int i=0;i<count;i++)
        {
            float angle=(float)(i*2*Math.PI/count+.17),speed=delivery?55+i*5:30+i*3;
            float duration=delivery?.48f:.22f;
            _slots[_next]=new(){X=x,Y=y,VX=MathF.Cos(angle)*speed,VY=MathF.Sin(angle)*speed,Life=duration,Duration=duration,Delivery=delivery};
            _next=(_next+1)%Capacity;
        }
    }
    public void Update(float delta)
    {
        delta=Math.Clamp(delta,0,.25f);
        for(int i=0;i<_slots.Length;i++)
        {
            ref var p=ref _slots[i];if(p.Life<=0)continue;
            p.Life=Math.Max(0,p.Life-delta);p.X+=p.VX*delta;p.Y+=p.VY*delta;
        }
    }
}
