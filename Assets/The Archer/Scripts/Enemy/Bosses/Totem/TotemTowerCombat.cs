using System.Collections;
using System.Collections.Generic;
using MrX.Projectile;
using UnityEngine;

namespace MrX.Enemy
{
    public partial class TotemBossBehavior
    {
#if UNITY_EDITOR
        public event System.Action<string> TrialAction;
        public event System.Action<string,Vector3,float> TrialCue;
#endif
        TowerCombat towerCombat;

        // Sample transforms after movement and animation. This never drives a collider.
        void LateUpdate() => towerCombat?.RenderEffects();

        void EndTowerCombat()
        {
            towerCombat?.Dispose();
            towerCombat=null;
        }

        // The three heads share one attack clock in the tower.
        sealed class TowerCombat : System.IDisposable
        {
            readonly TotemBossBehavior boss;
            readonly PlayerBehavior hero;
            readonly TotemTowerMarks marks=new TotemTowerMarks();
            TotemTowerMarks effects;
            readonly Dictionary<AbstractProjectile,Renderer[]> models=new Dictionary<AbstractProjectile,Renderer[]>();
            readonly HashSet<Renderer> hiddenModels=new HashSet<Renderer>();
            readonly Dictionary<AbstractProjectile,Collider> fists=new Dictionary<AbstractProjectile,Collider>();
            readonly HashSet<AbstractProjectile> struck=new HashSet<AbstractProjectile>();
            struct Crack { public Vector3 center; public float born; }
            readonly List<Crack> impacts=new List<Crack>(3);
            readonly List<AbstractProjectile> hands=new List<AbstractProjectile>(8);
            readonly List<AbstractProjectile> wind=new List<AbstractProjectile>(16);
            readonly List<AbstractProjectile> beams=new List<AbstractProjectile>(20);
            readonly float rate;
            enum Move { Quake, Wheel, Press, Storm }
            static readonly Move[][] Patterns =
            {
                new[] { Move.Quake, Move.Wheel, Move.Press, Move.Storm },
                new[] { Move.Wheel, Move.Storm, Move.Quake, Move.Press },
                new[] { Move.Press, Move.Quake, Move.Storm, Move.Wheel }
            };
            int lastPattern=-1;
            Move? lastMove;
            readonly float oldSpeed;
            bool done;
            int cycle;
            int startFrame;
            double startTime;
            Vector3 B => Floor(boss.transform.position);
            Vector3 P => Floor(hero.transform.position);
            bool Live => !done && boss && boss.isActiveAndEnabled && boss.IsAlive && hero && hero.IsAlive &&
                         StageController.IsTowerRun && !StageController.IsResultFinalized;
            bool Enraged => boss.healthbar.HP<=boss.healthbar.MaxHP*.5f;
            static Vector3 Floor(Vector3 v) => new Vector3(v.x,0,v.z);
            static Vector3 Turn(Vector3 dir,float angle) => Quaternion.AngleAxis(angle,Vector3.up)*dir;
            float Damage(float power) => boss.ScaleDamageAgainstPlayer((float)boss.Damage*power);

            public TowerCombat(TotemBossBehavior owner, PlayerBehavior player)
            {
                boss=owner;
                rate=StageController.Tower?[1].Tempo ?? 1.15f;
                hero=player;
                oldSpeed=boss.animator.GetFloat(ATTACK_1_SPEED_MULTIPLIER_FLOAT);
            }

            [System.Diagnostics.Conditional("UNITY_EDITOR")]
            void Note(string label)
            {
#if UNITY_EDITOR
                boss.TrialAction?.Invoke(label);
#endif
            }
            [System.Diagnostics.Conditional("UNITY_EDITOR")]
            void Cue(string cue,Vector3 point,float side=0f)
            {
#if UNITY_EDITOR
                boss.TrialCue?.Invoke(cue,point,side);
#endif
            }
            void Cast(string vi,string en)
            {
                StageController.GameScreen.BossProgressbar.ShowTowerCast(vi,en);
                Note(vi);
            }

            void Pose(string state) => boss.animator.CrossFadeInFixedTime("Base Layer.totem_"+state,.08f,0,0);
            IEnumerator Wait(float duration)
            {
                float end=Time.time+duration;
                while(Live && Time.time<end)yield return null;
            }

            void ClearSigns(){marks.Begin();marks.End();}
            // Preserve the pooled renderer state. The low-effects mode retains the game's simple bodies.
            void SetModelHidden(AbstractProjectile shot,bool active)
            {
                if(!models.TryGetValue(shot,out var renderers))
                {
                    if(!active)return;
                    renderers=shot.GetComponentsInChildren<Renderer>(true);
                    models.Add(shot,renderers);
                }
                foreach(var model in renderers)
                {
                    if(!model)continue;
                    if(active && !model.forceRenderingOff)
                    {
                        hiddenModels.Add(model);
                        model.forceRenderingOff=true;
                    }
                    else if(!active && hiddenModels.Remove(model))model.forceRenderingOff=false;
                }
            }

            void RefreshEffects()
            {
                bool high=GraphicsEffectsSettings.IsHigh;
                foreach(var beam in beams)SetModelHidden(beam,high);
                foreach(var cyclone in wind)SetModelHidden(cyclone,high);
                if(!high)
                {
                    impacts.Clear();
                    effects?.Dispose();
                    effects=null;
                }
                Note(high?"Skill effects high":"Skill effects reduced");
            }

            public void RenderEffects()
            {
                if(done || Time.timeScale<=0f)return;
                float now=Time.time;
                bool high=GraphicsEffectsSettings.IsHigh;
                foreach(var hand in hands)
                {
                    if(!fists.TryGetValue(hand,out var hit) || !hit)continue;
                    if(hit.enabled)
                    {
                        if(struck.Add(hand) && high)impacts.Add(new Crack{center=hand.transform.position,born=now});
                    }
                    else if(struck.Contains(hand))
                    {
                        // The pooled animation outlasts contact. Do not leave a false hazard on the floor.
                        SetModelHidden(hand,true);
                    }
                }
                if(!high)return;
                if(effects==null && beams.Count==0 && wind.Count==0 && impacts.Count==0)return;
                effects??=new TotemTowerMarks(true);
                effects.Begin();
                bool radial=beams.Count>0 && beams.Count!=PressRows;
                if(radial)effects.SunCrown(B,now);
                for(int i=0;i<beams.Count;i++)
                {
                    var beam=(TotemLaserProjectileBehavior)beams[i];
                    if(!beam||!beam.isActiveAndEnabled)continue;
                    var tr=beam.transform;
                    effects.SunRay(tr.position,tr.forward,beam.Length,now,i,radial);
                }
                for(int i=0;i<wind.Count;i++)
                {
                    var cyclone=wind[i];
                    if(!cyclone||!cyclone.isActiveAndEnabled)continue;
                    var p=cyclone.transform.position;
                    if(Mathf.Abs(p.z)<11.9f)effects.Vortex(p,now,i);
                }
                for(int i=impacts.Count-1;i>=0;i--)
                {
                    float t=(now-impacts[i].born)/.36f;
                    if(t>=1f)impacts.RemoveAt(i);
                    else effects.Fracture(impacts[i].center,t);
                }
                effects.End();
            }

            void Restore(AbstractProjectile shot)
            {
                shot.onProjectileHidden-=Hidden;
                SetModelHidden(shot,false);
                struck.Remove(shot);
            }

            void Hidden(AbstractProjectile shot)
            {
                Restore(shot);
                if(!hands.Remove(shot) && !wind.Remove(shot))beams.Remove(shot);
            }
            void Track(AbstractProjectile shot,List<AbstractProjectile> list,float damage)
            {
                list.Add(shot);
                shot.onProjectileHidden+=Hidden;
                shot.LaunchFromEnemy(damage,boss.Accuracy,boss.Element);
                if(list!=hands)SetModelHidden(shot,GraphicsEffectsSettings.IsHigh);
                else if(!fists.ContainsKey(shot))fists.Add(shot,shot.GetComponent<Collider>());
            }
            void Clear(List<AbstractProjectile> list)
            {
                foreach(var shot in list)
                {
                    if(!shot)continue;
                    Restore(shot);
                    if(shot.isActiveAndEnabled)shot.Clear();
                }
                list.Clear();
            }

            // Only the falling fist's own OnHandSlammed animation event enables damage.
            void Drop(Vector3 at,float damage,TotemHandBehavior.Impact impact)
            {
                var hand=StageController.ProjectilesManager.GetProjectile<TotemHandBehavior>(boss.fistPrefab);
                hand.TowerImpact=impact;
                hand.transform.SetPositionAndRotation(at,Quaternion.identity);
                Track(hand,hands,damage);
            }

            IEnumerator Quake(bool punish)
            {
                bool fast=Enraged;
                Cast(punish ? "PHÁN QUYẾT" : "QUYỀN ĐỊA CHẤN",punish ? "JUDGMENT" : "QUAKE FISTS");
                Pose("attack_3_charge");
                yield return Wait((punish?.28f:.42f)/rate);
                int hits=punish ? 1 : fast ? 4 : 3;
                for(int i=0;i<hits && Live;i++)
                {
                    bool heavy=punish || i==hits-1;
                    var center=P;
                    // The last row can close either diagonal. The perpendicular exit is never targeted again.
                    float tilt=heavy ? Random.Range(-1,2)*42f : 0f;
                    var row=Turn(Vector3.forward,tilt);
                    var up=center+row*2.1f;
                    var down=center-row*2.1f;
                    float windup=Mathf.Max(.32f,(punish?.48f:fast?.37f:.49f)/rate);
                    float start=Time.time;
                    bool signalled=false;
                    Pose("attack_3");
                    GameController.AudioManager.PlayAudio(boss.monkeyJumpingSound);
                    while(Live && Time.time-start<windup)
                    {
                        float elapsed=Time.time-start;
                        marks.Begin();
                        marks.Slam(center,1f,elapsed/windup);
                        if(heavy)
                        {
                            marks.Slam(up,1f,elapsed/windup);
                            marks.Slam(down,1f,elapsed/windup);
                        }
                        marks.End();
                        if(elapsed>.17f && !signalled)
                        {
                            signalled=true;
                            var right=Vector3.Cross(Vector3.up,row)*2.45f;
                            var a=center+right;
                            var b=center-right;
                            Cue("slam",a.sqrMagnitude<b.sqrMagnitude?a:b);
                        }
                        yield return null;
                    }
                    if(!Live)yield break;
                    var damage=punish ? hero.MaxHP*.50f : Damage(heavy?2.8f:1.8f);
                    var impact=new TotemHandBehavior.Impact();
                    Drop(center,damage,impact);
                    if(heavy){Drop(up,damage,impact);Drop(down,damage,impact);}
                    Note($"Fist {(i+1)}/{hits} at {center:F1}, heavy={heavy}, base {damage:F1}");
                    GraphicsEffectsSettings.PlayEffect(boss.monkeyHeadSlamParticle);
                    yield return Wait(.38f);
                    if(!Live)yield break;
                    ClearSigns();
                    yield return Wait((fast?.11f:.20f)/rate);
                }
                if(!Live)yield break;
                Pose("idle");
                yield return Wait(.55f/rate);
            }

            // Diameter of Ranger = 1. At 5.3 units, 18/20 beams leave 1.63/1.45 units
            // between damage boxes. At the wall, the parallel wave below closes the outer gaps.
            const float Orbit=5.3f;
            const float BeamWidth=.21f;
            const float BeamHeight=.87f;
            static Vector3 Ray(Vector3 axis,float angle,int i,int count)
                => Turn(axis,angle+360f*(i+.5f)/count);

            static float TowerReach(Vector3 p, Vector3 d)
            {
                float x=Mathf.Abs(d.x)<.001f ? float.PositiveInfinity : (Mathf.Sign(d.x)*5.95f-p.x)/d.x;
                float z=Mathf.Abs(d.z)<.001f ? float.PositiveInfinity : (Mathf.Sign(d.z)*11.75f-p.z)/d.z;
                return Mathf.Max(0f,Mathf.Min(x,z));
            }

            void FireBeam(Vector3 from,Vector3 dir,float damage)
            {
                var beam=StageController.ProjectilesManager.GetProjectile<TotemLaserProjectileBehavior>(boss.totemLaserPrefab);
                beam.TowerRay=true;
                beam.transform.localScale=new Vector3(2.1f,1.5f,1f);
                beam.transform.SetPositionAndRotation(from+Vector3.up*BeamHeight,Quaternion.LookRotation(dir));
                Track(beam,beams,damage);
            }

            // Short ramps keep the peak speed below Ranger's normal walking speed.
            static float Ramp(float t)
            {
                const float edge=.12f;
                if(t<edge) return t*t/(2f*edge*(1f-edge));
                if(t>1f-edge) return 1f-(1f-t)*(1f-t)/(2f*edge*(1f-edge));
                return (t-edge*.5f)/(1f-edge);
            }

            IEnumerator SunWheel()
            {
                bool fast=Enraged;
                int count=fast?20:18;
                var origin=B;
                Vector3 axis=P.z>B.z ? Vector3.forward : Vector3.back;
                float angle=Mathf.Clamp(Vector3.SignedAngle(axis,P-origin,Vector3.up),-42f,42f);
                float side=Mathf.Abs(angle)>12f ? -Mathf.Sign(angle) : (Random.value<.5f?-1f:1f);
                Vector3 safe=origin+Turn(axis,angle)*Orbit;
                // A player who just finished a melee attack has time to retreat to the first open ring.
                float prep=Mathf.Max((fast?1f:1.25f)/rate,.3f+Vector3.Distance(P,safe)/4.9f);
                Cast("NHẬT LUÂN","SUN WHEEL");
                Pose("attack_1_charge");
                float start=Time.time;
                bool signalled=false;
                while(Live && Time.time-start<prep)
                {
                    float t=(Time.time-start)/prep;
                    marks.Begin();
                    for(int i=0;i<count;i++)
                    {
                        var d=Ray(axis,angle,i,count);
                        var p=origin+d*.68f;
                        marks.Lane(p,p+d*TowerReach(p,d),BeamWidth,t);
                    }
                    GuideWheel(origin,axis,angle,side,count);
                    marks.End();
                    if(!signalled && Time.time-start>.16f)
                    {
                        signalled=true;
                        Cue("sweep",safe);
                    }
                    yield return null;
                }
                if(!Live)yield break;
                ClearSigns();
                boss.animator.SetFloat(ATTACK_1_SPEED_MULTIPLIER_FLOAT,(fast?.42f:.32f)*rate);
                Pose("attack_1");
                GameController.AudioManager.PlayAudio(boss.laserActivationSound);
                var damage=Damage(2.2f);
                for(int i=0;i<count;i++)
                {
                    var d=Ray(axis,angle,i,count);
                    FireBeam(origin+d*.68f,d,damage);
                }
                int passes=fast?3:2;
                // The short opening sometimes continues in the same direction after braking.
                bool feint=Random.value<.5f;
                Note($"Wheel {count} rays, {passes} passes / rate {rate:F2} / feint {feint}");
                for(int pass=0;pass<passes && Live;pass++)
                {
                    if(pass>0)
                    {
                        bool keep=pass==1 && feint && Mathf.Abs(angle+side*21f)<48f;
                        if(!keep)side=-side;
                        Cast(keep?"NHẬT LUÂN • LƯỚT TIẾP":"NHẬT LUÂN • ĐẢO CHIỀU",keep?"SUN WHEEL • SWEEP AGAIN":"SUN WHEEL • REVERSE");
                        marks.Begin();
                        GuideWheel(origin,axis,angle,side,count);
                        marks.End();
                        yield return Wait((fast?.39f:.48f)/rate);
                        if(!Live)yield break;
                        ClearSigns();
                    }
                    float span=pass==0 && feint ? Random.Range(18f,27f) : Random.Range(37f,57f);
                    float from=angle;
                    float to=Mathf.Clamp(from+side*span,-49f,49f);
                    float speed=Mathf.Min(4.65f,(fast?4.05f:3.52f)*rate);
                    float duration=Mathf.Max(.35f,Mathf.Abs(to-from)*Mathf.Deg2Rad*Orbit/(.88f*speed));
                    start=Time.time;
                    while(Live)
                    {
                        float t=Mathf.Clamp01((Time.time-start)/duration);
                        angle=Mathf.Lerp(from,to,Ramp(t));
                        for(int i=0;i<beams.Count;i++)
                        {
                            var d=Ray(axis,angle,i,count);
                            beams[i].transform.SetPositionAndRotation(origin+d*.68f+Vector3.up*BeamHeight,Quaternion.LookRotation(d));
                        }
                        Cue("sweep",origin+Turn(axis,angle)*Orbit);
                        if(t>=1f)break;
                        yield return null;
                    }
                }
                if(!Live)yield break;
                Clear(beams);
                Pose("idle");
                Cue("rest",P);
                yield return Wait(.75f/rate);
            }

            void GuideWheel(Vector3 origin,Vector3 axis,float angle,float side,int count)
            {
                for(int i=0;i<count;i+=3)
                {
                    var d=Turn(axis,angle+360f*i/count);
                    var p=origin+d*Orbit;
                    if(Mathf.Abs(p.x)<5.45f && Mathf.Abs(p.z)<11.1f)
                        marks.Guide(p,Vector3.Cross(Vector3.up,d)*side);
                }
            }

            // Unlike radial rays these lanes stay tight even at the far wall.
            // A 1.57 pitch minus a .21 collider leaves 1.36 for a 1.00-wide player.
            const float PressPitch=1.57f;
            const int PressRows=15;
            const float SlideDelay=.47f;

            void GuidePress(float shift,float side,float progress,float flash=0f)
            {
                Vector3 player=P;
                // Flank the character so the model never covers both direction indicators.
                for(int i=-PressRows/2;i<PressRows/2;i++)
                {
                    float z=(i+.5f)*PressPitch+shift;
                    if(Mathf.Abs(player.z-z)>2.5f)continue;
                    if(player.x>-4.3f)marks.SlideGuide(new Vector3(player.x-1.12f,0,z),side,progress,flash);
                    if(player.x< 4.3f)marks.SlideGuide(new Vector3(player.x+1.12f,0,z),side,progress,flash);
                }
            }

            IEnumerator Press()
            {
                const float pitch=PressPitch;
                const int rows=PressRows;
                bool fast=Enraged;
                float side=Random.value<.5f?1f:-1f;
                float shift=-side*.65f;
                float z=Mathf.Clamp(P.z,-7f,7f);
                float gap=(Mathf.Floor((z-shift)/pitch)+.5f)*pitch;
                var stand=new Vector3(Mathf.Clamp(P.x,-4.7f,4.7f),0f,gap);
                var direction=Random.value<.5f?Vector3.left:Vector3.right;
                var edge=-direction*5.95f;
                float prep=Mathf.Max((fast?.86f:1.03f)/rate,.29f+Vector3.Distance(P,stand+Vector3.forward*shift)/4.8f);
                Cast("THIÊN LA • ÉP KHE","SKY NET • FIND THE GAP");
                Pose("attack_1_charge");
                float start=Time.time;
                while(Live && Time.time-start<prep)
                {
                    marks.Begin();
                    for(int i=0;i<rows;i++)
                    {
                        var p=edge+Vector3.forward*((i-7)*pitch+shift);
                        marks.Lane(p,p+direction*11.9f,BeamWidth,(Time.time-start)/prep);
                    }
                    GuidePress(shift,side,0f);
                    marks.End();
                    if(Time.time-start>.16f) Cue("sweep",stand+Vector3.forward*shift);
                    yield return null;
                }
                if(!Live)yield break;
                Pose("attack_1");
                GameController.AudioManager.PlayAudio(boss.laserActivationSound);
                float damage=Damage(2.35f);
                for(int i=0;i<rows;i++)
                    FireBeam(edge+Vector3.forward*((i-7)*pitch+shift),direction,damage);
                Note($"Press {rows} rays / pitch {pitch:F2} / clear {pitch-BeamWidth:F2}");
                start=Time.time;
                while(Live && Time.time-start<SlideDelay)
                {
                    marks.Begin();
                    GuidePress(shift,side,(Time.time-start)/SlideDelay);
                    marks.End();
                    yield return null;
                }
                if(!Live)yield break;
                Note($"Press slide / warned {Time.time-start:F2}s / side {side}");
                float duration=(fast?.53f:.65f)/rate;
                start=Time.time;
                while(Live)
                {
                    float t=Mathf.Clamp01((Time.time-start)/duration);
                    shift=side*Mathf.Lerp(-.65f,.74f,Ramp(t));
                    marks.Begin();
                    GuidePress(shift,side,1f,Mathf.Clamp01(1f-(Time.time-start)/.14f));
                    marks.End();
                    for(int i=0;i<beams.Count;i++)
                        beams[i].transform.position=edge+Vector3.forward*((i-7)*pitch+shift)+Vector3.up*BeamHeight;
                    Cue("sweep",stand+Vector3.forward*shift);
                    if(t>=1f)break;
                    yield return null;
                }
                if(!Live)yield break;
                ClearSigns();
                yield return Wait(.18f);
                if(!Live)yield break;
                Clear(beams);
                Pose("idle");
                Cue("rest",P);
                yield return Wait(.54f/rate);
            }

            // Two gates, two seals. The seal is collected by position, even in manual play.
            int seals;
            const float Spacing=1.18f;
            const float SealRadius=.74f;
            readonly int[] lanes=new int[7];

            // Allow centre, same-side and cross-arena pairs. Never force a sprint from edge to edge.
            int PickLane(int? previous)
            {
                var player=P;
                var bossPos=B;
                int count=0;
                for(int i=-3;i<=3;i++)
                {
                    if(previous.HasValue)
                    {
                        int steps=Mathf.Abs(i-previous.Value);
                        if(steps<2 || steps>4)continue;
                    }
                    else
                    {
                        float distance=Mathf.Abs(i*Spacing-player.x);
                        if(distance<1f || distance>4.75f)continue;
                    }
                    // When starting beside the boss, move clear before asking for a crossing.
                    if(Mathf.Abs(player.z-bossPos.z)<2.3f && (i*Spacing-bossPos.x)*(player.x-bossPos.x)<0f)
                        continue;
                    lanes[count++]=i;
                }
                if(count>0)return lanes[Random.Range(0,count)];
                // A missed first seal may leave the player on the wrong side of the room.
                return player.x<0f ? -2 : 2;
            }

            IEnumerator Gate(int gate,int opening)
            {
                bool fast=Enraged;
                float direction=P.z>B.z ? 1f : -1f;
                float safeZ=B.z+direction*Mathf.Max(2.3f,Mathf.Abs(P.z-B.z));
                var seal=new Vector3(opening*Spacing,0f,Mathf.Clamp(safeZ,-7.25f,8f));
                float spawnZ=seal.z-direction*6.8f;
                if(spawnZ>10.3f)spawnZ=10.3f;
                var forward=Vector3.forward*direction;
                float speed=(fast?8.4f:7.2f)*rate;
                float travel=Mathf.Abs(spawnZ-seal.z)/speed;
                float warning=Mathf.Max((fast?.67f:.78f)/rate,.45f+Vector3.Distance(P,seal)/4.8f-travel);
                Cast(gate==0?"CỔNG BÃO • CHẠM ẤN":"CỔNG BÃO • ẤN THỨ HAI",gate==0?"STORM GATE • TOUCH SEAL":"STORM GATE • SEAL 2");
                float start=Time.time;
                bool signalled=false,launched=false,collected=false;
                float hold=0f;
                while(Live && Time.time-start<warning+travel+.40f)
                {
                    float elapsed=Time.time-start;
                    marks.Begin();
                    if(!signalled && elapsed>=.17f)
                    {
                        signalled=true;
                        Cue("seal",seal);
                    }
                    if(!collected)
                    {
                        hold=(P-seal).sqrMagnitude<=SealRadius*SealRadius ? hold+Time.deltaTime : 0f;
                        marks.Seal(seal,SealRadius,Mathf.Min(1f,hold/.20f));
                        if(hold>=.20f)
                        {
                            collected=true;
                            seals++;
                            Cast(seals==1?"ĐOẠT ẤN 1/2":"ĐOẠT ẤN 2/2",seals==1?"SEALS CLAIMED 1/2":"SEALS CLAIMED 2/2");
                            GameController.AudioManager.PlayAudio(boss.laserActivationSound);
                        }
                    }
                    else marks.GateCenter(seal);
                    if(!launched)
                    {
                        bool firing=elapsed>=warning;
                        float damage=firing ? Damage(1.75f) : 0f;
                        for(int i=-5;i<=5;i++)
                        {
                            if(i==opening)continue;
                            var at=new Vector3(i*Spacing,0,spawnZ);
                            if(!firing)
                            {
                                marks.Lane(at,at+forward*8.5f,1f,elapsed/warning);
                                continue;
                            }
                            var cyclone=StageController.ProjectilesManager.GetProjectile<TotemTornadoBehavior>(boss.tornadoPrefab);
                            cyclone.transform.SetPositionAndRotation(at+Vector3.up*.15f,Quaternion.LookRotation(forward));
                            cyclone.TowerGate=true;
                            Track(cyclone,wind,damage);
                            cyclone.IgnoresObstacles=true;
                            cyclone.Speed=speed;
                        }
                        if(firing)
                        {
                            launched=true;
                            Note($"Gate {gate+1} / 10 cyclones / seal {seal:F1} / speed {speed:F1}");
                        }
                    }
                    marks.End();
                    yield return null;
                }
                if(Live)
                {
                    Note($"Gate exit / live cyclones {wind.Count} / collected={collected}");
                    ClearSigns();
                }
            }

            IEnumerator Storm()
            {
                seals=0;
                Pose("attack_2_charge");
                yield return Wait(.40f/rate);
                if(!Live)yield break;
                Pose("attack_2");
                foreach(var trail in boss.tornadoWingsTrails)trail.SetActive(GraphicsEffectsSettings.IsHigh);
                int first=PickLane(null);
                yield return Gate(0,first);
                if(!Live)yield break;
                yield return Gate(1,PickLane(first));
                if(!Live)yield break;
                foreach(var trail in boss.tornadoWingsTrails)trail.SetActive(false);
                yield return Wait(.50f);
                if(!Live)yield break;
                Clear(wind);
                if(seals<2)
                {
                    yield return Quake(true);
                    yield break;
                }
                Pose("idle");
                Cast("VỠ ẤN • CHOÁNG","SEAL BROKEN • STUNNED");
                var before=boss.healthbar.HP;
                boss.TakeReflectedDamage(boss.healthbar.MaxHP*.06f);
                if(!Live)yield break;
                Note($"Two seals / reflected {before-boss.healthbar.HP:F0} / exposed 1.7s");
                Cue("rest",P);
                yield return Wait(1.7f);
            }

            public IEnumerator Fight()
            {
                startTime=Time.realtimeSinceStartupAsDouble;
                startFrame=Time.renderedFrameCount;
                GraphicsEffectsSettings.Changed+=RefreshEffects;
                RefreshEffects();
                yield return Wait(1.05f);
                while(Live)
                {
                    cycle++;
                    int pattern=lastPattern<0 ? Random.Range(0,Patterns.Length) :
                        (lastPattern+Random.Range(1,Patterns.Length))%Patterns.Length;
                    lastPattern=pattern;
                    var sequence=Patterns[pattern];
                    // A different sequence may still begin with the previous finishing move.
                    int offset=sequence[0]==lastMove ? 1 : 0;
                    Note($"Cycle {cycle} / {(Enraged?"rage":"normal")} / pattern {pattern} / offset {offset}");
                    for(int i=0;i<sequence.Length && Live;i++)
                    {
                        var move=sequence[(i+offset)%sequence.Length];
                        lastMove=move;
                        switch(move)
                        {
                            case Move.Quake: yield return Quake(false); break;
                            case Move.Wheel: yield return SunWheel(); break;
                            case Move.Press: yield return Press(); break;
                            case Move.Storm: yield return Storm(); break;
                        }
                    }
                    if(!Live)yield break;
                    Clear(hands);
                    Note($"Cycle complete / hands {hands.Count}, lasers {beams.Count}, wind {wind.Count}");
                    yield return Wait(.4f/rate);
                }
            }

            public void Dispose()
            {
                if(done)return;
                done=true;
                GraphicsEffectsSettings.Changed-=RefreshEffects;
                Clear(hands);
                Clear(wind);
                Clear(beams);
                foreach(var renderer in hiddenModels)if(renderer)renderer.forceRenderingOff=false;
                hiddenModels.Clear();
                effects?.Dispose();
                marks.Dispose();
                if(boss.animator)boss.animator.SetFloat(ATTACK_1_SPEED_MULTIPLIER_FLOAT,oldSpeed);
                foreach(var trail in boss.tornadoWingsTrails)if(trail)trail.SetActive(false);
                double elapsed=Time.realtimeSinceStartupAsDouble-startTime;
                Note($"Tower cleanup / hands {hands.Count}, lasers {beams.Count}, wind {wind.Count} / {(Time.renderedFrameCount-startFrame)/System.Math.Max(elapsed,.001):F1} fps");
            }
        }
    }
}


