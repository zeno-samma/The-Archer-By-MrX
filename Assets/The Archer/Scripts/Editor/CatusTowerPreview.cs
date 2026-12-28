#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using MrX.Abilities.UI;
using MrX.Audio;
using MrX.Development;
using MrX.Enemy;
using MrX.Player;
using MrX.Projectile;
using MrX.Save;
using MrX.StageCreator;
using MrX.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MrX.EditorTools
{
    // Explicit entry only. No asset modifications, no permanent unlock, no live profile or daily entry.
    [InitializeOnLoad]
    public static class CatusTowerPreview
    {
        const string Key = "ArcBorn.CatusTowerPreview";
        const string TotemKey = "ArcBorn.TotemTowerTrial";
        const string GolemKey = "ArcBorn.AncientGolemTowerTrial";
        static bool TotemTrial => SessionState.GetBool(TotemKey,false);
        static bool GolemTrial => SessionState.GetBool(GolemKey,false);
        const string GolemMenu = "Tools/MrX Studio/Trial/Ancient Golem - Tower/";
        const string TotemMenu = "Tools/MrX Studio/Trial/Totem - Tower/";
        const string Menu = "Tools/MrX Studio/Trial/Catus - Tower/";
        const BindingFlags Fields = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
        static FieldInfo Field(object o, string name)
        {
            for (Type t = o.GetType(); t != null; t = t.BaseType)
            {
                var f = t.GetField(name, Fields | BindingFlags.DeclaredOnly);
                if (f != null) return f;
            }
            throw new MissingFieldException(o.GetType().Name, name);
        }
        static T Read<T>(object o, string name) => (T)Field(o, name).GetValue(o);
        static void Set(object o, string name, object value) => Field(o, name).SetValue(o, value);
        static bool entering, configured;
        static double timeout, settingsReadyAt;
        static Duel duel;
        public static string Status { get; private set; } = "Idle";
        static void Log(string note)
        {
            Status = note;
            Debug.Log((FixedFloors ? "[Fixed Tower] " : GolemTrial ? "[Golem Tower] " : TotemTrial ? "[Totem Tower] " : "[Catus Tower] ") + note);
        }

        static CatusTowerPreview() => EditorApplication.playModeStateChanged += PlayChanged;
        [MenuItem(GolemMenu+"Auto play")]
        private static void AutoGolemFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(AutoGolem);
        public static void AutoGolem() => Launch(true, "", golem:true);
        [MenuItem(GolemMenu+"Manual play")]
        private static void ManualGolemFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(ManualGolem);
        public static void ManualGolem() => Launch(false, "", golem:true);
        [MenuItem(GolemMenu+"Manual play - 3 fixed floors")]
        private static void FixedGolemTowerFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(FixedGolemTower);
        public static void FixedGolemTower() => FixedTower();
        [MenuItem(GolemMenu+"Auto play - 3 fixed floors")]
        private static void AutoFixedTowerFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(AutoFixedTower);
        public static void AutoFixedTower() => Launch(true,"",allFloors:true,golem:true);
        [MenuItem(GolemMenu+"Smoke test - heal between floors")]
        private static void SmokeFixedTowerFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(SmokeFixedTower);
        public static void SmokeFixedTower() => Launch(true,"",allFloors:true,golem:true,healFloors:true);
        [MenuItem(TotemMenu+"Auto play")]
        private static void AutoTotemFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(AutoTotem);
        public static void AutoTotem() => Launch(true, "", totem:true);
        [MenuItem(TotemMenu+"Manual play - 3 fixed floors")]
        private static void FixedTowerFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(FixedTower);
        public static void FixedTower() => Launch(false,"",allFloors:true,totem:true);
        static bool FixedFloors => SessionState.GetBool(Key+".fixed",false);
        [MenuItem(TotemMenu+"Manual play")]
        private static void ManualTotemFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(ManualTotem);
        public static void ManualTotem() => Launch(false, "", totem:true);
        [MenuItem(Menu+"Auto play")]
        private static void AutoFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(Auto);
        public static void Auto() => Launch(true, "");
        [MenuItem(Menu+"Auto play Catus in full tower")]
        private static void FullTowerFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(FullTower);
        public static void FullTower() => Launch(true, "", true);
        [MenuItem(Menu+"Record bloom trial %#F9")]
        private static void RecordPreviewFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(RecordPreview);
        public static void RecordPreview() => Launch(true, Path.GetFullPath("Temp/Verification/CatusMain-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")));
        [MenuItem(Menu+"Manual play")]
        private static void ManualFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(Manual);
        public static void Manual() => Launch(false, "");
        public static void Launch(bool autoplay, string recordingFolder, bool allFloors=false, bool totem=false, bool golem=false, bool healFloors=false)
        {
            if (!StageDifficultyPlaytest.CanStart || StageDifficultyTrial.IsActive ||
                !string.IsNullOrEmpty(SessionState.GetString(SerializationHelper.VerificationDirectoryKey, "")))
                throw new InvalidOperationException("Open Main Menu in Edit Mode and finish any other test session.");
            bool fixedTower=allFloors && (totem || golem);
            SessionState.SetBool(TotemKey,totem && !fixedTower);
            SessionState.SetBool(GolemKey,golem && !fixedTower);
            SessionState.SetBool(Key+".fixed",fixedTower);
            SessionState.SetBool(Key+".heal",fixedTower && healFloors);
            SessionState.SetBool(Key,true);
            SessionState.SetBool(Key+".auto",autoplay);
            SessionState.SetBool(Key+".full",allFloors);
            SessionState.SetString(Key+".record",recordingFolder ?? "");
            try { StageDifficultyPlaytest.StartTower(); }
            catch { Forget(); throw; }
        }
        static string Geometry(params GameObject[] prefabs)
        {
            int objects=0,renderers=0,particles=0,colliders=0;
            long tris=0;
            foreach(var p in prefabs)
            {
                objects+=p.GetComponentsInChildren<Transform>(true).Length;
                renderers+=p.GetComponentsInChildren<MeshRenderer>(true).Length;
                particles+=p.GetComponentsInChildren<ParticleSystem>(true).Length;
                colliders+=p.GetComponentsInChildren<Collider>(true).Length;
                foreach(var r in p.GetComponentsInChildren<MeshFilter>(true))
                {
                    var m=r.sharedMesh;
                    if(!m)continue;
                    for(int j=0;j<m.subMeshCount;j++)
                        if(m.GetTopology(j)==MeshTopology.Triangles)tris+=m.GetIndexCount(j)/3;
                }
            }
            return $"objects={objects} meshRenderers={renderers} meshTriangles={tris} particles={particles} colliders={colliders}";
        }
        static void Forget()
        {
            SessionState.EraseBool(GolemKey);
            SessionState.EraseBool(TotemKey);
            SessionState.EraseBool(Key);
            SessionState.EraseBool(Key+".auto");
            SessionState.EraseBool(Key+".full");
            SessionState.EraseBool(Key+".fixed");
            SessionState.EraseBool(Key+".heal");
            SessionState.EraseString(Key+".record");
        }

        static void PlayChanged(PlayModeStateChange s)
        {
            if (!SessionState.GetBool(Key,false)) return;
            if (s == PlayModeStateChange.EnteredPlayMode)
            {
                if (string.IsNullOrEmpty(SessionState.GetString(SerializationHelper.VerificationDirectoryKey,"")))
                {
                    Debug.LogError("[Catus Tower] Missing trial save. Aborting.");
                    EditorApplication.ExitPlaymode();
                    return;
                }
                duel = null;
                entering = configured = false;
                settingsReadyAt = 0;
                timeout = EditorApplication.timeSinceStartup + 85;
                SceneManager.sceneLoaded += SceneReady;
                EditorApplication.update += Bootstrap;
                var view = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
                if (view != null) EditorWindow.GetWindow(view).Focus();
            }
            else if (s == PlayModeStateChange.ExitingPlayMode || s == PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.update -= Bootstrap;
                SceneManager.sceneLoaded -= SceneReady;
                if (s == PlayModeStateChange.ExitingPlayMode) duel?.Cleanup();
                duel = null;
                Forget();
            }
        }
        static void Abort(Exception error)
        {
            EditorApplication.update -= Bootstrap;
            SceneManager.sceneLoaded -= SceneReady;
            Debug.LogException(error);
            EditorApplication.ExitPlaymode();
        }
        [Serializable]
        sealed class GraphicsPreference : ISave
        {
            public bool useLowEffects=true;
            public void Flush() { }
        }

        // The fresh test profile should inherit just the presentation choice, never progress.
        static void UsePlayerEffects()
        {
            string folder=SessionState.GetString(SerializationHelper.VerificationDirectoryKey,"");
            if(string.IsNullOrEmpty(folder)) return;
            string snapshot=Path.Combine(folder,"original-editor-save.bak");
            var original=SerializationHelper.JsonDeserializeFromPath<SaveDatabase>(snapshot,useLogs:false);
            if(original!=null)
            {
                original.Init();
                var settings=original.GetSave<GraphicsPreference>("Graphics Effects");
                GraphicsEffectsSettings.SetReduceEffects(settings.useLowEffects);
            }
            Log($"Effects {(GraphicsEffectsSettings.IsHigh?"high":"reduced")} / {(original==null?"fresh profile":"player preference")}");
        }

        static void Bootstrap()
        {
            try
            {
                if (EditorApplication.isPaused) { timeout = EditorApplication.timeSinceStartup+85; return; }
                if (EditorApplication.timeSinceStartup > timeout) throw new TimeoutException("Tower trial did not start.");
                if (!entering)
                {
                    if (!GameController.MainMenuScreenBehavior || GameController.ArmoryManager?.Bag == null ||
                        GameController.MenuEconomy == null) return;
                    // On a fresh preview allow the loadout and initial save to settle before selecting preferences.
                    if(TotemTrial || GolemTrial || FixedFloors)
                    {
                        if(settingsReadyAt==0) settingsReadyAt=EditorApplication.timeSinceStartup+.25;
                        if(EditorApplication.timeSinceStartup<settingsReadyAt) return;
                    }
                    if(!FixedFloors)
                    {
                        var controller = Object.FindAnyObjectByType<GameController>();
                        var dev = Object.Instantiate(Read<DeveloperToolsSettings>(controller,"developerTools"));
                        dev.hideFlags = HideFlags.DontSave;
                        dev.showHeavenlyTower = dev.openShowHeavenlyTower = true;
                        Set(controller,"developerTools",dev);
                    }
                    if(TotemTrial || GolemTrial || FixedFloors)
                    {
                        var saves=GameController.SaveManager as SaveManager;
                        bool batch=saves && !saves.IsGameplayWriteDeferred;
                        if(batch) saves.BeginGameplayBatch();
                        try
                        {
                            MrX.Localization.MenuLanguage.Select("vi");
                            UsePlayerEffects();
                        }
                        finally { if(batch) saves.CommitGameplayBatch(); }
                    }
                    else MrX.Localization.MenuLanguage.Select("vi");
                    var tower = AssetDatabase.LoadAssetAtPath<StageDatabase>(StageDifficultyTrial.SourceDatabasePath).TowerStage;
                    if (!StageDifficultyPlaytest.TryEquipTrialWeapon() || !GameController.TryStartTower(tower))
                        throw new InvalidOperationException("Tower preview entry failed: "+GameController.GetTowerEntryStatus(tower));
                    entering = true;
                    Log("Entering Tower on isolated save.");
                    return;
                }
                if (!configured || !StageController.Room || !StageController.Room.IsLoaded || !StageController.Player) return;
                if (FixedFloors)
                {
                    EditorApplication.update -= Bootstrap;
                    StageController.Room.StartCoroutine(DriveFixedTower());
                    return;
                }
                if(!StageController.Player.IsMovingAlowed || Time.timeScale <= 0) return;
                EnemyBehavior boss = GolemTrial ? (EnemyBehavior)Object.FindAnyObjectByType<GolemBossBehavior>()
                    : TotemTrial ? (EnemyBehavior)Object.FindAnyObjectByType<TotemBossBehavior>()
                    : Object.FindAnyObjectByType<CactusBossBehavior>();
                if (!boss || !boss.IsAlive || !Read<Collider>(boss,"enemyCollider").enabled) return;
                EditorApplication.update -= Bootstrap;
                duel = new Duel(boss,StageController.Player,SessionState.GetBool(Key+".auto",true),
                    SessionState.GetString(Key+".record",""));
                duel.Start();
            }
            catch(Exception e) { Abort(e); }
        }
        static bool PickOfferedCard(AbilitySelectorBehavior selector)
        {
            foreach(var slot in Read<List<AbilitySelectorSlotBehavior>>(selector,"slots"))
            {
                var card=slot?.MainCard;
                if(!card || card.AbilityData==null || card.IsAnimationActive ||
                   card.Selectable is not UnityEngine.UI.Button button || !button.isActiveAndEnabled || !button.IsInteractable()) continue;
                Log("Selected "+card.AbilityData.AbilityType);
                button.onClick.Invoke();
                return true;
            }
            return false;
        }
        static IEnumerator DriveFixedTower()
        {
            int previous=-1;
            bool picked=false;
            bool heal=SessionState.GetBool(Key+".heal",false);
            if(heal) Log("Smoke test only: Ranger heals between floors.");
            while (StageController.IsTowerRun && !StageController.IsResultFinalized && StageController.Room)
            {
                var selector=StageController.GameScreen.AbiltiesSelector;
                bool automatic=SessionState.GetBool(Key+".auto",false);
                if(!selector || !selector.IsOpen) picked=false;
                else if(automatic && !picked) picked=PickOfferedCard(selector);
                int index=StageController.Room.CurrentWaveIndex;
                if(index!=previous && StageController.Player && StageController.Player.IsMovingAlowed && Time.timeScale>0)
                {
                    EnemyBehavior next=index switch
                    {
                        0=>Object.FindAnyObjectByType<CactusBossBehavior>(),
                        1=>Object.FindAnyObjectByType<TotemBossBehavior>(),
                        2=>Object.FindAnyObjectByType<GolemBossBehavior>(),
                        _=>null
                    };
                    if(next && next.IsAlive && next.IsColliderEnabled)
                    {
                        duel?.Cleanup();
                        if(heal && index>0) StageController.Player.HealProportion(1f,false);
                        previous=index;
                        Log($"Floor {index+1}/3 / {next.name}");
                        duel = new Duel(next, StageController.Player, automatic, "");
                        duel.Start();
                    }
                }
                yield return null;
            }
        }
        static WaveData TrialWave(RoomData room, EnemyType type)
        {
            var wave=Array.Find(room.Waves,w=>w.EnemySpawns.Count==1 && w.EnemySpawns[0].EnemyType==type);
            if(wave==null) throw new InvalidOperationException(type+" missing from the tower.");
            return wave;
        }

        static void SceneReady(Scene scene, LoadSceneMode mode)
        {
            if (!entering || !StageController.IsTowerRun || configured) return;
            try
            {
                SceneManager.sceneLoaded -= SceneReady;
                if(FixedFloors)
                {
                    var tower=StageController.StageData;
                    if(!StageDatabase.IsValidTowerLayout(tower) || tower.RoomsCount!=1)
                        throw new InvalidOperationException("Invalid live tower.");
                    var waves=tower.GetRoom(0).Waves;
                    var expected=new[]{EnemyType.Cactus,EnemyType.Totem,EnemyType.Golem};
                    if(waves.Length!=expected.Length) throw new InvalidOperationException("Expected three tower floors.");
                    for(int i=0;i<expected.Length;i++)
                        if(waves[i].EnemySpawns.Count!=1 || waves[i].EnemySpawns[0].EnemyType!=expected[i])
                            throw new InvalidOperationException($"Wrong boss on floor {i+1}.");
                    configured=true;
                    Log("Live tower selected, no stage overrides.");
                    return;
                }
                // Awake has selected Tower. Only change the local copy. Keep the live spawn and both shuffle indices in sync.
                var stage = Object.Instantiate(StageController.StageData);
                stage.hideFlags = HideFlags.DontSave;
                Set(stage,"showAbilitySelector",false);
                Set(stage,"showStageObjective",false);
                var room = stage.GetRoom(0);
                if (TotemTrial || GolemTrial)
                {
                    Set(room,"waves",new[]{TrialWave(room,GolemTrial ? EnemyType.Golem : EnemyType.Totem)});
                }
                else if (room.Waves[0].EnemySpawns[0].EnemyType != EnemyType.Cactus)
                    throw new InvalidOperationException("First Tower floor is not Catus.");
                var prefabs=Array.ConvertAll(room.Prefabs,p=>p.Prefab);
                foreach(var p in prefabs) if(!p)throw new Exception("Missing arena asset");
                Log("Moon Jaguar: "+Geometry(prefabs));
                var oldTemple=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/The Archer/Prefabs/Prop/Temple/Temple Env Clone 1.prefab");
                if(oldTemple)Log("Temple baseline: "+Geometry(oldTemple));
                if (!TotemTrial && !GolemTrial && !SessionState.GetBool(Key+".full",false)) Set(room,"waves",new[]{room.Waves[0]});
                if (!StageDatabase.IsValidTowerLayout(stage)) throw new Exception("Invalid Tower trial layout.");
                typeof(StageController).GetProperty("StageData").SetValue(null,stage);
                StageController.RoomsShuffler.Shuffle(stage);
                StageController.RoomsShuffler.Save(stage);
                configured = true;
                Log($"Tower configured in memory with {room.Waves.Length} floor(s), spawn {room.PlayerSpawnPoint:F1}.");
            }
            catch(Exception e) { Abort(e); }
        }


        sealed class Duel
        {
            readonly EnemyBehavior boss;
            readonly CactusBossBehavior cactus;
            readonly TotemBossBehavior totem;
            readonly GolemBossBehavior golem;
            readonly PlayerBehavior hero;
            readonly HealthbarBehavior hp;
            readonly string record;
            readonly PointerEventData drag;
            bool auto,holding,finished,recordingDone,seenFinal,reverse;
            float start,shift,range,curveStart=-10f,spinSign;
            Vector3 firstRay;
            int phase, cycle;
            Vector3 target;
            Vector3 P => Flat(hero.transform.position);
            Vector3 B => Flat(boss.transform.position);
            static Vector3 Flat(Vector3 v) => new Vector3(v.x,0,v.z);
            static Vector3 Rotate(Vector3 d,float angle) => Quaternion.AngleAxis(angle,Vector3.up)*d;
            bool Alive => !finished && boss && hero && boss.isActiveAndEnabled && boss.IsAlive && hero.IsAlive &&
                StageController.IsTowerRun && !StageController.IsResultFinalized;
            public Duel(EnemyBehavior b, PlayerBehavior p, bool demo, string output)
            {
                boss=b; hero=p; auto=demo; record=output;
                cactus=b as CactusBossBehavior;
                totem=b as TotemBossBehavior;
                golem=b as GolemBossBehavior;
                hp=Read<HealthbarBehavior>(b,"healthbar");
                drag=new PointerEventData(EventSystem.current);
            }
            public void Start()
            {
                start=Time.time;
                target=P;
                if (!string.IsNullOrEmpty(record)) Directory.CreateDirectory(record);
                if(golem)
                {
                    golem.TrialAction+=Note;
                    golem.TrialCue+=ReactGolem;
                }
                else if(totem)
                {
                    totem.TrialAction+=Note;
                    totem.TrialCue+=ReactTotem;
                }
                else
                {
                    cactus.TowerAction+=Note;
                    cactus.TowerCue+=React;
                }
                Note($"Ready: Ranger {hero.HP} ATK {hero.Damage:F1}, {(golem ? "Ancient Golem" : totem ? "Totem" : "Catus")} {hp.HP} ATK {(float)boss.Damage}. F6 toggles bot.");
                StageController.Room.StartCoroutine(Drive());
                if (!string.IsNullOrEmpty(record)) StageController.Room.StartCoroutine(Film());
            }
            void Note(string action)
            {
                if(!hero || !hp)return;
                var line=$"{Time.time-start:F2}s | {action} | Boss {hp.HP:F0}/{hp.MaxHP:F0} Ranger {hero.HP:F0} {P:F1}";
                Log(line);
                if (!recordingDone && !string.IsNullOrEmpty(record)) File.AppendAllText(Path.Combine(record,"events.txt"),line+Environment.NewLine);
            }
            void ReactGolem(string cue, Vector3 spot, float value)
            {
                if(auto && Alive) target=spot;
            }
            void ReactTotem(string cue, Vector3 spot, float side)
            {
                if(!auto || !Alive) return;
                if(cue=="slam" || cue=="sweep" || cue=="seal" || cue=="rest")
                    target=spot;
            }
            void React(string cue, Vector3 spot, float v)
            {
                if(!auto || !Alive)return;
                switch(cue)
                {
                    case "phase":
                        phase=(int)v;
                        ++cycle;
                        break;
                    case "bud":
                        if(v==0)
                            target=new Vector3(Mathf.Clamp(P.x+(P.x>=.1f?-1:1)*2.55f,-2.2f,2.2f),0f,-1.95f);
                        // Sidestep in front of the buds for the first solo volley, then try to reflect a root.
                        else if (cycle == 1 && !SessionState.GetBool(Key+".full", false))
                            target=new Vector3(-1.85f,0,-2.35f);
                        else if(phase!=2)
                            target=spot+Unit(spot-B)*2.7f;
                        else
                            target=new Vector3(P.x+(P.x>0?-1:1)*3.15f,0,-3.8f);
                        break;
                    case "ambush":
                        var flank=Rotate(spot,90)*2.85f;
                        target=(P+flank).sqrMagnitude<(P-flank).sqrMagnitude ? P+flank : P-flank;
                        break;
                    case "sidestep":
                        var cross=Rotate(spot,90)*2.5f;
                        target=(P+cross).sqrMagnitude<(P-cross).sqrMagnitude ? P+cross : P-cross;
                        break;
                    case "opening":
                        curveStart=-10f;
                        target=spot;
                        break;
                    case "burrow":
                        target=new Vector3(v*1.45f,0,v==0?-1.65f:-4.25f);
                        break;
                    case "reverse":
                    case "spiral":
                        reverse=cue=="reverse";
                        seenFinal |= reverse;
                        range=(P-B).magnitude;
                        float halfGap=reverse ? 22.5f : 18f;
                        var a=B+Rotate(spot,v*halfGap)*range;
                        var b=B+Rotate(spot,-v*halfGap)*range;
                        shift=v*((BoundsXZ(a)-a).sqrMagnitude <= (BoundsXZ(b)-b).sqrMagnitude ? 1 : -1);
                        curveStart=Time.time;
                        spinSign=v;
                        firstRay=spot;
                        break;
                }
            }
            void Release()
            {
                if (holding && JoystickBehavior.Instance) JoystickBehavior.Instance.OnPointerUp(drag);
                holding=false;
            }
            void Joystick()
            {
                if (!auto || !hero.IsMovingAlowed || !JoystickBehavior.Instance || Time.timeScale<=0) { Release(); return; }
                target=BoundsXZ(target);
                var delta = target-P;
                if(delta.sqrMagnitude < Mathf.Max(.012f,Time.deltaTime*Time.deltaTime*16f)) {Release();return;}
                var stick=JoystickBehavior.Instance;
                var center=new Vector2(Screen.width*.21f,Screen.height*.16f);
                if (!holding)
                {
                    if(GameController.InputManager.ActiveInput!=MrX.Input.InputType.UIJoystick)
                        typeof(MrX.Input.InputManager).GetProperty("ActiveInput").SetValue(GameController.InputManager,MrX.Input.InputType.UIJoystick);
                    drag.position=center;
                    stick.OnPointerDown(drag);
                    holding=true;
                }
                drag.position=center+new Vector2(delta.x,delta.z).normalized*(Screen.width*.18f);
                stick.OnDrag(drag);
            }
            static Vector3 BoundsXZ(Vector3 v) => new Vector3(Mathf.Clamp(v.x,-4.95f,4.95f),0,Mathf.Clamp(v.z,-8,8));
            static Vector3 Unit(Vector3 d) => d.sqrMagnitude>.001f ? d.normalized : Vector3.back;
            IEnumerator Drive()
            {
                while(Alive)
                {
                    if(Keyboard.current!=null && Keyboard.current.f6Key.wasPressedThisFrame)
                    {auto=!auto;SessionState.SetBool(Key+".auto",auto);Release(); Note(auto?"Auto":"Manual");}
                    // Follow the gap as each rotating line reaches the Ranger, not at launch.
                    float age=Time.time-curveStart;
                    if(cactus && auto && age<(reverse?2.1f:1.6f))
                    {
                        float reach=Mathf.Max(0,(range-.48f)/(reverse?9f:cactus.TowerSpiralSpeed));
                        float theta=shift*(reverse?22.5f:18f)+spinSign*Mathf.Clamp((age-reach+.10f)*33f,0,reverse?24f:18f);
                        target=B+Rotate(firstRay,theta)*range;
                    }
                    // Stay mobile inside the safe lane so there is time to demonstrate the final cast.
                    var intended=target;
                    if(cactus && auto && !seenFinal && hp.HP<hp.MaxHP*.465f && age>=(reverse?2.1f:1.6f))
                        target+=new Vector3(.38f*Mathf.Cos(Time.time*7f),0,.38f*Mathf.Sin(Time.time*7f));
                    Joystick();
                    target=intended;
                    yield return null;
                }
                Note("End");
                Cleanup();
            }
            public void Cleanup()
            {
                if(finished)return;
                finished=true;
                Release();
                if(cactus)
                {
                    cactus.TowerAction-=Note;
                    cactus.TowerCue-=React;
                }
                if(golem)
                {
                    golem.TrialAction-=Note;
                    golem.TrialCue-=ReactGolem;
                }
                if(totem)
                {
                    totem.TrialAction-=Note;
                    totem.TrialCue-=ReactTotem;
                }
            }
            IEnumerator Film()
            {
                // Local opt-in capture only. Never record desktop windows or other scenes.
                var eof=new WaitForEndOfFrame();
                float next=0;
                while(Alive && Time.time-start<126f)
                {
                    yield return eof;
                    if(!Alive)yield break;
                    if (!Alive || Time.timeScale<=0 || Time.time-start<next) continue;
                    float t=Time.time-start;
                    next=Mathf.Max(next+1f/24f,t+.008f);
                    Texture2D raw=ScreenCapture.CaptureScreenshotAsTexture();
                    if (!raw)continue;
                    var old=RenderTexture.active;
                    var rt=RenderTexture.GetTemporary(720,1440,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
                    var small=new Texture2D(720,1440,TextureFormat.RGB24,false,true);
                    try
                    {
                        Graphics.Blit(raw,rt);
                        RenderTexture.active=rt;
                        small.ReadPixels(new Rect(0,0,720,1440),0,0);
                        File.WriteAllBytes(Path.Combine(record,Mathf.RoundToInt(t*1000).ToString("D6")+".jpg"),small.EncodeToJPG(92));
                    }
                    finally
                    {
                        RenderTexture.active=old; RenderTexture.ReleaseTemporary(rt);
                        Object.Destroy(raw); Object.Destroy(small);
                    }
                }
                recordingDone=true;
            }
        }
    }
}
#endif

