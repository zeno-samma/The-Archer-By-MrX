using System;
using System.Collections;
using MrX.Enemy;
using MrX.Localization;
using MrX.Rewards;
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
            public TMP_Text activeStones, inactiveStones;

            public void ShowStones(int amount)
            {
                SetAmount(activeStones, amount);
                SetAmount(inactiveStones, amount);
            }

            static void SetAmount(TMP_Text label, int amount)
            {
                if (!label) return;
                label.gameObject.SetActive(amount > 0);
                if (amount > 0) label.text = "+" + amount;
            }
        }
        public Node[] nodes;
        public Sprite cactus,wasp,totem,golem,unknown;
        public Button close, start;
        public GameObject normal,disabled,tip,summary,stats,remaining,progress,journey,enter,done;
        public TMP_Text turns,timer,heading,hp,damage,gold,why,count,next,progressText,total;
        public GameObject[] segments;
        public float transitionSeconds=1.5f,summarySeconds=2.65f;
        [Serializable]
        public class RewardSlot
        {
            public Image frame, icon;
        }

        [Header("Quà xem trước tại sảnh tháp (Lobby rewards)")]
        [SerializeField] TMP_Text equipmentHint, floorRules;
        [SerializeField] RewardSlot[] rewardSlots;

        StageData stage;
        TowerRunProfile preview;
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
            EnemyType.Cactus => cactus,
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
            preview=TowerRunProfile.Capture(data);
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
            var now=TrustedClock.UtcNow;
            var status=GameController.GetTowerEntryStatus(stage);
            if (status == TowerEntryStatus.Available && preview == null) status=TowerEntryStatus.Unavailable;
            bool available=status==TowerEntryStatus.Available;
            start.interactable=available&&!GameController.IsChangingScene;
            normal.SetActive(available);disabled.SetActive(!available);
            turns.text=L("Entries  ","Lượt hôm nay  ")+(!TrustedClock.IsConfirmed?"--":GameController.SaveManager.GetSave<TowerEntrySave>(TowerEntrySave.SaveKey).CanEnter(now)?"1/1":"0/1");
            timer.text=L("Reset in  ","Làm mới sau  ")+TowerEntryButton.FormatResetCountdown(now);
            why.text=status switch{
                TowerEntryStatus.NoWeapon=>L("EQUIP A WEAPON","CẦN TRANG BỊ VŨ KHÍ"),
                TowerEntryStatus.UnfinishedRun=>L("FINISH CURRENT RUN","HOÀN TẤT LƯỢT ĐANG CHƠI"),
                TowerEntryStatus.TimeUnconfirmed=>L("GO ONLINE TO ENTER","CẦN MẠNG ĐỂ VÀO THÁP"),
                TowerEntryStatus.DailyLimitReached=>L("NO ENTRIES LEFT","HẾT LƯỢT"),
                _=>L("UNAVAILABLE","CHƯA MỞ")};
        }
        static string ValueOf(Float n)=>n==null?"—":n.Min==n.Max?n.Min.ToString("0.#"):n.Min.ToString("0.#")+"–"+n.Max.ToString("0.#");
        void ShowEquipment(int floor)
        {
            int shown = 0;
            if (floor >= 0)
            {
                // Read the same weighted pool as GrantTowerFloor without rolling an item.
                foreach (var prize in preview.Equipment.GetPrizes((StageDifficulty)floor))
                {
                    if (prize == null || !prize.enabled || prize.weight <= 0 ||
                        prize.kind != LuckyRewardKind.Equipment || !prize.item) continue;
                    if (shown == rewardSlots.Length) break;
                    var slot = rewardSlots[shown++];
                    var rarity = prize.item.ItemLevels[0].ItemRarity;
                    slot.frame.sprite = GameController.ArmoryManager.GetItemRarityData(rarity).NarrowBorderBackground;
                    slot.icon.sprite = prize.item.Icon ? prize.item.Icon : unknown;
                    slot.frame.gameObject.SetActive(true);
                }
            }
            for (int i = shown; i < rewardSlots.Length; i++)
                rewardSlots[i].frame.gameObject.SetActive(false);

            if (shown == 0)
            {
                equipmentHint.text = L("Rewards unavailable", "Chưa có thông tin thưởng");
                floorRules.text = "";
                return;
            }
            string tier = floor == 0 ? L("Common","Thường") : floor == 1 ? L("Uncommon","Tốt") : L("Rare","Hiếm");
            equipmentHint.text = L($"1 random item out of {shown}  ·  Set {preview.SetLevel}  ·  {tier}",
                $"Ngẫu nhiên 1 trong {shown} món  ·  Bộ {preview.SetLevel}  ·  {tier}");
            int seconds = preview[floor].Seconds;
            floorRules.text = $"{seconds / 60:00}:{seconds % 60:00} " +
                L("per floor  ·  Start on floor 1  ·  No revives", "mỗi tầng  ·  Từ tầng 1  ·  Không hồi sinh");
        }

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
                if (browsing) row.ShowStones(preview?[id].EnhancementStones ?? 0);
                row.activeBoss.sprite = row.inactiveBoss.sprite = BossPortrait(wave.EnemySpawns[0].EnemyType);
                segments[i].SetActive(id<cleared);
            }
            var selectedWave=waves[index];
            var spawn=selectedWave.EnemySpawns[0];
            var boss=spawn.EnemyType switch{
                EnemyType.Cactus=>MenuLanguage.Text("Mighty Cactus"),
                EnemyType.QueenWasp=>L("Queen Wasp","Ong Chúa"),EnemyType.Totem=>L("Cursed Totem","Vật Tổ Nguyền Rủa"),
                EnemyType.Golem=>L("Ancient Golem","Golem Cổ Đại"),_=>MenuLanguage.Text(spawn.EnemyType.ToString())};
            heading.text=complete?L("Tower cleared","Chinh phục tháp"):
                (browsing?L("Floor ","Tầng ")+(index+1):L("Next","Tiếp theo"))+"  ·  "+boss;
            remaining.SetActive(browsing);tip.SetActive(browsing);close.gameObject.SetActive(browsing);
            enter.SetActive(browsing);progress.SetActive(!browsing);stats.SetActive(!browsing && !complete);
            if (browsing)
            {
                ShowEquipment(preview?.IndexOf(spawn.EnemyType) ?? -1);
            }
            else if (!complete)
            {
                var data = spawn.OverrideData;
                var profile = StageController.Tower;
                int floor = profile?.IndexOf(spawn.EnemyType) ?? -1;
                hp.text = floor >= 0 ? profile[floor].Hp.ToString() : data?.OverrideHP == true ? ValueOf(data.HP) : "—";
                damage.text = floor >= 0 ? profile[floor].Damage.ToString() : data?.OverrideDamage == true ? ValueOf(data.Damage) : "—";
                gold.text = "+" + Reward(selectedWave);
            }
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
