using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace CivilizationReset
{
    public sealed class PrototypeApp : MonoBehaviour
    {
        private enum Page { Boot, Character, Lobby, Round, Result }
        private Page page;
        private RectTransform root, safe, content, actor;
        private Font font;
        private bool female = true, hidden, paused;
        private LocalRound round;
        private Text timer, task, hint;
        private Image actorImage;
        private PrototypeJoystick joystick;
        private Vector2 position;
        private readonly Vector2[] fragments = { new Vector2(570, 360), new Vector2(1300, 380), new Vector2(1150, 760) };
        private readonly List<GameObject> fragmentObjects = new List<GameObject>();
        private readonly Rect[] obstacles = { new Rect(730, 340, 220, 150), new Rect(1030, 570, 230, 100), new Rect(420, 620, 180, 100) };
        private readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        private readonly Color ink = new Color(.13f,.24f,.35f), gold = new Color(.95f,.8f,.45f);
        private Rect lastSafe;
        private int lastW, lastH;
        private GameObject modal;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Launch()
        {
            if (FindObjectOfType<BootPage>() != null)return;
            if (FindObjectOfType<PrototypeApp>() == null) new GameObject("CivilizationReset M1").AddComponent<PrototypeApp>();
        }
        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            font = CivilizationReset.Content.ContentAssets.Load<Font>("GameUI/PrototypeChinese");
            if (!font) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (!FindObjectOfType<EventSystem>()) new GameObject("Input", typeof(EventSystem), typeof(StandaloneInputModule));
            var canvas = new GameObject("Game Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.transform.SetParent(transform, false);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920,1080); scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            root = canvas.GetComponent<RectTransform>();
            safe = Node("Safe area", root, 0,0,1920,1080);
            Show(Page.Boot);
        }
        private RectTransform Node(string name, Transform parent, float x, float y, float w, float h)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent,false); r.anchorMin = r.anchorMax = new Vector2(0,1); r.pivot = new Vector2(0,1);
            r.anchoredPosition = new Vector2(x,-y); r.sizeDelta = new Vector2(w,h); return r;
        }
        private Sprite Art(string key)
        {
            Sprite s; if (sprites.TryGetValue(key,out s)) return s;
            var t = CivilizationReset.Content.ContentAssets.Load<Texture2D>("GameUI/" + key);
            if (!t) { Debug.LogWarning("Missing UI asset: " + key); return null; }
            s = Sprite.Create(t,new Rect(0,0,t.width,t.height),new Vector2(.5f,.5f),100); sprites[key]=s; return s;
        }
        private Image Picture(string key, float x,float y,float w,float h, bool preserve = false)
        {
            var r=Node(key,content,x,y,w,h); var i=r.gameObject.AddComponent<Image>(); i.sprite=Art(key); i.preserveAspect=preserve; i.raycastTarget=false; return i;
        }
        private Image Box(float x,float y,float w,float h,Color color, Transform parent = null)
        {
            var i=Node("Panel",parent ? parent : content,x,y,w,h).gameObject.AddComponent<Image>(); i.color=color;i.raycastTarget=false;return i;
        }
        private Text Label(string value,float x,float y,float w,float h,int size=30,Color? color=null,TextAnchor alignment=TextAnchor.MiddleLeft,Transform parent=null)
        {
            var t=Node(value,parent ? parent : content,x,y,w,h).gameObject.AddComponent<Text>();t.font=font;t.text=value;t.fontSize=size;t.color=color ?? ink;
            t.alignment=alignment;t.raycastTarget=false;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;return t;
        }
        private Button Button(string value,float x,float y,float w,float h,Action action,string art="button")
        {
            var i=Picture(art,x,y,w,h); i.raycastTarget=true;
            var b=i.gameObject.AddComponent<Button>(); b.onClick.AddListener(()=>action());
            var c=b.colors;c.highlightedColor=new Color(1,1,.9f);c.pressedColor=new Color(.75f,.82f,.9f);b.colors=c;
            Label(value,0,0,w,h,32,ink,TextAnchor.MiddleCenter,i.transform);return b;
        }
        private void Show(Page next)
        {
            if (content) { content.gameObject.SetActive(false); Destroy(content.gameObject); }
            page=next; modal=null; paused=false; joystick=null; content=Node("Page " + next,safe,0,0,1920,1080);
            switch(next) {case Page.Boot: Boot();break;case Page.Character: Character();break;case Page.Lobby: Lobby();break;case Page.Round: Arena();break;case Page.Result: Result();break;}
            if(next==Page.Boot)return;
            Box(0,1040,1920,40,new Color(.04f,.09f,.15f,.94f));
            Label("本地开发原型 · 未连接服务器 · 不产生账号奖励、排行榜或全服贡献",30,1040,1860,40,23,Color.white,TextAnchor.MiddleCenter);
        }
        private void Boot()
        {
            content.SetParent(root, false);
            content.anchorMin=Vector2.zero; content.anchorMax=Vector2.one;
            content.offsetMin=content.offsetMax=Vector2.zero;
            var prefab=CivilizationReset.Content.ContentAssets.Load<GameObject>("UI01/BootPage");
            if(prefab){var old=content;content=Instantiate(prefab,root,false).GetComponent<RectTransform>();Destroy(old.gameObject);content.anchorMin=Vector2.zero;content.anchorMax=Vector2.one;content.offsetMin=content.offsetMax=Vector2.zero;content.GetComponent<BootPage>().Initialize(font,()=>Show(Page.Character));}
            else content.gameObject.AddComponent<BootPage>().Initialize(font, ()=>Show(Page.Character));
        }

        private void Character()
        {
            Picture("character_bg",0,0,1920,1080); Picture("logo",40,25,380,180,true);
            Picture(female?"female":"male",170,140,560,840,true);
            Box(940,210,770,670,new Color(.95f,.94f,.87f,.94f));
            Label("选择演练角色",1000,250,650,90,48);Label("外观不影响移动速度或生命",1000,350,650,65,30);
            Button(female?"女角色 · 已选择":"女角色",1000,460,290,130,()=>{female=true;Show(Page.Character);},"compact");
            Button(!female?"男角色 · 已选择":"男角色",1340,460,290,130,()=>{female=false;Show(Page.Character);},"compact");
            Label("当前仅选择本地外观，不创建线上角色。",1000,630,650,65,27);
            Button("进入大厅",1050,720,530,150,()=>Show(Page.Lobby));
            Button("返回",40,900,260,100,()=>Show(Page.Boot),"compact");
        }
        private void Lobby()
        {
            Picture("lobby",0,0,1920,1080); Picture("logo",770,12,418,199,true);
            Picture("stage",340,690,620,230,true);Picture(female?"female":"male",375,170,500,740,true);
            Picture("plaque",36,22,490,125);Label("演练角色 · "+(female?"女":"男"),75,35,400,60,32);Label("本地环境",75,93,400,35,25);
            Picture("global_card",40,224,400,340);Label("全服解锁",78,250,320,70,36);Label("进度暂不可用\n尚未连接服务器",78,345,320,110,29);
            Picture("rank_card",40,592,400,282);Label("综合排行",78,610,320,65,36);Label("尚未连接排行服务",78,720,320,60,27);
            Picture("panel",1090,210,790,730);Label("逆转生存",1220,260,530,70,46);
            Picture("map_thumb",1220,355,530,240);Label("博物馆 · 场景美术参考",1220,600,550,55,29);
            Label("先验证 300 秒本地闭环\n移动 · 藏匿 · 收集演练目标",1220,665,550,95,30);
            Button("开始本地演练",1200,805,580,180,StartRound);
            Button("切换角色",45,940,310,95,()=>Show(Page.Character),"compact");
            Button("操作帮助",400,940,310,95,()=>Dialog("操作说明","键盘 WASD / 方向键或左下摇杆移动。\n靠近展品按 E 或交互按钮；靠近藏匿点可藏匿。\n演练目标为收集三个记忆碎片，300 秒后结算。\n此目标及地图仅用于原型验收。",null),"compact");
            Button("图鉴",755,940,250,95,()=>Dialog("图鉴","图鉴将在后续阶段接入。",null),"compact");
        }
        private void StartRound() { round=new LocalRound();position=new Vector2(330,450);hidden=false;Show(Page.Round); }
        private void Arena()
        {
            Box(0,0,1920,1080,new Color(.035f,.075f,.12f));
            Box(280,220,1370,660,new Color(.18f,.28f,.32f));
            for(int x=300;x<1650;x+=100) Box(x,220,2,660,new Color(.26f,.38f,.4f));
            for(int y=230;y<880;y+=100) Box(280,y,1370,2,new Color(.26f,.38f,.4f));
            foreach(var o in obstacles) {Box(o.x,o.y,o.width,o.height,new Color(.43f,.39f,.29f));Label("展台",o.x,o.y,o.width,o.height,28,gold,TextAnchor.MiddleCenter);}
            Box(1410,650,160,150,new Color(.08f,.18f,.23f));Label("藏匿区",1410,700,160,50,27,gold,TextAnchor.MiddleCenter);
            fragmentObjects.Clear();
            foreach(var p in fragments) fragmentObjects.Add(Picture("fragment",p.x-30,p.y-30,60,60,true).gameObject);
            actorImage=Picture(female?"player_f":"player_m",position.x-35,position.y-60,70,100,true);actor=actorImage.rectTransform;
            Label("开天序厅 · 原型灰盒地图",55,30,800,65,38,gold);
            timer=Label("05:00",820,30,300,80,56,Color.white,TextAnchor.MiddleCenter);
            task=Label("",55,110,1000,60,32,Color.white);
            hint=Label("",490,935,800,80,30,Color.white,TextAnchor.MiddleCenter);
            var baseImage=Picture("stick_base",50,730,280,280,true);baseImage.raycastTarget=true;
            joystick=baseImage.gameObject.AddComponent<PrototypeJoystick>();
            var knob=Node("Stick knob",baseImage.transform,0,0,100,100);knob.anchorMin=knob.anchorMax=knob.pivot=new Vector2(.5f,.5f);knob.anchoredPosition=Vector2.zero;
            var ki=knob.gameObject.AddComponent<Image>();ki.sprite=Art("stick_knob");ki.raycastTarget=false;joystick.Knob=knob;
            Button("交互 E",1500,900,330,120,Interact,"compact");
            Button("退出演练",1570,40,290,100,()=>{paused=true;Dialog("结束本次演练？","退出将记为中途结束，不会获得任何奖励。",()=>{round.Abandon();Show(Page.Result);});},"compact");
            UpdateRoundUI();
        }
        private void Interact()
        {
            if(page!=Page.Round||paused||round.Finished)return;
            if(hidden){hidden=false;return;}
            if(Vector2.Distance(position,new Vector2(1490,725))<140){hidden=true;return;}
            for(int i=0;i<fragments.Length;i++) if(Vector2.Distance(position,fragments[i])<110 && round.Collect(i)) {fragmentObjects[i].SetActive(false);break;}
        }
        private bool CanMove(Vector2 p)
        {
            if(p.x<310||p.x>1620||p.y<270||p.y>850)return false;
            foreach(var o in obstacles) if(new Rect(o.x-22,o.y-22,o.width+44,o.height+44).Contains(p))return false;
            return true;
        }
        private void Update()
        {
            if(Screen.width!=lastW||Screen.height!=lastH||Screen.safeArea!=lastSafe)
            {
                lastW=Screen.width;lastH=Screen.height;lastSafe=Screen.safeArea;
                if(lastW>0&&lastH>0) {var a=lastSafe;var scale=Mathf.Min(root.rect.width*a.width/lastW/1920f,root.rect.height*a.height/lastH/1080f);safe.localScale=Vector3.one*scale;
                safe.anchoredPosition=new Vector2(root.rect.width*(a.x+a.width*.5f)/lastW-960*scale,-root.rect.height*(1-(a.y+a.height*.5f)/lastH)+540*scale);}
            }
            if(page!=Page.Round||paused||round==null)return;
            round.Tick(Time.deltaTime);
            if(round.Finished){Show(Page.Result);return;}
            if(Input.GetKeyDown(KeyCode.E))Interact();
            Vector2 v=joystick?joystick.Value:Vector2.zero;
            v+=new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical"));v=Vector2.ClampMagnitude(v,1);
            if(!hidden){var delta=new Vector2(v.x,-v.y)*260*Time.deltaTime;var px=position+new Vector2(delta.x,0);if(CanMove(px))position=px;var py=position+new Vector2(0,delta.y);if(CanMove(py))position=py;}
            actor.anchoredPosition=new Vector2(position.x-35,-position.y+60);actorImage.color=new Color(1,1,1,hidden?.3f:1);
            UpdateRoundUI();
        }
        private void UpdateRoundUI()
        {
            int s=Mathf.CeilToInt(round.Remaining);timer.text=(s/60).ToString("00")+":"+(s%60).ToString("00");
            task.text="演练目标：收集记忆碎片 "+round.Collected+" / 3     状态："+(hidden?"藏匿中":"可移动");
            hint.text=hidden?"点击交互离开藏匿区":"靠近碎片或藏匿区后点击交互";
        }
        private void OnApplicationFocus(bool focus) { if(!focus&&joystick)joystick.ResetInput(); }
        private void OnApplicationPause(bool pause) { if(pause&&page==Page.Round){paused=true;if(joystick)joystick.ResetInput();}else if(!pause&&page==Page.Round&&paused&&!modal){Dialog("演练已暂停","本地演练已暂停；正式联网版将由服务器恢复对局状态。",null);} }
        private void Result()
        {
            Picture("lobby",0,0,1920,1080);Box(370,170,1180,730,new Color(.04f,.10f,.17f,.96f));
            Label(round.Abandoned?"演练中途结束":"300 秒演练结束",470,230,980,100,52,gold,TextAnchor.MiddleCenter);
            Label("记忆碎片  "+round.Collected+" / 3",500,400,920,90,42,Color.white,TextAnchor.MiddleCenter);
            Label(round.Collected==3&&!round.Abandoned?"演练目标已完成":"演练目标未完成",500,505,920,70,34,Color.white,TextAnchor.MiddleCenter);
            Label("本地结果仅用于玩法验证，不计正式胜负和奖励。",470,610,980,65,28,Color.white,TextAnchor.MiddleCenter);
            Button("返回大厅",470,745,440,130,()=>Show(Page.Lobby));Button("再练一次",1010,745,440,130,StartRound);
        }
        private void Dialog(string title,string body,Action confirm)
        {
            if(modal)return;var panel=Box(0,0,1920,1080,new Color(0,0,0,.78f));panel.raycastTarget=true;modal=panel.gameObject;
            Box(400,235,1120,610,new Color(.94f,.94f,.88f),panel.transform);Label(title,470,265,980,90,43,ink,TextAnchor.MiddleCenter,panel.transform);
            Label(body,480,380,960,260,30,ink,TextAnchor.MiddleCenter,panel.transform);
            var old=content;content=panel.rectTransform;
            Button(confirm==null?"知道了":"继续演练",500,680,390,110,()=>{Destroy(modal);modal=null;paused=false;},"compact");
            if(confirm!=null)Button("结束演练",1030,680,390,110,()=>confirm(),"compact");
            content=old;
        }
        private void OnDestroy() { foreach(var s in sprites.Values) if(s)Destroy(s); }
    }
}
