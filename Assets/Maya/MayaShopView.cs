using System;
using System.Globalization;
using MrX.Shop;
using MrX.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static MrX.UI.MayaCaption;

namespace MrX.UI
{
    public sealed class MayaShopView : MonoBehaviour
    {
        [Serializable] public class Card
        {
            public TMP_Text info, saving, costBefore, perPack, shortage, price, unavailablePrice;
            public GameObject pack, unique, sale, enabledFace, disabledFace;
            public Image originalToken, disabledToken, rarity;
        }
        public GameObject[] selection;
        public Card[] cards;
        public Sprite[] borders;
        public TMP_Text header;
        public GameObject clock;
        public void SetTabs(int tab,int category,DateTime? end,string message)
        {
            for(int i=0;i<selection.Length;i++)selection[i].SetActive(i==tab||i==category+2);
            bool timed=end.HasValue && string.IsNullOrEmpty(message);
            clock.SetActive(timed);
            if(timed)
            {
                var remain=end.Value-TrustedClock.UtcNow;
                header.text=L("Time left ","Còn ")+(remain.Days>0?remain.Days+L("d "," ngày "):"")+remain.ToString(@"hh\:mm\:ss");
            }
            else header.text=string.IsNullOrEmpty(message)?category switch{
                0=>L("New arrivals","Hàng mới về"),1=>L("Special offers","Ưu đãi đặc biệt"),
                2=>L("Limited time","Giới hạn thời gian"),_=>L("Regular offers","Hàng thường")}:MenuLanguage.Text(message);
        }
        internal void Bind(int index,ShopOffer offer, int packs,ShopPurchaseResult state,ShopPurchaseService service,
            TMP_Text title)
        {
            var c=cards[index];
            string id=offer.Id;
            bool equip=offer.IsEquipment;
            var coin=service.CurrencyIcon(offer.CurrencyId);
            c.originalToken.sprite=c.disabledToken.sprite=coin;
            bool can=state==ShopPurchaseResult.Ready;
            c.enabledFace.SetActive(can); c.disabledFace.SetActive(!can);
            c.unique.SetActive(equip);c.pack.SetActive(!equip);
            var total=(long)offer.PriceAmount*packs;
            string Format(long v)=>v.ToString("N0",MenuLanguage.Code=="vi"?CultureInfo.GetCultureInfo("vi-VN"):CultureInfo.CurrentCulture);
            c.price.text=c.unavailablePrice.text=Format(total);
            c.sale.SetActive(offer.ComparisonPrice>0);
            if(offer.ComparisonPrice>0)
            {
                c.saving.text="−"+Mathf.RoundToInt(100f*(1f-(float)offer.PriceAmount/offer.ComparisonPrice))+"%";
                c.costBefore.text=Format((long)offer.ComparisonPrice*packs);
            }
            var vi=offer.Title switch{
                "Enhancement Stone"=>"Đá cường hóa","Claycrest Helm"=>"Mũ Mào Đất","Sunwood Bow"=>"Cung Gỗ Mặt Trời",
                "Socket Hammer"=>"Búa đục lỗ","Vitality Rune"=>"Rune sinh lực","Iron"=>"Sắt","Leather"=>"Da","Wood"=>"Gỗ",
                "Silver Chest Key"=>"Chìa khóa bạc","Gold Chest Key"=>"Chìa khóa vàng","Attack Damage Rune"=>"Rune sát thương",
                "Amber Rune"=>"Rune hổ phách",_=>MenuLanguage.Text(offer.Title)};
            title.text=L(offer.Title,vi);
            bool stones=id.EndsWith("_stones"),tool=id.Contains("hammer"),silver=id.EndsWith("silver_keys"),rune=id.Contains("rune");
            int grade=equip?offer.Grade:stones||silver?2:tool?3:id.EndsWith("_iron")?1:0;
            c.rarity.enabled=!rune;c.rarity.sprite=borders[Mathf.Clamp(grade,0,borders.Length-1)];
            c.info.text=equip?L("Equipment","Trang bị")+ " · "+(id.EndsWith("helm")?L("Helmet","Mũ"):L("Bow","Cung")):
                stones?L("Enhance equipment","Cường hóa trang bị"):tool?L("Open rune sockets","Mở lỗ khảm rune"):
                silver?L("Open silver chests","Mở rương bạc"):id.EndsWith("gold_keys")?L("Open gold chests","Mở rương vàng"):
                rune?L("Socket in equipment","Khảm vào trang bị"):L("Forge material","Nguyên liệu rèn");
            c.perPack.text=can?(equip?L("Receive ×1","Nhận ×1"):offer.Quantity+L(" per pack",
                (stones?" viên":tool?" búa":rune?" rune":id.Contains("keys")?" chìa":" "+vi.ToLowerInvariant())+" / gói")):"";
            c.shortage.text=can?"":state==ShopPurchaseResult.InsufficientFunds?
                L("Missing ","Thiếu ")+Format(total-service.Balance(offer.CurrencyId))+
                (offer.CurrencyId=="gold"?L(" gold"," vàng"):L(" gems"," đá quý")):equip && offer.Equipment && GameController.ArmoryManager.IsItemUnlocked(offer.Equipment)?L("Already owned","Đã sở hữu"):L("Unavailable","Chưa thể mua");
        }
    }
}