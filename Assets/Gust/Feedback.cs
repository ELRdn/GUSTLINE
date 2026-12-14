using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Gust
{
    public sealed partial class Arena
    {
        struct Flare
        {
            public Signal kind;
            public int who, face;
            public bool uppercut;
            public float x, y, end, duration;
        }

        readonly Flare[] sparks = new Flare[18];
        int next;
        void ResetEffects() => Array.Clear(sparks,0,sparks.Length);

        void Feedback(int i)
        {
            var f = match.Players[i];
            var events = match.Events[i];
            if (events == Signal.None) return;
            float pan = Clamp(f.X*.09f,-.75f,.75f);
            void Emit(Signal type, Cue cue, float life, float height)
            {
                score.Play(cue,pan);
                sparks[next] = new Flare {kind=type, who=i, face=f.Face, x=f.X, y=f.Y+height, duration=life,
                    uppercut=i==1 && f.State==ActionState.Heavy, end=clock+life};
                next=(next+1)%sparks.Length;
            }
            if ((events&Signal.Land)!=0) {land[i]=1; Emit(Signal.Land,Cue.Land,.17f,.04f);}
            if ((events&Signal.Jump)!=0) Emit(Signal.Jump,Cue.Jump,.19f,.06f);
            if ((events&Signal.Dodge)!=0) Emit(Signal.Dodge,Cue.Dodge,.22f,1);
            if ((events&Signal.Swing)!=0) Emit(Signal.Swing,Cue.Swing,.16f,1);
            if ((events&Signal.Block)!=0) Emit(Signal.Block,Cue.Block,.16f,1);
            if ((events&Signal.Hit)!=0)
            {
                bool hard=match.HitStop>=6;
                shake=hard?.18f:.08f;
                impact[i]=1;
                Emit(Signal.Hit,hard?Cue.Smash:Cue.Hit,.24f,1);
            }
            if ((events&Signal.KO)!=0) {shake=.22f; Emit(Signal.KO,Cue.KO,.46f,1);}
        }

        void Effects()
        {
            foreach (var e in sparks)
            {
                if (e.end<=clock) continue;
                float t=1-(e.end-clock)/e.duration;
                Vector2 p=Project(e.x,e.y);
                Color c = Team[e.who];
                float unit=450/zoom;
                if (e.kind==Signal.Swing)
                {
                    float angle=e.face==1 ? 0 : 180;
                    if (e.uppercut)
                    {
                        p.y-=unit*(.33f+t*1.16f);
                        angle+=e.face*39;
                        Arc(p,unit*1.7f,12*(1-t),Gold,91,angle);
                    }
                    Arc(p,unit*(1.05f+.67f*t),13*(1-t),c,115,angle+e.face*(t-.5f)*115);
                    Arc(p,unit*(1.13f+.67f*t),5*(1-t),Cream,75,angle+e.face*(t-.5f)*115);
                }
                else if (e.kind==Signal.Jump || e.kind==Signal.Land || e.kind==Signal.Dodge)
                {
                    for (int j=-1;j<=1;j+=2)
                        Stripe(p.x+j*(28+61*t)-23,p.y,46,8*(1-t),Cream,7,j*7);
                }
                else
                {
                    bool ko=e.kind==Signal.KO;
                    if (ko) {p.x=Clamp(p.x,58,1542);p.y=Clamp(p.y,60,840);}
                    float r=unit*(ko?2.7f:1.1f);
                    Arc(p,r*(t+.22f),9*(1-t),e.kind==Signal.Block?c:Cream);
                    for (int j=0;j<10;j++)
                    {
                        float a=j*36+15;
                        var dir=new Vector2(Cos(a*Deg2Rad),-Sin(a*Deg2Rad));
                        var pt=p+dir*(t+.42f)*r;
                        float length=r*(1-t)*.65f;
                        Stripe(pt.x-length*.5f,pt.y-5,length,10*(1-t),j%2==0?Gold:c,5*(1-t),a);
                    }
                }
            }
        }
    }
}
