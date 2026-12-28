using System;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MrX.EditorTools
{
    // One-shot authoring only. The saved prefab is the editable source of all styling.
    public static class WheelTrackAuthor
    {
        const string Art = "Assets/The Archer/Sprites/Onboarding/Ryuen.png";
        const string Maya = "Assets/Maya/Approved5/";
        const string Icons = "Assets/The Archer/Sprites/UI/Abilities/ui_ab_";
        const string Kit = "Assets/The Archer/Layer Lab/GUI Pro-CasualGame/ResourcesData/Sprite/Components/";
        static readonly Vector2 Mid = new Vector2(.5f, .5f), Bottom = new Vector2(.5f, 0), Upper = new Vector2(1,1);
        static readonly Color Ivory = new Color32(255,247,219,255), Gold = new Color32(255,214,115,255),
            Ink = new Color32(60,30,9,255), Mint = new Color32(150,251,218,255);
        static TMP_FontAsset font;
        static Texture2D art;
        static T Asset<T>(string path) where T : Object
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a == null) throw new InvalidOperationException(path);
            return a;
        }

        static RectTransform Box(Transform parent,string name,float w,float h,float x=0,float y=0,Vector2? anchor=null)
        {
            var tr = (RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            tr.SetParent(parent, false);
            tr.anchorMin = tr.anchorMax = anchor ?? Mid;
            tr.sizeDelta = new Vector2(w,h);
            tr.anchoredPosition = new Vector2(x,y);
            return tr;
        }
        static RectTransform Fill(Transform parent,string name)
        {
            var tr = Box(parent,name,0,0);
            tr.anchorMin=Vector2.zero; tr.anchorMax=Vector2.one;
            return tr;
        }
        static Image Paint(RectTransform tr, string path, bool block=false, float scale=1)
        {
            var im=tr.gameObject.AddComponent<Image>();
            im.raycastTarget=block;
            if(path!=null)
            {
                im.sprite=Asset<Sprite>(path);
                if(im.sprite.border!=Vector4.zero){im.type=Image.Type.Sliced;im.pixelsPerUnitMultiplier=scale;}
                else im.preserveAspect=true;
            }
            return im;
        }
        static TextMeshProUGUI Label(Transform parent,string name,string text,int size,float y,float w,
            float h,Color color,float x=0,Vector2? anchor=null)
        {
            var t=Box(parent,name,w,h,x,y,anchor).gameObject.AddComponent<TextMeshProUGUI>();
            t.font=font;
            t.raycastTarget=false;
            t.fontSize=size;
            if(size>=42) t.fontStyle=FontStyles.Bold;
            t.enableAutoSizing=true;
            t.fontSizeMin=size*.78f;
            t.fontSizeMax=size;
            t.color=color;
            t.alignment=TextAlignmentOptions.Center;
            t.text=text;
            return t;
        }
        static Button Action(Transform parent,string name,string text,float y,float w=730,float h=152,
            bool primary=true,Vector2? anchor=null,float x=0,int size=51)
        {
            var tr=Box(parent,name,w,h,x,y,anchor);
            var face=Paint(tr,Maya+(primary?"Gold":"Jade")+".png",true,1.35f);
            var btn=tr.gameObject.AddComponent<Button>();
            btn.targetGraphic=face;
            var tint=btn.colors;
            tint.pressedColor=new Color(.72f,.77f,.82f);
            btn.colors=tint;
            if(text.Length>0) Label(tr,"Nhãn",text,size,0,w-80,h-28,primary?Ink:Ivory);
            return btn;
        }
        static RectTransform Story(Transform parent,string name, bool ending)
        {
            var page=Fill(parent,name);
            Paint(page,null,true).color=new Color32(6,15,24,255);
            var raw=Fill(page,"Tranh").gameObject.AddComponent<RawImage>();
            raw.texture=art;
            raw.uvRect=new Rect(ending ? .5008f : .0008f,0,.4984f,1);
            raw.raycastTarget=false;
            var fit=raw.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio=.5f;
            return page;
        }
        static RectTransform Modal(Transform canvas,string name,string title,float height,out GameObject root)
        {
            var overlay=Fill(canvas,name);
            root=overlay.gameObject;
            Paint(overlay,null,true).color=new Color32(0,8,18,190);
            var frame=Box(overlay,"Khung",990,height);
            Paint(frame,Maya+"Panel.png",true,2.5f);
            Label(frame,"Tiêu đề",title,60,height/2-122,874,99,Gold);
            return frame;
        }
        static Button Card(Transform parent,string id,string title,string help,float y)
        {
            var button=Action(parent,title,"",y,830,215,false);
            var tr=button.transform;
            Paint(Box(tr,"Hình",135,135,-297,0),Icons+id+".png");
            var label=Label(tr,"Tên",title,48,33,525,74,Ivory,76);
            label.alignment=TextAlignmentOptions.MidlineLeft;
            var desc=Label(tr,"Tác dụng",help,32,-34,535,67,Mint,81);
            desc.alignment=TextAlignmentOptions.MidlineLeft;
            return button;
        }
        public static void Create()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit Mode only");
            if(AssetDatabase.LoadAssetAtPath<GameObject>(WheelTrackTrial.PrefabPath))
                throw new InvalidOperationException("Giữ nguyên prefab đã lưu.");
            var tex=(TextureImporter)AssetImporter.GetAtPath(Art);
            tex.textureType=TextureImporterType.Default;
            tex.npotScale=TextureImporterNPOTScale.None;
            tex.mipmapEnabled=false;
            tex.wrapMode=TextureWrapMode.Clamp;
            tex.maxTextureSize=2048;
            tex.textureCompression=TextureImporterCompression.Uncompressed;
            tex.SaveAndReimport();
            art=Asset<Texture2D>(Art);
            font=Asset<TMP_FontAsset>("Assets/The Archer/Scriptables/Resources/Menu Latin Font.asset");
            var scene=UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            var root = new GameObject("Dấu bánh xe",typeof(RectTransform));
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,scene);
            try
            {
                var canvas=root.AddComponent<Canvas>();
                canvas.renderMode=RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder=23000;
                var scale=root.AddComponent<CanvasScaler>();
                scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scale.referenceResolution=new Vector2(1080,2160);
                scale.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
                root.AddComponent<GraphicRaycaster>();
                var ui=root.AddComponent<WheelTrackTrial>();
                var c=root.transform;
                var intro=Story(c,"01   Làng vắng",false);
                ui.introduction=intro.gameObject;
                ui.skip=Action(intro,"Bỏ qua","Bỏ qua",-144,264,102,false,Upper,-172,39);
                Label(intro,"Tiêu đề","DẤU BÁNH XE",82,476,974,120,Gold,0,Bottom);
                Label(intro,"Lời của Ryuen","Chúng đưa dân làng đi rồi!",45,368,995,85,Ivory,0,Bottom);
                ui.chase=Action(intro,"Bắt đầu","Đuổi theo",213,760,162,true,Bottom,0,58);
                Label(intro,"Thưởng","Hoàn thành lần đầu nhận 100 vàng",33,83,970,55,Gold,0,Bottom);

                ui.cloth=Box(c,"02   Mảnh vải",151,151);
                var halo=Paint(Box(ui.cloth,"Điểm đến",157,157),Kit+"IconMisc/Icon_ImageIcon_Tutorial_LineCircle.png");
                halo.color=new Color32(255,230,121,255);
                var flag=Box(ui.cloth,"Vải đỏ",130,130,0,2);
                Paint(flag,"Assets/The Archer/Sprites/Onboarding/Manh vai do.png");
                var toast=Box(c,"03   Hướng dẫn",748,119,0,505,Bottom);
                Paint(toast,Maya+"Jade.png",false,1.7f);
                ui.lesson=toast.gameObject;
                ui.hint=Label(toast,"Thao tác","Kéo cần tới mảnh vải đỏ",44,0,657,95,Ivory);
                var picker=Modal(c,"04   Kỹ năng","CHỌN KỸ NĂNG",1030,out ui.abilityPicker);
                ui.diagonal=Card(picker,"diagonal_shot","Bắn chéo","Thêm hai mũi tên chéo",173);
                ui.fast=Card(picker,"quick_shot","Bắn nhanh","Tăng tốc độ bắn",-62);
                ui.bounce=Card(picker,"ricochet","Đạn nảy","Đạn nảy sang kẻ địch khác",-297);

                var win=Story(c,"05   Qua cổng",true);
                ui.victory=win.gameObject;
                Label(win,"Tiêu đề","MỞ ĐƯỢC LỐI RỒI!",68,491,1000,105,Gold,0,Bottom);
                Label(win,"Manh mối","Vết bánh xe dẫn tới Giếng Cạn.",43,391,1000,77,Ivory,0,Bottom);
                var coin=Box(win,"Quà lần đầu",420,94,0,291,Bottom);
                Paint(Box(coin,"Vàng",91,91,-133,0),Maya+"goldcoin.png");
                ui.reward=Label(coin,"Số lượng","+100 vàng",53,0,335,85,Gold,63);
                ui.journey=Action(win,"Trở về","Về Phiêu lưu",137,778,159,true,Bottom);

                var lost=Modal(c,"Thử lại","CHƯA MỞ ĐƯỢC LỐI",730,out ui.defeat);
                Label(lost,"Mẹo","Kéo sang bên để né hạt lửa.\nThả tay khi đã an toàn để bắn trả.",40,88,850,164,Ivory);
                ui.retry=Action(lost,"Thử lại","Thử lại", -83);
                ui.exitDefeat=Action(lost,"Bỏ qua","Bỏ qua",-240,730,130,false);
                var ask=Modal(c,"Xác nhận bỏ qua","BỎ QUA HƯỚNG DẪN?",734,out ui.confirm);
                Label(ask,"Cảnh báo","Nếu bỏ qua, bạn sẽ không nhận\n100 vàng thưởng lần đầu.",41,99,846,156,Ivory);
                ui.goBack=Action(ask,"Tiếp tục","Tiếp tục hướng dẫn",-78);
                ui.giveUp=Action(ask,"Xác nhận","Bỏ qua, không nhận quà",-239,743,133,false,null,0,41);

                var tip=Box(c,"06   Bánh răng",519,99,-315,-336,Upper);
                ui.settingsTip=tip.gameObject;
                Paint(tip,Maya+"Jade.png",false,1.8f);
                Label(tip,"Chỉ dẫn","Chỉnh hiệu ứng ở Cài đặt",36,0,452,70,Ivory);
                var perf=Modal(c,"07   Máy chậm","CHƠI MƯỢT HƠN?",788,out ui.performance);
                Label(perf,"Đề nghị","Trận vừa rồi hơi giật. Bạn muốn\ngiảm hiệu ứng phụ?",42,125,863,134,Ivory);
                Label(perf,"Ghi chú","Vẫn giữ vệt đạn và vùng cảnh báo.",34,6,850,84,Mint);
                ui.reduce=Action(perf,"Giảm","Giảm hiệu ứng",-122);
                ui.keep=Action(perf,"Giữ","Giữ nguyên",-277,730,130,false);
                foreach(Transform child in c) child.gameObject.SetActive(child==intro);
                PrefabUtility.SaveAsPrefabAsset(root,WheelTrackTrial.PrefabPath,out bool ok);
                if(!ok) throw new InvalidOperationException("Không lưu được prefab.");
            }
            finally
            {
                Object.DestroyImmediate(root);
                UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }
}
