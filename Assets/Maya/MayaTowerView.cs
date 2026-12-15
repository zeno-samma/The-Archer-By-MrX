using System;
using System.Collections;
using MrX.Enemy;
using MrX.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using static MrX.UI.MayaCaption;

namespace MrX.UI
{
    public sealed class MayaTowerView : MonoBehaviour
    {
        [Serializable] public class Node
        {
            public Button button;
            public GameObject lit,normal,tick;
            public TMP_Text activePrice,inactivePrice;
            public Image activeBoss,inactiveBoss;
        }
        public Node[] nodes;
        public Sprite wasp,totem,golem,unknown;
        public Button close, start;
        public GameObject normal,disabled,tip,summary,stats,remaining,progress,journey,enter,done;
        public TMP_Text turns,timer,heading,hp,damage,gold,why,count,next,progressText,total;
        public GameObject[] segments;
        public float transitionSeconds=1.5f,summarySeconds=2.65f;
        StageData stage;
        Button source;
        InputAction cancel;
        bool browsing;
        int current,firstVisible;
        float refresh;
        // StageDatabase validates a tower as one room with one boss per unshuffled wave.
        internal static (EnemyType Boss, string Label, float Progress) ActiveFloor
        {
            get
            {
                var floors = StageController.StageData.GetRoom(0).Waves;
                int index = Mathf.Clamp(StageController.Room?.CurrentWaveIndex ?? 0, 0, floors.Length - 1);
                string label = L("Floor", "Tầng") + $" {index + 1}/{floors.Length}";
                return (floors[index].EnemySpawns[0].EnemyType, label, (index + 1) / (float)floors.Length);
            }
        }

        internal Sprite BossPortrait(EnemyType type) => type switch
        {
            EnemyType.QueenWasp => wasp,
            EnemyType.Totem => totem,
            EnemyType.Golem => golem,
            _ => unknown
        };

        public static long Reward(WaveData wave)
        {
            long sum=0;
            if(wave?.Rewards!=null)foreach(var r in wave.Rewards)if(r!=null && r.CurrencyId=="gold")sum+=r.Amount;
            return sum;
        }
        void Awake()
        {
            close.onClick.AddListener(Close);
            start.onClick.AddListener(Enter);
            for(int i=0;i<nodes.Length;i++)
            {
                int id=i;
                nodes[i].button.onClick.AddListener(()=>{if(browsing)Select(id+firstVisible);});
            }
        }
        public void Open(StageData data,Button trigger)
        {
            if(!StageDatabase.IsValidTowerLayout(data) || !GameController.MainMenuScreenBehavior.IsDockEnabled)return;
            stage=data; source=trigger;browsing=true;
            GameController.MainMenuScreenBehavior.DisableDock();
            gameObject.SetActive(true);
            cancel=GameController.InputManager?.InputAsset.UI.Cancel;
            if(cancel!=null)cancel.performed+=OnCancel;
            Select(0);Refresh();
            if(EventSystem.current)EventSystem.current.SetSelectedGameObject(nodes[0].button.gameObject);
        }
        void OnCancel(InputAction.CallbackContext ctx)=>Close();
        void Close(){if(browsing&&!GameController.IsChangingScene)gameObject.SetActive(false);}
        void OnDisable()
        {
            if(cancel!=null)cancel.performed-=OnCancel;
            cancel=null;
            if(!browsing)return;
            browsing=false;
            if(GameController.IsChangingScene || !GameController.MainMenuScreenBehavior)return;
            GameController.MainMenuScreenBehavior.EnableDock();
            if(EventSystem.current && source)EventSystem.current.SetSelectedGameObject(source.gameObject);
        }
        void Enter()
        {
            if(!browsing ||GameController.IsChangingScene)return;
            if(GameController.TryStartTower(stage))
            {
                start.interactable=false;GameController.AudioManager?.PlayButtonClick();
            }
            else Refresh();
        }
        void Update(){if(browsing && Time.unscaledTime>=refresh)Refresh();}
        void Refresh()
        {
            refresh=Time.unscaledTime+1;
            var now=DateTime.UtcNow;
            var status=GameController.GetTowerEntryStatus(stage);
            bool available=status==TowerEntryStatus.Available;
            start.interactable=available&&!GameController.IsChangingScene;
            normal.SetActive(available);disabled.SetActive(!available);
            turns.text=L("Entries  ","Lượt hôm nay  ")+(GameController.SaveManager.GetSave<TowerEntrySave>(TowerEntrySave.SaveKey).CanEnter(now)?"1/1":"0/1");
            timer.text=L("Reset in  ","Làm mới sau  ")+TowerEntryButton.FormatResetCountdown(now);
            why.text=status switch{
                TowerEntryStatus.NoWeapon=>L("EQUIP A WEAPON","CẦN TRANG BỊ VŨ KHÍ"),
                TowerEntryStatus.UnfinishedRun=>L("FINISH CURRENT RUN","HOÀN TẤT LƯỢT ĐANG CHƠI"),
                TowerEntryStatus.DailyLimitReached=>L("NO ENTRIES LEFT","HẾT LƯỢT"),
                _=>L("UNAVAILABLE","CHƯA MỞ")};
        }
        static string ValueOf(Float n)=>n==null?"—":n.Min==n.Max?n.Min.ToString("0.#"):n.Min.ToString("0.#")+"–"+n.Max.ToString("0.#");
        void Select(int index,int cleared=0)
        {
            var waves=stage.GetRoom(0).Waves;
            if(index<0||index>=waves.Length)return;
            current=index;
            int first=firstVisible=Mathf.Clamp(current-1,0,Math.Max(0,waves.Length-nodes.Length));
            bool complete=cleared>=waves.Length;
            long sum=0;
            foreach(var wave in waves)sum+=Reward(wave);
            for(int i=0;i<nodes.Length;i++)
            {
                var row=nodes[i];int id=i+first;
                row.button.gameObject.SetActive(id<waves.Length);
                if(id>=waves.Length){row.normal.SetActive(false);row.lit.SetActive(false);row.tick.SetActive(false);segments[i].SetActive(false);continue;}
                bool selected=id==index&&!complete;
                row.normal.SetActive(!selected);row.lit.SetActive(selected);row.tick.SetActive(id<cleared);
                row.button.interactable=browsing;
                var wave=waves[id];
                row.activePrice.text=row.inactivePrice.text="+"+Reward(wave);
                row.activeBoss.sprite = row.inactiveBoss.sprite = BossPortrait(wave.EnemySpawns[0].EnemyType);
                segments[i].SetActive(id<cleared);
            }
            var selectedWave=waves[index];
            var spawn=selectedWave.EnemySpawns[0];
            var boss=spawn.EnemyType switch{
                EnemyType.QueenWasp=>L("Queen Wasp","Ong Chúa"),EnemyType.Totem=>L("Cursed Totem","Vật Tổ Nguyền Rủa"),
                EnemyType.Golem=>L("Ancient Golem","Golem Cổ Đại"),_=>MenuLanguage.Text(spawn.EnemyType.ToString())};
            var data=spawn.OverrideData;
            heading.text=complete?L("Tower cleared","Chinh phục tháp"):
                (browsing?L("Floor ","Tầng ")+(index+1):L("Next","Tiếp theo"))+"  ·  "+boss;
            hp.text=data?.OverrideHP==true?ValueOf(data.HP):"—";
            damage.text=data?.OverrideDamage==true?ValueOf(data.Damage):"—";
            gold.text="+"+Reward(selectedWave);
            remaining.SetActive(browsing);tip.SetActive(browsing);close.gameObject.SetActive(browsing);
            enter.SetActive(browsing);progress.SetActive(!browsing);stats.SetActive(!complete);
            journey.SetActive(!browsing&&!complete);done.SetActive(!browsing&&!complete);
            summary.SetActive(complete);
            count.text=L("Cleared  ","Đã vượt  ")+cleared+" / "+waves.Length+L(" floors"," tầng");
            next.text=L("Ascending to floor ","Đang lên tầng ")+(index+1)+"  •••";
            progressText.text=L("Cleared floor ","Đã vượt tầng ")+cleared;
            total.text=sum.ToString("N0");
        }
        public IEnumerator ShowProgress(StageData data,int cleared)
        {
            if(data==null||data.RoomsCount==0)yield break;
            stage=data; browsing=false;
            int n=data.GetRoom(0).Waves.Length;
            gameObject.SetActive(true);
            try
            {
                Select(Mathf.Min(cleared,n-1),cleared);
                // A live floor transition pauses with combat. The final summary runs after combat stops.
                if (cleared >= n) yield return new WaitForSecondsRealtime(summarySeconds);
                else yield return new WaitForSeconds(transitionSeconds);
            }
            finally{if(this)gameObject.SetActive(false);}
        }
        public IEnumerator Victory(StageData data)
        {
            yield return ShowProgress(data,data.GetRoom(0).Waves.Length);
            // Hand off to the normal claim screen, including the optional rewarded button.
            if (StageController.IsTowerRun && StageController.IsResultFinalized && !GameController.IsChangingScene)
                StageController.GameScreen.StageCompleteScreen.Show();
        }
    }
}
