using System;
using MrX.Armory;
using MrX.Crafting;
using MrX.Localization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using static MrX.UI.MayaCaption;

namespace MrX.UI
{
    public sealed class MayaForgeView : MonoBehaviour
    {
        [Serializable] public class StatCell { public TMP_Text title, value; }
        [Serializable] public class Item
        {
            public TMP_Text name, rarity;
            public Image frame, icon;
            public StatCell[] stats;
        }
        [Serializable] public class MaterialCell
        {
            public TMP_Text count;
            public CraftingMaterial kind;
            public GameObject enough, missing;
        }
        public Item preview, result;
        public GameObject recipes, empty, modal, locked, hammer, enabledFace, disabledFace;
        public TMP_Text selection, status, warning, action, fragments;
        public Button ok, back, craft, next;
        public CanvasGroup controls;
        public Sprite[] frames;
        public MaterialCell[] costs;
        public bool Showing => modal && modal.activeSelf;

        void Awake(){ok.onClick.AddListener(Dismiss);}
        void OnDisable(){if(Showing) Dismiss();}
        public void Dismiss()
        {
            if(!Showing)return;
            modal.SetActive(false);
            controls.interactable=true;
            if(GameController.MainMenuScreenBehavior is { } screen && screen.CurrentPage==GetComponentInParent<ForgePageBehavior>())
            {
                screen.EnableDock();
                if(EventSystem.current)EventSystem.current.SetSelectedGameObject(next.gameObject);
            }
        }

        public void ShowResult(CraftQuote quote)
        {
            if(!quote.item || quote.output==null)return;
            Draw(result,quote,true);
            controls.interactable=false;
            GameController.MainMenuScreenBehavior.DisableDock();
            modal.SetActive(true);
            if(EventSystem.current)EventSystem.current.SetSelectedGameObject(ok.gameObject);
        }
        public void Bind(CraftQuote q, EquipmentCrafting service, int index,int total)
        {
            bool valid=q.item && q.output!=null;
            empty.SetActive(!valid);
            recipes.SetActive(valid);
            if(!valid)return;
            selection.text=L("Recipe  ","Công thức  ")+(index+1)+" / "+total;
            bool owned=q.result==CraftResult.AlreadyOwned;
            Draw(preview,q,owned);
            string missing="";
            foreach(var c in costs)
            {
                long need=q.item.Crafting.Cost(c.kind);
                long have=service.Inventory.Count(CraftingInventorySave.MaterialKey(c.kind));
                c.count.text=have+" / "+need;
                c.enough.SetActive(have>=need);
                c.missing.SetActive(have<need);
                if(have>=need)continue;
                string label=c.kind switch{CraftingMaterial.Iron=>L("iron","sắt"),CraftingMaterial.Wood=>L("wood","gỗ"),_=>L("leather","da")};
                missing+=(missing.Length>0?", ":"")+(need-have)+" "+label;
            }
            fragments.text=q.requiredFragments>0?L("Fragments ","Mảnh ")+q.fragments+" / "+q.requiredFragments:"";
            bool ready=q.result==CraftResult.Ready;
            status.text=ready?L("Enough materials","Đã đủ nguyên liệu"):owned?L("In your inventory","Đã có trong túi"):"";
            warning.text=q.result switch{
                CraftResult.MissingFragments=>q.requiredFragments-q.fragments==1
                    ? L("Missing 1 fragment","Còn thiếu 1 mảnh")
                    : L("Missing ","Còn thiếu ")+(q.requiredFragments-q.fragments)+L(" fragments"," mảnh"),
                CraftResult.MissingMaterials=>missing==""?L("Not enough materials","Chưa đủ nguyên liệu"):L("Missing ","Còn thiếu ")+missing,
                CraftResult.InventoryFull=>L("Equipment bag is full","Túi trang bị đã đầy"),
                _=>""
            };
            action.text=owned?L("OWNED","ĐÃ SỞ HỮU"):L("FORGE NOW","RÈN NGAY");
            enabledFace.SetActive(craft.interactable);
            disabledFace.SetActive(!craft.interactable);
            locked.SetActive(!craft.interactable);
            hammer.SetActive(craft.interactable);
        }
        void Draw(Item target,CraftQuote q,bool resolved)
        {
            target.name.text=MenuLanguage.Text(q.item.ItemName);
            int i=Mathf.Clamp((int)q.output.ItemRarity,0,frames.Length-1);
            target.frame.sprite=frames[i];
            target.icon.sprite=q.item.Icon;
            var grade=q.output.ItemRarity.ToString();
            target.rarity.text=L(grade,i switch{0=>"Thường",1=>"Tốt",2=>"Hiếm",3=>"Thần bí",4=>"Huyền thoại",_=>"Thần thoại"})+
                (target==preview && resolved?"":L("  ·  Lv. 1","  ·  Cấp 1"));
            int j=0;
            if(q.output.Stats!=null)foreach(var s in q.output.Stats)
            {
                if(s==null||!s.IsVisibleOnUI||j>=target.stats.Length)continue;
                var cell=target.stats[j++];
                var t=s.StatType;
                cell.title.text=t switch{StatType.HP=>L("Max HP","Sinh lực"),StatType.MaxMana=>L("Max Mana","Nội lực"),
                    StatType.MeleeReflectPercent=>L("Melee Reflection","Phản đòn cận chiến"),
                    _=>MenuLanguage.Text(EquipmentDetailBody.StatName(t,s.RecoveryIntervalSeconds))};
                cell.value.text=!resolved&&s.MinValue!=s.MaxValue?EquipmentDetailBody.FormatRange(t,s.MinValue,s.MaxValue):
                    EquipmentDetailBody.FormatEquipmentStat(t,resolved?q.output.GetStatValue(t):s.MinValue);
            }
            for(;j<target.stats.Length;j++)target.stats[j].title.text=target.stats[j].value.text="";
        }
    }
}