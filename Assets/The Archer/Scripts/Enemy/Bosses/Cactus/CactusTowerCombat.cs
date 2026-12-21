using System.Collections;
using System.Collections.Generic;
using MrX.Projectile;
using UnityEngine;

namespace MrX.Enemy
{
    public partial class CactusBossBehavior
    {
        [Header("Thiên Tầng Tháp • Catus")]
        [Tooltip("Phần trăm HP tối đa trước phòng thủ khi trúng rễ không có nụ chắn. Mỗi chuỗi rễ chỉ xét trúng một lần.")]
        [SerializeField, Range(1, 100)] private int towerRootMaxHpPercent = 50;
        [Tooltip("Thời gian khóa hướng rễ lần đầu, tính bằng giây trước khi gai bắt đầu mọc.")]
        [SerializeField, Min(.35f)] private float towerRootWarning = .42f;
        [Tooltip("Thời gian khóa hướng lần hai nếu né được rễ nhưng chưa dùng nụ chặn.")]
        [SerializeField, Min(.35f)] private float towerPursuitWarning = .35f;
        [Tooltip("Tốc độ bay hướng ra ngoài của đạn Vạn Hoa, tính bằng đơn vị sân mỗi giây. Áp dụng cả sau khi đảo chiều.")]
        [SerializeField, Min(1f)] private float towerSpiralSpeed = 10.5f;

        TowerCombat towerCombat;
        void EndTowerCombat()
        {
            towerCombat?.Cleanup();
            towerCombat=null;
        }
#if UNITY_EDITOR
        // The editor recorder observes casts. It cannot drive the encounter or edit its timing.
        public float TowerSpiralSpeed => towerSpiralSpeed;
        public event System.Action<string> TowerAction;
        public event System.Action<string,Vector3,float> TowerCue;
#endif
        sealed class TowerCombat
        {
            readonly CactusBossBehavior boss;
            readonly PlayerBehavior hero;
            readonly HealthbarBehavior hp;
            readonly Animator anim;
            readonly GameObject spikePrefab, shotPrefab;
            readonly List<WaspChargeLineBehavior> lines;
            readonly List<CactusSpikeBehavior> bushes = new List<CactusSpikeBehavior>();
            readonly List<Flight> flights = new List<Flight>(96);
            readonly Vector3[] trailPoints = new Vector3[6];
            readonly CactusSpikeBehavior.RootStrike strike = new CactusSpikeBehavior.RootStrike();
            readonly List<CactusSpikeBehavior> roots = new List<CactusSpikeBehavior>();
            readonly CactusBloomArt art=new CactusBloomArt();
            readonly Transform model;
            readonly Collider body;
            readonly Vector3 home;
            readonly Material ribbonInk=new Material(Shader.Find("Sprites/Default")) {hideFlags=HideFlags.HideAndDontSave};
            readonly List<LineRenderer> ribbons=new List<LineRenderer>();
            readonly Stack<LineRenderer> spare=new Stack<LineRenderer>();
            const int BudCount = 4; // At most three fan warnings per bud, twelve lines on the prefab.
            readonly float[] budStart=new float[BudCount];
            readonly Vector3[] bloomGaps = new Vector3[BudCount];
            readonly Vector3[] dartDirections = new Vector3[BudCount * 3];
            readonly int[] dartCounts = new int[BudCount];
            bool chargingPods;
            int charged=-1;
            bool buried, wasActive;
            struct Flight
            {
                public SimpleProjectile shot;
                public LineRenderer ribbon;
                public Vector3 origin, direction, scale;
                public float speed, curl, born, distance;
            }
            bool finished, hadEvents;
            int turn, blocked, fired, round;
            float attackPower;
            Vector3 P => Flat(hero.transform.position);
            Vector3 B => Flat(boss.transform.position);
            static Vector3 Flat(Vector3 v) => new Vector3(v.x,0,v.z);
            static Vector3 Rotate(Vector3 d,float angle) => Quaternion.AngleAxis(angle,Vector3.up)*d;
            bool Alive => !finished && boss && hero && boss.isActiveAndEnabled && boss.IsAlive && hero.IsAlive &&
                StageController.IsTowerRun && !StageController.IsResultFinalized;
            public TowerCombat(CactusBossBehavior b, PlayerBehavior p)
            {
                boss=b; hero=p;
                body=b.enemyCollider;
                model=b.graphicsObject.transform;
                home=model.localPosition;
                anim=b.animator;
                hp=b.healthbar;
                lines=b.warningLines;
                spikePrefab=b.spikePrefab;
                shotPrefab=b.flexAttackProjectilePrefab;
                hadEvents=anim.fireEvents;
                anim.fireEvents=false;
                boss.LookAtPlayer=true;
            }

            [System.Diagnostics.Conditional("UNITY_EDITOR")]
            void Note(string action)
            {
#if UNITY_EDITOR
                boss.TowerAction?.Invoke(action);
#endif
            }

            [System.Diagnostics.Conditional("UNITY_EDITOR")]
            void Signal(string cue, Vector3 position, float value=0)
            {
#if UNITY_EDITOR
                boss.TowerCue?.Invoke(cue, position, value);
#endif
            }

            void Cast(string vi, string en)
            {
                StageController.GameScreen.BossProgressbar.ShowTowerCast(vi,en);
                // Use one roll per attack, including all projectiles in a volley.
                attackPower=boss.ScaleDamageAgainstPlayer((float)boss.Damage);
            }

            void Pose(string state) => anim.CrossFadeInFixedTime("Base Layer.cactus_"+state,.08f,0,0);
            static Vector3 BoundsXZ(Vector3 v) => new Vector3(Mathf.Clamp(v.x,-4.95f,4.95f),0,Mathf.Clamp(v.z,-8,8));
            static Vector3 Unit(Vector3 d) => d.sqrMagnitude>.001f ? d.normalized : Vector3.back;
            static Vector3 At(in Flight f, float t)
            {
                var ray = f.curl == 0f ? f.direction : Rotate(f.direction, f.curl * t);
                return f.origin + ray * (.48f + t * f.speed);
            }
            static Color Pink => new Color(1f,.075f,.29f,.92f);
            static Color Amber => new Color(1f,.47f,.02f,.95f);
            LineRenderer GetRibbon(Color c)
            {
                LineRenderer ribbon;
                if(spare.Count==0)
                {
                    var go = new GameObject("Catus • Petal trail") { hideFlags=HideFlags.DontSave };
                    ribbon=go.AddComponent<LineRenderer>();
                    ribbon.sharedMaterial=ribbonInk;
                    ribbon.useWorldSpace=true;
                    ribbon.numCapVertices=3;
                    ribbon.positionCount=6;
                    ribbon.startWidth=.32f; ribbon.endWidth=.015f;
                    ribbons.Add(ribbon);
                }
                else ribbon=spare.Pop();
                ribbon.startColor=c;
                ribbon.endColor=new Color(c.r,c.g,c.b,0f);
                ribbon.enabled=true;
                return ribbon;
            }
            void ForgetFlight(int i)
            {
                var s=flights[i].shot;
                if(s)
                {
                    s.onProjectileHidden-=OnHidden;
                    s.transform.localScale=flights[i].scale;
                }
                var trail=flights[i].ribbon;
                if(trail){trail.enabled=false;spare.Push(trail);}
                flights.RemoveAt(i);
            }
            void OnHidden(AbstractProjectile item)
            {
                for(int i=flights.Count-1;i>=0;--i)
                    if(flights[i].shot==item) {ForgetFlight(i);break;}

            }
            void Fire(Vector3 from,Vector3 d,float speed,float curl,float damage,Color tint,float distance=21f)
            {
                var s=StageController.ProjectilesManager.GetProjectile<SimpleProjectile>(shotPrefab);
                var f=new Flight { shot=s, scale=s.transform.localScale, ribbon=GraphicsEffectsSettings.IsHigh ? GetRibbon(tint) : null, origin=from+Vector3.up*.86f, direction=d,
                    speed=speed, curl=curl, born=Time.time, distance=distance };
                var spawn = f.origin + d * .48f;
                s.transform.SetPositionAndRotation(spawn,Quaternion.LookRotation(d));
                s.transform.localScale=Vector3.one*1.35f;
                if (f.ribbon)
                {
                    for (int j = 0; j < trailPoints.Length; ++j) trailPoints[j] = spawn;
                    f.ribbon.SetPositions(trailPoints);
                }
                s.onProjectileHidden+=OnHidden;
                flights.Add(f);
                // Retain the actual projectile trigger and damage path, own the curved trajectory only.
                s.LaunchFromEnemy(attackPower * (damage / 15f),boss.Accuracy,boss.Element);
                s.Speed=0;
                fired++;
            }
            void Fly()
            {
                for(int i=flights.Count-1;i>=0;i--)
                {
                    var f=flights[i];
                    if(!f.shot || !f.shot.isActiveAndEnabled){ ForgetFlight(i);continue; }
                    float t=Time.time-f.born;
                    var p=At(f,t);
                    if(t*f.speed>f.distance||Mathf.Abs(p.x)>6.65f||Mathf.Abs(p.z)>13.1f)
                    { f.shot.Hide();continue; }
                    if (f.curl == 0f) f.shot.transform.position = p;
                    else f.shot.transform.SetPositionAndRotation(p,Quaternion.LookRotation(At(f,t+.01f)-p));
                    if (f.ribbon)
                    {
                        trailPoints[0] = p;
                        for (int j = 1; j < trailPoints.Length; ++j)
                            trailPoints[j] = At(f, Mathf.Max(0,t-j*.042f));
                        f.ribbon.SetPositions(trailPoints);
                    }
                }
            }
            IEnumerator Drive()
            {
                while(Alive)
                {
                    if(Time.timeScale>0)
                    {
                        Fly();
                        for(int k=0;k<bushes.Count;k++)
                        {
                            var b=bushes[k]; if(!b)continue;
                            float age=Time.time-budStart[k];
                            if(age<0)continue;
                            float pulse=.5f+.5f*Mathf.Sin(age*9);
                            bool lit=chargingPods || charged==k;
                            art.Bloom(k,Flat(b.transform.position)+Vector3.up*1.52f,lit?1.04f+.14f*pulse:.78f,
                                Mathf.Min(1f,age*3f)*(lit?1:.64f+.10f*pulse),age*(lit?105:22),lit);
                        }
                    }
                    yield return null;
                }

                Cleanup();
            }
            IEnumerator Wait(float seconds)
            {
                float end=Time.time+seconds;
                while(Alive && Time.time<end) yield return null;
            }
            void Mark(Vector3 from, Vector3 dir, int i, float length, float width, float growTime=.14f)
            {
                if(i>=lines.Count)return;
                var l=lines[i];
                l.transform.SetPositionAndRotation(from+Vector3.up*.055f,Quaternion.LookRotation(dir));
                l.ShowFixed(length,growTime,width);
            }
            void Unmark(){foreach(var l in lines)if(l)l.Hide();}
            CactusSpikeBehavior Thorn(Vector3 pos,float warning,float damage, CactusSpikeBehavior.RootStrike heavy = null)
            {
                var s=StageController.ProjectilesManager.GetProjectile<CactusSpikeBehavior>(spikePrefab);
                s.transform.position=pos;
                float amount = heavy == null ? attackPower * (damage / 15f) : damage;
                s.LaunchTower(amount,boss.Accuracy,boss.Element,warning,heavy);
                return s;
            }
            void ClearRoots()
            {
                foreach(var s in roots) if(s && s.isActiveAndEnabled) s.Clear();
                roots.Clear();
            }
            void RemoveBud(int idx)
            {
                var s=bushes[idx];
                if(s && s.isActiveAndEnabled) s.Clear();
                bushes[idx]=null;
                art.Hide(idx);
                if(charged==idx)charged=-1;
            }
            void ClearBushes()
            {
                for(int k=0;k<bushes.Count;k++) RemoveBud(k);
                bushes.Clear();
            }
            // The first bud in each pair follows the Ranger. The other covers a flank.
            // Search back into the arena when a wall or a previous bud obstructs the preferred spot.
            Vector3 SeedSpot(Vector3 anchor, Vector3 direction, bool flank)
            {
                var best=BoundsXZ(anchor);
                float bestClearance=-1f;
                for(int i=flank?0:-1;i<24;i++)
                {
                    float angle = ((i+1)/2)*30f*(i%2==0 ? -1 : 1);
                    float radius = i<0 ? 0 : i<12 ? 3.6f : 5.2f;
                    var spot=BoundsXZ(anchor+Rotate(direction,angle)*radius);
                    float clearance=(spot-B).sqrMagnitude;
                    if (flank) clearance=Mathf.Min(clearance,(spot-anchor).sqrMagnitude);
                    foreach(var bud in bushes)
                        clearance=Mathf.Min(clearance,(spot-Flat(bud.transform.position)).sqrMagnitude);
                    if(clearance>=4f)return spot;
                    if(clearance>bestClearance){bestClearance=clearance;best=spot;}
                }
                return best;
            }

            CactusSpikeBehavior Plant(Vector3 spot)
            {
                var bud=Thorn(spot,.76f,24);
                budStart[bushes.Count]=Time.time+.78f;
                bushes.Add(bud);
                return bud;
            }

            IEnumerator Seeds()
            {
                Cast("GIEO NỤ","SOW BUDS");
                boss.LookAtPlayer=true;
                Pose("attack_2_charge");
                yield return Wait(.36f);
                if(!Alive)yield break;
                Pose("attack_2");
                for(int pair=0;pair<BudCount/2;pair++)
                {
                    var anchor=BoundsXZ(P);
                    var inward=Unit(B-anchor);
                    var spot=SeedSpot(anchor,inward,false);
                    var first=Plant(spot);
                    var flank=SeedSpot(anchor,Rotate(inward,pair==0 ? -90 : 90),true);
                    var second=Plant(flank);
                    Note($"Gieo nu {pair+1} / {spot:F1} + {flank:F1}");
                    yield return Wait(.20f);
                    if(!Alive)yield break;
                    Signal("bud",spot,pair);
                    float timeoutAt=Time.time+1.1f;
                    while(Alive && (!first.IsTriggerActive || !second.IsTriggerActive) && Time.time<timeoutAt)
                        yield return null;
                    if(!Alive)yield break;
                    if(pair==0)boss.OnLeftHandInsertedEventFired();else boss.OnRightHandInsertedEventFired();
                    yield return Wait(.14f);
                    if(!Alive)yield break;
                    first.DisableDamage();
                    second.DisableDamage();
                    yield return Wait(.12f);
                    if(!Alive)yield break;
                }
                Pose("idle"); yield return Wait(.36f);
            }
            // A bud cancels the pursuit. Dodging the first lane without a bud forces a second dodge.
            IEnumerator Hook()
            {
                strike.Consumed = false;
                int previousBlocks = blocked;
                float heavyDamage = hero.MaxHP * (Mathf.Clamp(boss.towerRootMaxHpPercent,1,100) / 100f);
                yield return RootLane(false, heavyDamage);
                if (Alive && blocked == previousBlocks && !strike.Consumed)
                    yield return RootLane(true, heavyDamage);
            }

            IEnumerator RootLane(bool pursuit, float heavyDamage)
            {
                boss.LookAtPlayer=false;
                var origin=B;
                var aim=Unit(P-B);
                int trap=-1;
                float range=(P-B).magnitude;
                float dist=Mathf.Min(17f,range+3.5f);
                for(int k=0;k<bushes.Count;k++)
                {
                    var d=Flat(bushes[k].transform.position)-origin;
                    float proj=Vector3.Dot(d,aim);
                    if(proj>1.1f && proj<range && proj<dist && (d-proj*aim).magnitude<.85f){dist=proj;trap=k;}
                }
                charged=trap;
                boss.transform.forward=aim;
                if (pursuit) Cast("RỄ TRUY KÍCH","CHASING ROOTS");
                else Cast("RỄ SĂN MỒI","HUNTING ROOTS");
                Note((pursuit ? "Re truy kich" : "Re san moi") + " / bud " + trap);
                Pose("attack_3_charge"); GameController.AudioManager.PlayAudio(boss.machineGunPreparationSound);
                // The warning sprite's local X scale is 0.5. Allow for the hero and spike radii.
                Mark(origin,aim,0,dist,4f,.065f);
                float warning = Mathf.Max(.35f,pursuit ? boss.towerPursuitWarning : boss.towerRootWarning);
                yield return Wait(.20f);
                if(!Alive)yield break;
                if(trap<0)
                {
                    Signal("sidestep",aim);
                }
                yield return Wait(warning-.20f);
                if(!Alive) yield break;
                Unmark();Pose("attack_3");
                // Stop the last hit volume before the bud, so standing directly behind it is safe.
                float end = dist - (trap >= 0 ? 1f : .28f);
                // Schedule from one origin so a slow frame does not delay every subsequent spike.
                float launch = Time.time;
                for(int i=0; Alive; i++)
                {
                    float d=1.05f+i*.98f;
                    if(d>=end)break;
                    var pt=origin+aim*d;
                    if(Mathf.Abs(pt.x)>5.98f || Mathf.Abs(pt.z)>11.7f) break;
                    while(Alive && Time.time < launch + i*.024f) yield return null;
                    if(!Alive)yield break;
                    roots.Add(trap < 0 ? Thorn(pt,.07f,heavyDamage,strike) : Thorn(pt,.07f,27));
                }
                yield return Wait(.16f);
                if(!Alive)yield break;
                if(trap>=0)
                {
                    var bud=Flat(bushes[trap].transform.position);
                    RemoveBud(trap);
                    Cast("PHẢN GAI","THORN REBOUND");
                    float begin=Time.time;
                    while(Alive)
                    {
                        var t=Mathf.Clamp01((Time.time-begin)/.54f);
                        var p=Vector3.Lerp(bud,origin,t)+Vector3.up*(1.38f+Mathf.Sin(t*Mathf.PI)*1.22f);
                        art.Bloom(trap,p,.91f,1,t*480,true);
                        int n=Mathf.RoundToInt((1-t)*roots.Count);
                        for(int i=n;i<roots.Count;i++)if(roots[i]&&roots[i].isActiveAndEnabled)roots[i].Clear();
                        if(t>=1)break;
                        yield return null;
                    }
                    if(!Alive)yield break;
                    art.Hide(trap); ClearRoots();
                    blocked++;
                    var prev=hp.HP;
                    boss.TakeReflectedDamage(hp.MaxHP*.055f);
                    if(!Alive) yield break;
                    Cast("CHOÁNG","STUNNED");
                    Note($"Phan gai: boss lost {prev-hp.HP:F0} / 1.65s");
                    Pose("hit");
                    yield return Wait(1.65f);
                }
                else
                {
                    yield return Wait(.16f);
                    if(!Alive)yield break;
                    Note($"Unblocked root / contact={strike.Consumed} / base={heavyDamage:F1}");
                    ClearRoots();
                }
                if(Alive) {Pose("idle");boss.LookAtPlayer=true;}
            }

            // Point every missing petal at a common opening, away from the live buds.
            Vector3 BloomOpening()
            {
                var start=P;
                var best=start;
                float bestClearance=-1f;
                for (int i=0;i<12;i++)
                {
                    var goal=BoundsXZ(start+Rotate(Vector3.right,i*30f)*2.6f);
                    if((goal-start).sqrMagnitude<4f)continue;
                    float clearance=(goal-B).sqrMagnitude;
                    foreach(var bud in bushes)
                        if(bud)clearance=Mathf.Min(clearance,(goal-Flat(bud.transform.position)).sqrMagnitude);
                    if(clearance>bestClearance){bestClearance=clearance;best=goal;}
                }
                return best;
            }

            IEnumerator BloomPods(bool harder)
            {
                Cast("HOA BẠO LIỆT","EXPLOSIVE BLOOM");
                var goal=BloomOpening();
                int petals=harder?10:8;
                float step=360f/petals;
                chargingPods=true;
                int active=0;
                for(int k=0;k<bushes.Count;k++)
                {
                    if(!bushes[k])continue;
                    var center=Flat(bushes[k].transform.position);
                    var gap=bloomGaps[k]=Unit(goal-center);
                    // Show just the edges of each opening. Reserve all twelve lines for the next volley.
                    Mark(center,Rotate(gap,-step),2*k,3.4f,.24f);
                    Mark(center,Rotate(gap, step),2*k+1,3.4f,.24f);
                    active++;
                }
                Note($"Bloom / {active} buds / {petals-1} spokes each");
                yield return Wait(.18f);
                if(!Alive)yield break;
                Signal("opening",goal);
                yield return Wait(.34f);
                if(!Alive)yield break;
                var sample=P;
                float sampledAt=Time.time;
                yield return Wait(.32f);
                if(!Alive)yield break;
                Unmark();
                GameController.AudioManager.PlayAudio(boss.flexAttackShootingSound);
                for(int k=0;k<bushes.Count;k++)
                {
                    if(!bushes[k])continue;
                    var center=Flat(bushes[k].transform.position);
                    for(int j=1;j<petals;j++)Fire(center,Rotate(bloomGaps[k],j*step),7.7f,0,21,Pink);
                }

                // All pods lock on the same frame, immediately after the burst. Cache the exact
                // warning directions so the volley never tracks the player during the dodge.
                Cast("GAI ĐÓN ĐẦU","THORN AMBUSH");
                var motion=(P-sample)/Mathf.Max(.01f,Time.time-sampledAt);
                var intercept=BoundsXZ(P+Vector3.ClampMagnitude(motion*.4f,1.65f));
                float nearest=float.PositiveInfinity;
                var closestAim=Vector3.zero;
                for(int k=0;k<bushes.Count;k++)
                {
                    if(!bushes[k])continue;
                    var center=Flat(bushes[k].transform.position);
                    var aim=Unit(intercept-center);
                    float distance=(P-center).magnitude;
                    if(distance<nearest){nearest=distance;closestAim=aim;}
                    float fan=Mathf.Atan2(1.12f,Mathf.Max(2f,distance))*Mathf.Rad2Deg;
                    int wing=distance<2.3f ? 0 : 1;
                    dartCounts[k]=2*wing+1;
                    for(int j=-wing;j<=wing;j++)
                    {
                        int index=3*k+j+wing;
                        dartDirections[index]=Rotate(aim,j*fan);
                        Mark(center,dartDirections[index],index,Mathf.Max(5f,distance+3f),.52f);
                    }
                }
                Note($"Ambush lock / {active} buds / lead {(intercept-P).magnitude:F1}");
                yield return Wait(.16f);
                if(!Alive)yield break;
                Signal("ambush",closestAim);
                yield return Wait(.42f);
                if(!Alive)yield break;
                Unmark();
                GameController.AudioManager.PlayAudio(boss.flexAttackShootingSound);
                int before=fired;
                for(int k=0;k<bushes.Count;k++)
                {
                    if(!bushes[k])continue;
                    var center=Flat(bushes[k].transform.position);
                    for(int j=0;j<dartCounts[k];j++)
                        Fire(center,dartDirections[3*k+j],11f,0,26,Amber);
                }
                Note($"Ambush fired / {active} buds / {fired-before} darts / frame {Time.frameCount}");
                chargingPods=false;
                ClearBushes();
                yield return Wait(.37f);
            }
            // Follow real NavMesh supports. The model submerges separately so the actor remains registered.
            IEnumerator Burrow(float sign)
            {
                var nav=boss.GetComponent<UnityEngine.AI.NavMeshAgent>();
                var destination=new Vector3(sign*3.82f,0,1.95f);
                if((destination-P).magnitude<3.4f)
                    destination.z=P.z>=1.95f ? -2.2f : 5.4f;
                if(!nav || !nav.isOnNavMesh ||
                    !UnityEngine.AI.NavMesh.SamplePosition(destination,out var hit,.86f,UnityEngine.AI.NavMesh.AllAreas)
                    || (hit.position-P).magnitude<2.6f) yield break;
                Vector3 from=B, to=Flat(hit.position);
                Cast("ĐỘN THỔ","BURROW");
                Note($"Burrow {from:F1} to {to:F1}");
                boss.LookAtPlayer=false;
                Pose("attack_2_charge");
                yield return Wait(.34f);
                if(!Alive) yield break;
                buried=true;
                wasActive=body.enabled;
                body.enabled=false;
                float begin=Time.time;
                while(Alive && Time.time-begin<.30f)
                {
                    model.localPosition=home+Vector3.down*4.75f*Mathf.SmoothStep(0,1,(Time.time-begin)/.30f);
                    yield return null;
                }
                if(!Alive)yield break;
                model.localPosition=home+Vector3.down*4.75f;
                int n=Mathf.Clamp(Mathf.CeilToInt((to-from).magnitude/1.12f),3,8);
                for(int i=0;i<n;i++)
                {
                    float t=(i+.5f)/n;
                    var point=Vector3.Lerp(from,to,t)+Vector3.back*(1.05f*Mathf.Sin(Mathf.PI*t));
                    roots.Add(Thorn(point,.46f,18));
                    yield return Wait(.075f);
                    if(!Alive)yield break;
                }
                Signal("burrow",to,sign);
                yield return Wait(.40f);
                if(!Alive)yield break;
                bool moved=nav.isOnNavMesh && nav.Warp(hit.position);
                if(moved) nav.isStopped=true;
                boss.transform.forward=Unit(P-B);
                Pose("attack_1_charge");
                GameController.AudioManager.PlayAudio(boss.handInsertedSound);
                begin=Time.time;
                while(Alive && Time.time-begin<.32f)
                {
                    model.localPosition=home+Vector3.down*4.75f*(1-Mathf.SmoothStep(0,1,(Time.time-begin)/.32f));
                    yield return null;
                }
                RestoreBody();
                if(!Alive)yield break;
                ClearRoots();boss.LookAtPlayer=true;
                Note($"Emergence {B:F1} moved={moved}");
                yield return Wait(.45f);
            }
            void RestoreBody()
            {
                if(!buried)return;
                if(model)model.localPosition=home;
                if(body && boss && boss.IsAlive)body.enabled=wasActive;
                buried=false;
            }
            // A floret's spokes curl together. Swap handedness after a visible pause and a new cast.
            IEnumerator Spiral(int sign,bool reverse)
            {
                var aim=Unit(P-B);
                var range=(P-B).magnitude;
                boss.LookAtPlayer=false;
                boss.transform.forward=aim;
                if(reverse) Cast("ĐẢO HOA","REVERSE BLOOM"); else Cast("VẠN HOA","SPIRAL BLOOM");
                Note($"Spiral {(reverse?"reverse":"out")} sign={sign}");
                Pose("attack_1_charge"); GameController.AudioManager.PlayAudio(boss.flexAttackChargingSound);
                float startTime=Time.time;
                float speed=reverse?9f:boss.towerSpiralSpeed;
                float curve=sign*40;
                float lead=curve*Mathf.Max(0,range-.48f)/speed;
                int arms=reverse ? 8 : 10;
                float spacing=360f/arms;
                for(int n=0;n<arms;n++)Mark(B,Rotate(aim,n*spacing-lead),n,2.4f,.23f);
                float windup=reverse?.67f:.84f;
                while(Alive && Time.time<startTime+windup)
                {
                    float t=(Time.time-startTime)/windup;
                    art.Bloom(2,B+Vector3.up*3.18f,1.50f+.32f*t,t,sign*t*135,reverse);
                    yield return null;
                }
                if(!Alive)yield break;
                Unmark();Pose("attack_1");
                // Step ahead of the first curling ray and track the moving opening.
                int pulses=reverse ? 5 : 8;
                Note($"Volley {pulses} x {arms}, speed {speed}, curl {curve}");
                Signal(reverse ? "reverse" : "spiral",aim,sign);
                for(int i=0;i<pulses;i++)
                {
                    if(!Alive)yield break;
                    if (!reverse && i == 4)
                    {
                        // The gold half curls back. Previously launched petals never snap direction.
                        sign = -sign;
                        curve = -curve;
                        aim = Unit(P-B);
                        lead = curve * Mathf.Max(0,(P-B).magnitude-.48f)/speed;
                        Cast("VẠN HOA ĐẢO CHIỀU","SPIRAL BLOOM • REVERSE");
                        Note($"Reversal / 4 x {arms} / curl {curve}");
                        for (int n=0;n<arms;n++) Mark(B,Rotate(aim,n*spacing-lead),n,3.2f,.32f);
                        GameController.AudioManager.PlayAudio(boss.flexAttackChargingSound);
                        float turnTime = Time.time;
                        while (Alive && Time.time-turnTime < .48f)
                        {
                            float t=(Time.time-turnTime)/.48f;
                            art.Bloom(2,B+Vector3.up*3.18f,1.46f+.34f*t,1,sign*t*150f,true);
                            yield return null;
                        }
                        if (!Alive) yield break;
                        Unmark();
                        Signal("spiral",aim,sign);
                    }
                    float angle=sign*(reverse ? i : i % 4)*6f;
                    art.Bloom(2,B+Vector3.up*3.18f,1.8f-.09f*i,1,angle+sign*135,reverse || i>=4);
                    if(i%2==0) GameController.AudioManager.PlayAudio(boss.flexAttackShootingSound);
                    for(int j=0;j<arms;j++)
                        Fire(B,Rotate(aim,j*spacing-lead+angle),speed,curve,18,(reverse || i>=4)?Amber:Pink);
                    yield return Wait(.178f);
                }
                if(!Alive)yield break;
                Pose("idle");
                yield return Wait(.36f);
                if(!Alive)yield break;
                art.Hide(2);
                if(Alive) { boss.LookAtPlayer=true;yield return Wait(.66f); }
            }
            // Each line becomes a curtain. The missing spikes also leave a gap in the moving darts.
            IEnumerator Hedge(float side)
            {
                Cast("VƯỜN GAI","THORN GARDEN");
                Pose("attack_2_charge");
                yield return Wait(.24f);
                if(!Alive) yield break;
                Pose("attack_2");
                for (int row=0; row<3; row++)
                {
                    var center = P;
                    var axis = row==0 ? Vector3.right :
                        row==1 ? Vector3.forward : Rotate(Vector3.right,side*45f);
                    // Choose a reachable opening even when the player hugs the edge of the arena.
                    if (Vector3.Dot(center,axis)>0f) axis=-axis;
                    var gap = center+axis*2.08f;
                    if ((BoundsXZ(gap)-gap).sqrMagnitude>.01f)
                    {
                        axis = Unit(-center);
                        gap = center+axis*2.08f;
                    }
                    var normal = Vector3.Cross(Vector3.up,axis);
                    if (row==1) Cast("GAI CẮT DỌC","VERTICAL THORNS");
                    if (row==2) Cast("GAI CẮT CHÉO","DIAGONAL THORNS");
                    float warning = row==0 ? .90f : .78f;
                    for (int j=-22; j<=22; j++)
                    {
                        if (j>=1 && j<=3) continue;
                        var point = center+axis*(j*1.04f);
                        if (Mathf.Abs(point.x)>5.86f || Mathf.Abs(point.z)>11.65f) continue;
                        roots.Add(Thorn(point,warning,23));
                    }
                    Note($"Hedge {row+1}/3 / {roots.Count} spikes / gap {gap:F1}");
                    yield return Wait(.15f);
                    if (!Alive) yield break;
                    Signal("opening",gap);
                    yield return Wait(warning-.05f);
                    if (!Alive) yield break;
                    GameController.AudioManager.PlayAudio(boss.flexAttackShootingSound);
                    foreach (var root in roots)
                    {
                        var point = Flat(root.transform.position);
                        Fire(point, normal, 7.5f, 0, 18, Amber, 9f);
                        Fire(point,-normal, 7.5f, 0, 18, Amber, 9f);
                    }
                    yield return Wait(.23f);
                    if (!Alive) yield break;
                    ClearRoots();
                }
                Pose("idle");
            }
            // The gap is determined by how the player handled the last root.
            IEnumerator NightBloom(int side, bool intercepted)
            {
                Cast("HOA KHÉP","CLOSING BLOOM");
                boss.LookAtPlayer=false;
                Pose("attack_1_charge"); GameController.AudioManager.PlayAudio(boss.flexAttackChargingSound);
                const float radius=5.52f;
                const int count=10;
                int first=intercepted?2:1;
                int last=intercepted?count-2:count-1;
                var center=B;
                var gap=Rotate(Unit(P-center),side*36f);
                Note($"Night bloom: {last-first+1} flowers / wide gap={intercepted}");
                float begin=Time.time;
                bool open=false;
                while(Alive && Time.time-begin<1.48f)
                {
                    float t=(Time.time-begin)/1.48f;
                    for(int i=first;i<=last;i++)
                    {
                        var ray=Rotate(gap,36*i);
                        var p=center+ray*radius;
                        art.Bloom(4+i,p+Vector3.up*.78f,Mathf.SmoothStep(.08f,1.19f,t*2),t*1.55f,side*t*85f,false);
                    }
                    if(t>.22f && !open)
                    {
                        open=true;
                        Signal("opening",center+gap*4.25f);
                    }
                    art.Bloom(2,center+Vector3.up*3.29f,1.47f,t,side*t*115f,true);
                    yield return null;
                }
                if(!Alive)yield break;
                Pose("attack_1");
                for(int pulse=0;pulse<3;pulse++)
                {
                    GameController.AudioManager.PlayAudio(boss.flexAttackShootingSound);
                    for(int i=first;i<=last;i++)
                    {
                        var ray=Rotate(gap,36*i);
                        var p=center+ray*radius;
                        Fire(p,-ray,5.7f,0,22,Pink,4.78f);
                        art.Bloom(4+i,p+Vector3.up*.78f,1.12f-pulse*.24f,1-.22f*pulse,side*pulse*30f,true);
                    }
                    yield return Wait(.222f);
                    if(!Alive)yield break;
                }
                for(int i=first;i<=last;i++)art.Hide(4+i);
                yield return Wait(.79f);
                if(!Alive)yield break;
                art.Hide(2);
                boss.LookAtPlayer=true;
            }
            void ClearShots()
            {
                for(int i=flights.Count-1;i>=0;--i)
                {
                    var s=flights[i].shot;
                    ForgetFlight(i);
                    if(s && s.isActiveAndEnabled)s.Clear();
                }
            }

            public IEnumerator Fight()
            {
                boss.StartCoroutine(Drive());
                yield return Wait(1.05f);
                while(Alive)
                {
                    ++turn;
                    if(round>0 || (turn>1 && hp.HP<=hp.MaxHP*.5f))round++;
                    int floor=round==0?1:2+(round-1)%2;
                    Signal("phase",B,floor);
                    float side=B.x>.5f ? -1 : 1;
                    Note($"Cycle {turn}, floor {floor}");
                    yield return Seeds();
                    if(!Alive)yield break;
                    int before=blocked;
                    yield return Hook();
                    if(!Alive)yield break;
                    yield return BloomPods(floor==3);
                    if(!Alive)yield break;
                    yield return Burrow(floor==3 ? 0 : side);
                    if(!Alive)yield break;
                    if(floor==3 && Mathf.Abs(B.x)<.7f)yield return NightBloom((int)side,blocked>before);
                    else yield return Spiral((int)side,false);
                    if(!Alive)yield break;
                    if(floor>=2)
                    {
                        yield return Hedge(side);
                        if(!Alive)yield break;
                    }
                    if(floor==3)
                    {
                        yield return Spiral(-(int)side,true);
                        if(!Alive)yield break;
                    }
                    yield return Wait(.47f);
                    if(!Alive)yield break;
                    ClearShots();
                    Cast("HỞ SƯỜN","EXPOSED"); Note("Counter window 1.2s");
                    yield return Wait(1.2f);
                    if(Alive)Note($"Round ended / {fired} shots / {flights.Count} remaining");
                }
            }
            public void Cleanup()
            {
                if(finished)return;
                finished=true;
                if(anim) anim.fireEvents=hadEvents;
                if(boss)Unmark();
                RestoreBody();
                ClearShots(); ClearRoots(); ClearBushes();
                foreach(var r in ribbons)if(r)Object.Destroy(r.gameObject);
                if(ribbonInk)Object.Destroy(ribbonInk);
                art.Dispose();
            }
        }
    }
}
