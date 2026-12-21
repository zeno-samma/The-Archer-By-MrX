using System.Collections;
using UnityEngine;

namespace MrX.Enemy
{
    public partial class GolemBossBehavior
    {
#if UNITY_EDITOR
        public event System.Action<string> TrialAction;
        public event System.Action<string, Vector3, float> TrialCue;
#endif
        TowerCombat towerCombat;

        // The dash and landing replace contact damage with one telegraphed hit.
        protected override void OnTriggerEnter(Collider other)
        {
            if (towerCombat == null || !towerCombat.HandlesContact) base.OnTriggerEnter(other);
        }

        void EndTowerCombat()
        {
            towerCombat?.Dispose();
            towerCombat = null;
        }

        sealed class TowerCombat : System.IDisposable
        {
            readonly GolemBossBehavior boss;
            readonly PlayerBehavior hero;
            readonly GolemTowerArt art = new GolemTowerArt();
            readonly StatMultiplier exposed = 1.65f;
            readonly Vector3[] starts = new Vector3[13], ends = new Vector3[13];
            readonly double started = Time.realtimeSinceStartupAsDouble;
            readonly int frame = Time.renderedFrameCount;
            readonly bool oldLook;
            readonly float body;
            bool ended, airborne, landing, landed, casting, exposedNow;
            bool fast;
            int pulses, breaks, hits, cycle;
            float clock;
            public bool HandlesContact { get; private set; }
            bool Live => !ended && boss && boss.isActiveAndEnabled && boss.IsAlive && hero && hero.IsAlive &&
                         StageController.IsTowerRun && !StageController.IsResultFinalized;
            Vector3 B => Flat(boss.transform.position);
            Vector3 P => Flat(hero.transform.position);
            static Vector3 Flat(Vector3 p) => new Vector3(p.x,0,p.z);
            static Vector3 Clamp(Vector3 p) => new Vector3(Mathf.Clamp(p.x,-4.7f,4.7f),0,Mathf.Clamp(p.z,-8f,8f));
            static Vector3 Unit(Vector3 v) => v.sqrMagnitude < .0001f ? Vector3.back : v.normalized;
            static Vector3 Cross(Vector3 v) => new Vector3(-v.z,0,v.x);
            static Vector3 Dir(float a) => new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            static float Angle(Vector3 v) => Mathf.Atan2(v.z,v.x);

            public TowerCombat(GolemBossBehavior b, PlayerBehavior player)
            {
                boss=b;
                hero=player;
                oldLook=b.LookAtPlayer;
                b.LookAtPlayer=true;
                var collider=player.GetComponent<Collider>();
                body=collider ? Mathf.Max(collider.bounds.extents.x,collider.bounds.extents.z) : .5f;
            }

            [System.Diagnostics.Conditional("UNITY_EDITOR")]
            void Note(string text)
            {
#if UNITY_EDITOR
                boss.TrialAction?.Invoke(text);
#endif
            }
            [System.Diagnostics.Conditional("UNITY_EDITOR")]
            void Cue(string name,Vector3 spot)
            {
#if UNITY_EDITOR
                boss.TrialCue?.Invoke(name,spot,0f);
#endif
            }
            void Cast(string vi,string en)
            {
                StageController.GameScreen.BossProgressbar.ShowTowerCast(vi,en);
                Note(vi);
            }
            void Pose(string clip) => boss.animator.CrossFadeInFixedTime("Base Layer.golem_"+clip,.055f,0,0);
            void Clear() { art.Begin(clock); art.End(); }
            float Tick()
            {
                float dt=Time.deltaTime*Mathf.Max(0f,boss.animator.speed);
                clock+=dt;
                return dt;
            }
            IEnumerator Wait(float duration)
            {
                for(float t=0; Live && t<duration; t+=Tick()) yield return null;
            }
            void Hit(string move, float raw, DamageType type=DamageType.Physical)
            {
                if(!Live || Time.timeScale<=0) return;
                float hp=hero.HP;
                bool applied=boss.DealDamageToPlayer(hero,raw,type);
                if(applied) hits++;
                Note($"{move} / contact / damage {hp-hero.HP:F1}");
            }

            // Clips are the authority for release, take-off and impact. No stock storm is launched.
            public void AttackFrame()
            {
                if(!Live || !casting) return;
                pulses++;
                GraphicsEffectsSettings.PlayEffect(boss.lightningAttackParticle);
                GameController.AudioManager.PlayAudio(boss.lightningAttackSound);
            }
            public void TakeOff()
            {
                if(!Live || !landing || airborne) return;
                airborne=true;
                boss.enemyCollider.enabled=false;
                GraphicsEffectsSettings.PlayEffect(boss.flyAwayParticle);
                GameController.AudioManager.PlayAudio(boss.jumpAttackFlyingSound);
            }
            public void Land()
            {
                if(!Live || !landing || landed) return;
                landed=true;
                airborne=false;
                boss.enemyCollider.enabled=true;
                GraphicsEffectsSettings.PlayEffect(boss.landParticle);
                GameController.AudioManager.PlayAudio(boss.jumpAttackLandingSound);
            }

            // Parallel fissures cross the whole playable floor. Clip each visible strip to the walls.
            static float ToWall(Vector3 p,Vector3 dir)
            {
                float x=Mathf.Abs(dir.x)<.0001f ? 100f : (Mathf.Sign(dir.x)*6.5f-p.x)/dir.x;
                float z=Mathf.Abs(dir.z)<.0001f ? 100f : (Mathf.Sign(dir.z)*13f-p.z)/dir.z;
                return Mathf.Min(x,z);
            }

            static float SegmentDistance(Vector3 p,Vector3 a,Vector3 b)
            {
                var v=b-a;
                return Vector3.Distance(p,a+v*Mathf.Clamp01(Vector3.Dot(p-a,v)/Mathf.Max(.0001f,v.sqrMagnitude)));
            }
            Vector3 Sidestep(Vector3 p,Vector3 normal,float distance)
            {
                var a=p+normal*distance;
                var b=p-normal*distance;
                float Cost(Vector3 v) => (Clamp(v)-v).sqrMagnitude*80f+v.sqrMagnitude+
                    Mathf.Max(0f,2.6f-(v-B).magnitude)*40f;
                return Cost(a)<Cost(b) ? a : b;
            }

            int Lattice(Vector3 aim, Vector3 normal,float pitch)
            {
                int count=0;
                var axis=Cross(normal);
                float span=6.5f*Mathf.Abs(normal.x)+13f*Mathf.Abs(normal.z);
                float baseLine=Vector3.Dot(aim,normal);
                int first=Mathf.CeilToInt((-span-baseLine)/pitch);
                int last=Mathf.FloorToInt((span-baseLine)/pitch);
                for(int i=first;i<=last && count<starts.Length;i++)
                {
                    var p=normal*(baseLine+i*pitch);
                    float lo=-ToWall(p,-axis), hi=ToWall(p,axis);
                    if(hi<=lo) continue;
                    starts[count]=p+axis*lo;
                    ends[count++]=p+axis*hi;
                }
                return count;
            }

            IEnumerator Faults()
            {
                Cast("LÔI MẠCH","THUNDER FAULTS");
                boss.CurrentAttackType=AttackType.Lightning;
                pulses=0;
                casting=true;
                Pose("attack_1_charge");
                var side=Random.value<.5f ? 1 : -1;
                float pitch=fast ? 2.38f : 2.65f;
                float width=fast ? .46f : .42f;
                int rounds=fast ? 4 : 3;
                for(int n=0;n<rounds && Live;n++)
                {
                    var normal=n==0 ? Vector3.right : n==1 ? Vector3.forward :
                               Dir((n==2 ? 1 : -1)*side*Mathf.PI*.25f);
                    int count=Lattice(P,normal,pitch);
                    int before=pulses;
                    float warning=n==0 ? 1.04f : .59f;
                    var exit=Sidestep(P,normal,pitch*.5f);
                    bool signaled=false;
                    float time=0;
                    while(Live && (pulses==before || Time.timeScale<=0))
                    {
                        if(!signaled && time>=.14f){ Cue("step",exit); signaled=true; }
                        art.Begin(clock);
                        for(int i=0;i<count;i++) art.Band(starts[i],ends[i],width,time/warning,false);
                        art.End();
                        yield return null;
                        time+=Tick();
                        if(time>warning+.45f && pulses==before)
                        {
                            Note("Missing lightning event, cancel strike");
                            break;
                        }
                    }
                    if(!Live || pulses==before) break;
                    Note($"Fault {n+1}/{rounds} / {count} lanes / {time:F2}s / clear {pitch-2*width:F2}");
                    for(int i=0;i<count;i++)
                    {
                        if(SegmentDistance(P,starts[i],ends[i])>width+body) continue;
                        Hit("Fault",(float)boss.Damage*2.35f,DamageType.Shock);
                        break;
                    }
                    for(float t=0;Live && t<.235f;t+=Tick())
                    {
                        art.Begin(clock);
                        for(int i=0;i<count;i++) art.Band(starts[i],ends[i],width,t/.235f,true);
                        art.End();
                        yield return null;
                    }
                }
                casting=false;
                if(!Live) yield break;
                Pose("idle");
                Clear();
                yield return Wait(.42f);
            }

            void SpinParticles(bool play)
            {
                foreach(var trail in boss.chargeAttackHandsParticles)
                    if(trail && play) GraphicsEffectsSettings.PlayEffect(trail);
                    else if(trail) trail.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                if(play) GraphicsEffectsSettings.PlayEffect(boss.chargeAttackParticle);
                else if(boss.chargeAttackParticle)
                    boss.chargeAttackParticle.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            IEnumerator Grind()
            {
                Cast("NGHIỀN ĐÁ","STONE CRUSHER");
                boss.LookAtPlayer=false;
                boss.CurrentAttackType=AttackType.Charge;
                HandlesContact=true;
                Pose("attack_2_charge");
                int passes=fast ? 3 : 2;
                const float radius=1.14f;
                for(int i=0;i<passes && Live;i++)
                {
                    var from=B;
                    var dir=Unit(P-from);
                    float travel=Mathf.Min((P-from).magnitude+2.45f,ToWall(from,dir)-1.65f);
                    var to=Clamp(from+dir*travel);
                    if(i==passes-1) to=new Vector3(P.x>0 ? -1.4f : 1.4f,0,P.z>0 ? -2.6f : 2.6f);
                    if((to-from).sqrMagnitude<4) to=from.sqrMagnitude>2f ? -from*.8f : Vector3.forward*3.5f;
                    dir=Unit(to-from);
                    boss.transform.forward=dir;
                    float delay=i==0 ? 1.54f : fast ? .54f : .68f;
                    bool sent=false;
                    for(float t=0;Live && t<delay;t+=Tick())
                    {
                        if(!sent && t>.115f)
                        {
                            sent=true;
                            if(SegmentDistance(P,from,to)<radius+body+.25f)
                            {
                                // Step away from the visible path, never through it to the far flank.
                                var across=Cross(dir);
                                float signed=Vector3.Dot(P-from,across);
                                var near=P+across*(Mathf.Sign(signed)*2.22f-signed);
                                Cue("flank",Mathf.Abs(signed)>.15f && (near-Clamp(near)).sqrMagnitude<.05f
                                    ? near : Sidestep(P-across*signed,across,2.22f));
                            }
                            else Cue("hold",P);
                        }
                        art.Begin(clock);
                        art.Band(from,to,radius,t/delay,false);
                        art.Halo(from,1.35f,t/delay,false);
                        art.Disc(to,radius,t/delay,false);
                        art.End();
                        yield return null;
                    }
                    if(!Live) yield break;
                    Pose("attack_2");
                    SpinParticles(true);
                    GameController.AudioManager.PlayAudio(boss.lightningAttackSound);
                    float duration=Mathf.Max(.24f,Vector3.Distance(from,to)/(fast ? 19f : 16f));
                    Note($"Spin {i+1}/{passes} / {from:F1} -> {to:F1} / lock {delay:F2}");
                    bool contact=false;
                    var prev=from;
                    for(float t=0; Live; )
                    {
                        float progress=Mathf.Min(t/duration,1);
                        var pos=Vector3.Lerp(from,to,progress);
                        boss.navigationHandler.Teleport(pos);
                        art.Begin(clock);
                        if(progress<.99f) art.Band(pos,to,radius,progress,false);
                        art.Disc(pos,radius,.12f,true);
                        art.End();
                        if(!contact && Time.timeScale>0 && SegmentDistance(P,prev,pos)<=body+radius)
                        {
                            contact=true;
                            Hit("Spin",(float)boss.Damage*2.75f);
                        }
                        if(progress>=1f) break;
                        prev=pos;
                        yield return null;
                        t+=Tick();
                    }
                    SpinParticles(false);
                }
                if(!Live) yield break;
                HandlesContact=false;
                boss.LookAtPlayer=true;
                Pose("idle");
                Clear();
                yield return Wait(.32f);
            }

            // The pair of green stones straddles an opening of constant physical width.
            // Use the nearest point on the solid arc, including the Ranger's footprint.
            static bool TouchesArc(Vector3 v,float radius,float band,float angle,float half,float playerRadius)
            {
                float distance=v.magnitude;
                if(Mathf.Abs(distance-radius)>band+playerRadius) return false;
                float delta=Mathf.Abs(Mathf.DeltaAngle(Angle(v)*Mathf.Rad2Deg,angle*Mathf.Rad2Deg))*Mathf.Deg2Rad;
                if(delta>=half) return true;
                float inside=half-delta;
                float r=Mathf.Clamp(distance*Mathf.Cos(inside),radius-band,radius+band);
                return distance*distance+r*r-2*distance*r*Mathf.Cos(inside)<=playerRadius*playerRadius;
            }

            IEnumerator Tide()
            {
                var center=B;
                float sign=Random.value<.5f ? 1 : -1;
                const float width=.31f;
                int rings=fast ? 3 : 2;
                float gap=fast ? 1.72f : 2.06f;
                float speed=fast ? 9.6f : 8.35f;
                for(int i=0;i<rings && Live;i++)
                {
                    bool returning=i==1;
                    Cast(returning ? "THẠCH TRIỀU • THU" : "THẠCH TRIỀU • TỎA",
                         returning ? "STONE TIDE • IN" : "STONE TIDE • OUT");
                    float distance=(P-center).magnitude;
                    float side=returning ? -sign : sign;
                    float axis=Angle(Unit(P-center));
                    float turn=side*Mathf.Min(.59f,1.92f/Mathf.Max(1f,distance));
                    float angle=axis+turn;
                    float outer=Mathf.Max(10f,distance+1.7f);
                    float warning=fast ? .57f : .72f;
                    const float inner=1.24f;
                    float step=Mathf.Max(3f,distance);
                    var gate=center+Dir(angle)*step;
                    if(Mathf.Abs(gate.x)>5.5f || Mathf.Abs(gate.z)>12f)
                    {
                        var alternate=center+Dir(axis-turn)*step;
                        if(Mathf.Abs(alternate.x)<=5.5f && Mathf.Abs(alternate.z)<=12f)
                            gate=alternate;
                        else
                            gate=new Vector3(Mathf.Clamp(gate.x,-5.4f,5.4f),0,Mathf.Clamp(gate.z,-11.7f,11.7f));
                        angle=Angle(gate-center);
                    }
                    float travel=(outer-inner)/speed;
                    Note($"Tide {i+1}/{rings} / gap {gap:F2} / speed {speed:F1} / gate {gate:F1}");
                    float previous=returning ? outer : inner;
                    bool touched=false, sent=false, fired=false;
                    for(float t=-warning; Live; )
                    {
                        bool active=t>=0f;
                        if(!sent && t>=.15f-warning){Cue("gate",gate); sent=true;}
                        if(!fired && active)
                        {
                            fired=true;
                            GameController.AudioManager.PlayAudio(boss.lightningAttackSound);
                        }
                        float r=Mathf.Clamp(returning ? outer-Mathf.Max(t,0)*speed : inner+Mathf.Max(t,0)*speed,inner,outer);
                        float half=Mathf.Asin(Mathf.Min(.96f,gap*.5f/r));
                        art.Begin(clock);
                        art.Wave(center,r,width,angle,half,active);
                        if(!active)
                        {
                            art.Halo(center,1.45f,1+t/warning,false);
                        }
                        if(!active || (returning ? r>step+.8f : r<step-.8f))
                            art.Gate(gate,Dir(angle),gap,returning);
                        art.End();
                        if(active && !touched && Time.timeScale>0)
                        {
                            int steps=Mathf.Max(1,Mathf.CeilToInt(Mathf.Abs(previous-r)/.26f));
                            for(int j=1;j<=steps;j++)
                            {
                                float sample=Mathf.Lerp(previous,r,(float)j/steps);
                                if(!TouchesArc(P-center,sample,width,angle,Mathf.Asin(Mathf.Min(.96f,gap*.5f/sample)),body)) continue;
                                touched=true;
                                Hit("Tide",(float)boss.Damage*2.55f);
                                break;
                            }
                        }
                        if(t>=travel) break;
                        previous=r;
                        yield return null;
                        t=Mathf.Min(travel,t+Tick());
                    }
                }
                if(!Live) yield break;
                Clear();
                yield return Wait(.55f);
            }

            IEnumerator Backlash()
            {
                Cast("THIÊN THẠCH","METEOR SHOWER");
                for(int i=0;i<3 && Live;i++)
                {
                    var point=P;
                    float delay=fast ? .49f : .62f;
                    bool sent=false;
                    for(float t=0;Live && t<delay;t+=Tick())
                    {
                        if(!sent && t>.09f)
                        {
                            Cue("meteor",Sidestep(point,Unit(point-B),2.25f));
                            sent=true;
                        }
                        art.Begin(clock);
                        art.Disc(point,1.22f,t/delay,false);
                        art.End();
                        yield return null;
                    }
                    if(!Live) yield break;
                    GameController.AudioManager.PlayAudio(boss.jumpAttackLandingSound);
                    if((P-point).magnitude<=1.22f+body) Hit("Meteor",(float)boss.Damage*2.05f);
                    for(float t=0;Live && t<.24f;t+=Tick())
                    {
                        art.Begin(clock);
                        art.Disc(point,1.22f,t/.24f,true);
                        art.End();
                        yield return null;
                    }
                }
            }

            IEnumerator Sundering()
            {
                Cast("DỤ BOSS VÀO ẤN","LURE BOSS ONTO SEAL");
                const float sealRadius=1.1f, impact=2.15f;
                var rune=Clamp(P+Cross(Unit(P-B))*(Random.value<.5f ? 2.35f : -2.35f));
                if((rune-P).sqrMagnitude<1f) rune=Clamp(P+Unit(-P)*2.5f);
                float seek=Mathf.Max(fast ? .87f : 1.12f,(P-rune).magnitude/5f+.36f);
                bool sent=false;
                Note($"Seal {rune:F1} / bait {seek:F2}s");
                for(float t=0;Live && t<seek;t+=Tick())
                {
                    if(!sent && t>.15f){ Cue("bait",rune); sent=true; }
                    art.Begin(clock);
                    art.Halo(rune,sealRadius,t/seek,false);
                    art.End();
                    yield return null;
                }
                if(!Live) yield break;
                boss.CurrentAttackType=AttackType.Jump;
                boss.LookAtPlayer=false;
                boss.transform.forward=Unit(P-B);
                landing=HandlesContact=true;
                landed=false;
                Pose("attack_3_charge");
                float age=0;
                while(Live && !airborne && age<1.2f)
                {
                    art.Begin(clock);
                    art.Halo(rune,sealRadius,1f,false);
                    art.End();
                    yield return null;
                    age+=Tick();
                }
                if(!Live) yield break;
                if(!airborne)
                {
                    landing=HandlesContact=false;
                    Pose("idle");
                    Clear();
                    Note("Missing jump event, cancel leap");
                    yield break;
                }

                var target=new Vector3(Mathf.Clamp(P.x,-5.1f,5.1f),0,Mathf.Clamp(P.z,-11.2f,11.2f));
                bool cracked=(target-rune).sqrMagnitude<=sealRadius*sealRadius;
                Cast("RỜI VÙNG ĐỎ","LEAVE THE RED ZONE");
                var escape=Unit(-target);
                if(target.sqrMagnitude<1f) escape=Vector3.back;
                float hidden=fast ? .29f : .42f;
                float lockTime=hidden+.628f;
                sent=false;
                bool descending=false;
                age=0;
                while(Live && (!landed || Time.timeScale<=0) && age<lockTime+.5f)
                {
                    if(!sent && age>.15f){ Cue("dodge",target+escape*3.65f); sent=true; }
                    if(!descending && age>=hidden)
                    {
                        descending=true;
                        boss.navigationHandler.Teleport(target);
                        boss.transform.forward=escape;
                        Pose("attack_3_finish");
                    }
                    art.Begin(clock);
                    art.Disc(target,impact,age/lockTime,false);
                    art.Halo(rune,sealRadius,1f,false);
                    art.End();
                    yield return null;
                    age+=Tick();
                }
                if(!Live) yield break;
                landing=false;
                if(!landed)
                {
                    boss.enemyCollider.enabled=true;
                    airborne=HandlesContact=false;
                    Pose("idle");
                    Clear();
                    Note("Missing land event, cancel strike");
                    yield break;
                }
                Note($"Landed / locked {age:F2}s / seal {cracked} / radius {impact:F2}");
                if((P-B).magnitude<=impact+body) Hit("Slam",(float)boss.Damage*4.65f);
                if(!Live) yield break;
                for(float t=0;Live && t<.4f;t+=Tick())
                {
                    art.Begin(clock);
                    art.Disc(B,impact,t/.4f,true);
                    art.End();
                    yield return null;
                }
                if(!Live) yield break;
                HandlesContact=false;
                boss.LookAtPlayer=true;
                Pose("idle");
                if(cracked)
                {
                    breaks++;
                    Cast("VỠ GIÁP • BẮN NGAY","ARMOR BROKEN • FIRE NOW");
                    boss.ReceivedDamageMultiplierStat.AddMultiplier(exposed);
                    exposedNow=true;
                    Cue("punish",P);
                    const float duration=2.1f;
                    for(float t=0;Live && t<duration;t+=Tick())
                    {
                        art.Begin(clock);
                        art.Halo(B,1.74f,1-t/duration,true);
                        art.End();
                        yield return null;
                    }
                    RestoreArmor();
                }
                else yield return Backlash();
                if(Live) Clear();
            }

            void RestoreArmor()
            {
                if(!exposedNow) return;
                exposedNow=false;
                boss.ReceivedDamageMultiplierStat.RemoveMultiplier(exposed);
            }

            public IEnumerator Fight()
            {
                yield return Wait(.85f);
                Note($"Golem / Ranger radius {body:F2} / effects {(GraphicsEffectsSettings.IsHigh ? "high" : "reduced")}");
                while(Live)
                {
                    cycle++;
                    bool crushFirst=cycle>1 && Random.value<.5f;
                    for(int move=0;move<4 && Live;move++)
                    {
                        if(!fast && boss.healthbar.HP<=boss.healthbar.MaxHP*.5f)
                        {
                            fast=true;
                            Cast("GIAI ĐOẠN 2","PHASE 2");
                            yield return Wait(.48f);
                            if(!Live) yield break;
                        }
                        switch(move)
                        {
                            case 0: yield return crushFirst ? Grind() : Faults(); break;
                            case 1: yield return crushFirst ? Faults() : Grind(); break;
                            case 2: yield return Tide(); break;
                            case 3: yield return Sundering(); break;
                        }
                    }
                    if(Live) yield return Wait(fast ? .25f : .48f);
                }
            }

            public void Dispose()
            {
                if(ended) return;
                ended=true;
                RestoreArmor();
                boss.LookAtPlayer=oldLook;
                SpinParticles(false);
                if(airborne && boss.IsAlive) boss.enemyCollider.enabled=true;
                art.Dispose();
                double elapsed=Time.realtimeSinceStartupAsDouble-started;
                Note($"Golem cleanup / {breaks} breaks / {hits} hits / {(Time.renderedFrameCount-frame)/System.Math.Max(.001,elapsed):F1} fps");
            }
        }
    }
}
