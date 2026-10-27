using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace CivilizationReset
{
    public sealed partial class TrainingPage : MonoBehaviour
    {
        [Serializable] public sealed class State {
            public int danger_version;public string danger_phase;public float danger_timer,danger_aim_x,danger_aim_y,danger_radius,danger_degrees;
            public string runtime_id,phase,identity,tutorial_version,rules_version,stage_id;public int step,health,task_count,seq,progress_revision,bot_health,input_ack,motion_version;
            public float x,y,enemy_x,enemy_y,target_x,target_y,timer;public bool paused,alive,complete,loot,health_pack,map_opened,submitted;public int[] learned_steps;public TutorialProgressClient.Config training_config;
        }
        [Serializable] private sealed class Request {public int danger_version=1;public string rules_version="fd07-v1";public string server_id,role_id,tutorial_version="1.0",open_id,runtime_id,command,mutation_id,kind;public bool replay;public int seq,expected_revision,motion_version=2;public float x,y;public TrainingMotion.InputFrame[] inputs;}
        [Serializable] private sealed class Reply {public string kind,error;}
        [Serializable] private sealed class Journal {public string payload,destination;public long started;}
        private TutorialEntryPage owner;private string token,server,role,appearance,openId,journalPath;private bool replay,busy,offline,wantsPause,foreground=true,skipConfirm,authExpired,pausePending;
        private readonly TrainingSaveRetry saveRetry=new TrainingSaveRetry();private bool saveWaitShown,networkRecovering;
        private State state;private Journal journal;private string queued="",notice="";private UnityWebRequest active;
        private RectTransform canvas,world,actor,enemy,goal,item,loot,pack,danger;private Image actorImage;private TrainingAvatar avatar;private GameObject modal;private Text hud,callout;private Button action;
        private PrototypeJoystick joystick;private Font font;private readonly Dictionary<string,Sprite> sprites=new Dictionary<string,Sprite>();
        private Text stepTitle,taskText,healthText,identityText,guideTitle,actionLabel,warningText;
        private RectTransform playerName,objectName;
        private Image actionIcon;private readonly Image[] hearts=new Image[3];private Sprite heartFull,heartEmpty,handIcon,attackIcon;
        private RectTransform mapDot,warning;private Vector2 displayedPlayer,displayedEnemy;private bool displayReady;
        private float lastSnapshotTime;private string modalKey="";private Vector2 lastSize;private UnityEngine.Rect lastSafeArea;
        private readonly TrainingMotion motion=new TrainingMotion();
        private TrainingVisuals visuals;private Image guideIcon,warningIcon;private RectTransform arrow,stoneMark,threat;private bool welcomeDismissed;private string visualState="";
        private Text stoneTimer,enemyName,actionHint,recoveryHint;private float recoveryUntil;
        private float requestRtt,frameMs,peakFrameMs,nextDiagnostics;private int frameCount,slowFrames,requestCount;private Text diagnostics;
        private Vector2 MoveInput(){return Vector2.ClampMagnitude(new Vector2(joystick.Value.x+Input.GetAxisRaw("Horizontal"),-joystick.Value.y-Input.GetAxisRaw("Vertical")),1);}
        private static readonly string[] StepTitles={"","移动到目标点","拾取任务物品","观察身份互换","攻击与石化","避开巡逻者","终局生存演练"};
        private static string JournalPath(string server,string role){var scope=(DevelopmentIdentity.AccountId??"anonymous")+"_"+server+"_"+role+"_1";using(var sha=System.Security.Cryptography.SHA256.Create()){scope=BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(scope))).Replace("-","");}return Path.Combine(Application.persistentDataPath,"tutorial-"+scope+".json");}
        public static bool HasPending(string server,string role){return File.Exists(JournalPath(server,role));}
        private bool canSkip,recoveryBlocked,hasFocus=true,applicationPaused;
        public static void Open(TutorialEntryPage owner,string token,string server,string role,string appearance,bool replay,bool canSkip)
        {
            var go=new GameObject("UI05 Private training",typeof(RectTransform),typeof(TrainingPage));go.transform.SetParent(owner.transform.parent,false);
            var rect=go.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            var p=go.GetComponent<TrainingPage>();p.owner=owner;p.token=token;p.server=server;p.role=role;p.appearance=appearance;p.replay=replay;p.openId=Guid.NewGuid().ToString("N");p.font=CivilizationReset.Content.ContentAssets.Load<Font>("GameUI/PrototypeChinese");
            p.journalPath=JournalPath(server,role);p.canSkip=canSkip;
            owner.gameObject.SetActive(false);p.Build();p.StartCoroutine(p.Initialize());
        }
        private RectTransform Rect(string name,Transform parent,float x,float y,float w,float h){var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;}
        private Image Picture(string key,Transform parent,float x,float y,float w,float h)
        {Sprite sprite;if(!sprites.TryGetValue(key,out sprite)){var t=CivilizationReset.Content.ContentAssets.Load<Texture2D>(key);if(!t)throw new InvalidOperationException("训练素材缺失："+key);sprite=Sprite.Create(t,new UnityEngine.Rect(0,0,t.width,t.height),new Vector2(.5f,.5f),200);sprites[key]=sprite;}var image=Rect(key,parent,x,y,w,h).gameObject.AddComponent<Image>();image.sprite=sprite;image.raycastTarget=false;return image;}
        private Image Box(Transform parent,float x,float y,float w,float h,Color color){var i=Rect("Geometry",parent,x,y,w,h).gameObject.AddComponent<Image>();i.color=color;i.raycastTarget=false;return i;}
        private Text Label(Transform parent,string value,float x,float y,float w,float h,int size=28){var t=Rect("Text",parent,x,y,w,h).gameObject.AddComponent<Text>();t.font=font;t.fontSize=size;t.text=value;t.supportRichText=false;t.color=parent.name=="UI05/panel_celestial"?new Color(.06f,.2f,.33f):Color.white;t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;if(parent.name!="UI05/panel_celestial"){var shadow=t.gameObject.AddComponent<Shadow>();shadow.effectColor=new Color(0,.06f,.13f,.9f);shadow.effectDistance=new Vector2(1,-1);}return t;}
        private Button Button(Transform parent,string label,float x,float y,float w,Action click){var i=Picture("UI04/btn_compact_normal",parent,x,y,w,82);i.raycastTarget=true;var b=i.gameObject.AddComponent<Button>();b.onClick.AddListener(()=>click());Label(i.transform,label,8,4,w-16,70,25).color=Color.white;return b;}
        private Sprite Cached(string key){Sprite result;if(sprites.TryGetValue(key,out result))return result;var t=CivilizationReset.Content.ContentAssets.Load<Texture2D>(key);if(!t)throw new InvalidOperationException("训练素材缺失："+key);result=Sprite.Create(t,new UnityEngine.Rect(0,0,t.width,t.height),new Vector2(.5f,.5f),200);sprites[key]=result;return result;}
        private Button ArtButton(string asset,float x,float y,float w,float h,Action click){var i=Picture("UI05/"+asset,canvas,x,y,w,h);i.raycastTarget=true;var b=i.gameObject.AddComponent<Button>();b.onClick.AddListener(()=>click());return b;}
        private Text LeftLabel(Transform parent,string text,float x,float y,float w,float h,int size){var t=Label(parent,text,x,y,w,h,size);t.alignment=TextAnchor.MiddleLeft;return t;}
        private void Obstacle(float x,float y,float w,float h){
            // Presentation follows the generated authoritative footprint; no gameplay geometry is changed.
            bool tall=h>w;string key=tall?"UI05/training_display_tall_v1":"UI05/training_display_v1";
            if(!sprites.ContainsKey(key)){var texture=Content.ContentAssets.Load<Texture2D>(key);if(!texture)throw new InvalidOperationException("训练展台素材缺失");var bounds=tall?new UnityEngine.Rect(286,109,503,1264):new UnityEngine.Rect(195,197,1084,732);sprites[key]=Sprite.Create(texture,bounds,new Vector2(.5f,.5f),200);}
            Picture(key,world,x,y,w,h).raycastTarget=false;
        }
        private void Build()
        {
            visuals=new TrainingVisuals(font);
            canvas=Rect("Safe canvas",transform,0,0,1920,1080);var view=Rect("Viewport",canvas,0,0,1920,1080);view.gameObject.AddComponent<RectMask2D>();world=Rect("Server world",view,0,0,TrainingGeometry.Width,TrainingGeometry.Height);
            var backdrop=TrainingGeometry.Background;Picture("UI05/bg_tutorial_museum",world,backdrop.x,backdrop.y,backdrop.width,backdrop.height);
            foreach(var obstacle in TrainingGeometry.Obstacles)Obstacle(obstacle.x,obstacle.y,obstacle.width,obstacle.height);
            danger=Rect("Authoritative danger radius",world,0,0,190,190);danger.gameObject.AddComponent<CanvasRenderer>();var dangerGraphic=danger.gameObject.AddComponent<TrainingDangerCircle>();dangerGraphic.color=new Color(1,.32f,.25f,.28f);dangerGraphic.raycastTarget=false;
            goal=Picture("UI05/target_ring",world,0,0,180,96).rectTransform;item=Picture("UI05/memory_fragment",world,0,0,48,54).rectTransform;
            enemy=Picture("UI05/sprite_sentry",world,0,0,110,124).rectTransform;loot=Picture("UI05/loot_pouch",world,0,0,50,50).rectTransform;
            pack=Picture("UI05/icon_health",world,0,0,38,38).rectTransform;
            actorImage=Picture("UI05/"+(appearance=="appearance_male_01"?"sprite_male":"sprite_female"),world,0,0,83,124);actorImage.preserveAspect=true;actor=actorImage.rectTransform;avatar=new TrainingAvatar(appearance,()=>Time.realtimeSinceStartup);
            playerName=Label(world,"你",0,0,180,36,24).rectTransform;objectName=Label(world,"记忆碎片",0,0,200,38,25).rectTransform;
            arrow=Picture("UI05/guide_arrow",world,0,0,150,50).rectTransform;stoneMark=Picture("UI05/status_petrified",world,0,0,72,72).rectTransform;
            stoneTimer=Label(world,"",0,0,300,42,28);enemyName=Label(world,"",0,0,300,36,24);
            Picture("UI05/scrim_footer",canvas,0,795,1920,285);
            Picture("UI05/hud_player",canvas,40,28,486,134);LeftLabel(canvas,"新手训练 · 开天序厅",73,43,420,42,27);LeftLabel(canvas,"生命",74,94,70,42,24);
            heartFull=Cached("UI05/health_full");heartEmpty=Cached("UI05/health_empty");for(int i=0;i<3;i++)hearts[i]=Picture("UI05/health_full",canvas,151+39*i,92,28,35);
            healthText=LeftLabel(canvas,"3/3",291,91,76,43,25);LeftLabel(canvas,"私人演练",368,94,110,36,21);
            Picture("UI05/hud_step",canvas,629,28,640,108);hud=LeftLabel(canvas,"连接训练…",700,44,410,42,25);stepTitle=Label(canvas,"",660,83,580,42,29);
            Picture("UI05/hud_task",canvas,40,194,456,210);Picture("UI05/icon_box",canvas,73,223,32,32);LeftLabel(canvas,"通关条件",121,212,330,50,29);LeftLabel(canvas,"① 保持存活",76,270,370,48,28);taskText=LeftLabel(canvas,"② 找到记忆碎片    0/1",76,320,385,48,27);
            Picture("UI05/tutorial_callout",canvas,453,853,1050,208);guideIcon=Picture("UI05/icon_move",canvas,487,892,61,61);guideTitle=LeftLabel(canvas,"",583,885,875,65,32);callout=LeftLabel(canvas,"",583,950,875,76,27);
            warning=Picture("UI05/warning_banner",canvas,596,162,730,142).rectTransform;warningText=Label(warning,"",30,18,670,105,30);warning.gameObject.SetActive(false);
            warningIcon=Picture("UI05/icon_swap",warning,29,28,56,56);warningText.rectTransform.anchoredPosition=new Vector2(95,-18);warningText.rectTransform.sizeDelta=new Vector2(590,105);threat=Picture("UI05/threat_edge",canvas,1650,440,90,90).rectTransform;
            Picture("UI05/minimap_frame",canvas,1640,30,230,230);var map=Rect("Training geometry",canvas,1668,57,174,179);map.gameObject.AddComponent<RectMask2D>();minimapGeometry=map;
            BuildMapDiagram(map);
            minimapTarget=Box(map,0,0,8,8,Color.cyan).rectTransform;minimapTarget.name="Current objective marker";mapDot=Box(map,0,0,7,7,new Color(1,.83f,.35f)).rectTransform;Label(canvas,"局部地图",1640,265,230,36,22);
            var stick=Picture("UI05/joystick_base",canvas,64,760,256,256);stick.rectTransform.pivot=new Vector2(.5f,.5f);stick.rectTransform.anchoredPosition=new Vector2(192,-888);var capture=Box(canvas,48,740,300,300,Color.clear);capture.name="Joystick capture";capture.raycastTarget=true;joystick=capture.gameObject.AddComponent<PrototypeJoystick>();joystick.Center=stick.rectTransform;var knob=Picture("UI05/joystick_knob",stick.transform,0,0,96,96).rectTransform;knob.anchorMin=knob.anchorMax=knob.pivot=new Vector2(.5f,.5f);knob.anchoredPosition=Vector2.zero;joystick.Knob=knob;
            joystick.Knob.sizeDelta=new Vector2(122,122);movementLabel=Label(canvas,"移动",80,1020,224,42,27);
            var actionTouch=Rect("Action capture",canvas,1610,767,250,250);var touch=actionTouch.gameObject.AddComponent<Image>();touch.color=Color.clear;touch.raycastTarget=true;
            var actionVisual=Picture("UI05/action_ring_normal",actionTouch,18,16,218,218);action=actionTouch.gameObject.AddComponent<UnityEngine.UI.Button>();action.targetGraphic=actionVisual;action.onClick.AddListener(QueueAction);
            var actionState=action.spriteState;actionState.pressedSprite=Cached("UI05/action_ring_pressed");action.spriteState=actionState;action.transition=Selectable.Transition.SpriteSwap;
            handIcon=Cached("UI05/icon_hand");attackIcon=Cached("UI05/icon_attack");actionIcon=Picture("UI05/icon_hand",canvas,1694,832,82,82);actionLabel=Label(canvas,"交互",1650,940,170,48,29);identityText=Label(canvas,"防守身份",1610,1020,254,40,25);
            ArtButton("btn_icon_normal",1490,129,80,80,Pause);Picture("UI05/icon_pause",canvas,1513,152,34,34);
            if(canSkip){ArtButton("btn_secondary_normal",1300,40,248,55,()=>{Pause();skipConfirm=true;Refresh();});var skipLabel=Label(canvas,"跳过引导",1300,43,248,46,24);skipLabel.color=new Color(.06f,.2f,.33f);}
            actionHint=Label(canvas,"",1570,738,340,38,23);recoveryHint=Label(canvas,"进入下一练习，生命已恢复",580,340,760,54,28);recoveryHint.gameObject.SetActive(false);
            diagnostics=Label(canvas,"",550,790,1000,45,22);diagnostics.gameObject.SetActive(false);
            var mapTouch=Box(canvas,1640,30,230,266,Color.clear);mapTouch.raycastTarget=true;mapTouch.gameObject.AddComponent<Button>().onClick.AddListener(ToggleMap);
            CalibrateHud(hud,"StepCounter");CalibrateHud(stepTitle,"StepTitle");CalibrateHud(healthText,"HealthCount");CalibrateHud(taskText,"TaskCondition");
            CalibrateHud(guideTitle,"GuideTitle");CalibrateHud(callout,"GuideBody");CalibrateHud(actionLabel,"ContextActionLabel");CalibrateHud(identityText,"IdentityLabel");
            Refresh();
        }
        private void CalibrateHud(Text label,string id)
        {
            var reference=visuals.Find("move",id);if(reference==null||reference.baseline<=0)return;
            label.font=CivilizationReset.Content.ContentAssets.Load<Font>("GameUI/LobbyChineseRegular")??font;label.fontStyle=FontStyle.Normal;
            var baseline=label.gameObject.AddComponent<BootTextSpacing>();baseline.AlignBaseline=true;
            baseline.BaselineFromTop=reference.baseline+label.rectTransform.anchoredPosition.y;
        }
        private Request Scope(){return new Request{server_id=server,role_id=role};}
        private IEnumerator Send(string path,string body,Action<long,string> callback)
        {
            string url;if(!ServiceEndpoint.TryUrl(path,out url)){callback(0,null);yield break;}
            // Only actions have a sequence/payload replay receipt. Never retry arbitrary POSTs.
            try {
                for(int attempt=0;attempt<2;attempt++){
                    bool retry=false;
                    using(var r=new UnityWebRequest(url,"POST")){
                        active=r;r.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));r.downloadHandler=new DownloadHandlerBuffer();r.SetRequestHeader("Content-Type","application/json");
                        yield return DevelopmentSession.Ready(token);DevelopmentSession.Authorize(r,token);r.timeout=8;
                        float started=Time.realtimeSinceStartup;yield return DesktopTransport.Send(r);DevelopmentSession.Observe(r,token);
                        requestRtt=Time.realtimeSinceStartup-started;requestCount++;active=null;if(r.responseCode==401)authExpired=true;
                        retry=path=="/training/action"&&attempt==0&&r.responseCode<=0&&r.result==UnityWebRequest.Result.ConnectionError&&foreground&&!authExpired;
                        if(!retry){callback(r.responseCode,r.result==UnityWebRequest.Result.Success?r.downloadHandler.text:null);yield break;}
                    }
                    networkRecovering=true;if(joystick)joystick.ResetInput();
                    yield return new WaitForSecondsRealtime(.25f);
                    if(!foreground||authExpired){callback(0,null);yield break;}
                }
            } finally {networkRecovering=false;}
        }
        private static Journal ReadJournal(string text,string server,string role)
        {
            var candidate=JsonUtility.FromJson<Journal>(text);
            if(candidate==null||string.IsNullOrEmpty(candidate.payload))throw new InvalidDataException();
            var saved=JsonUtility.FromJson<Request>(candidate.payload);
            if(saved==null||saved.server_id!=server||saved.role_id!=role||saved.tutorial_version!="1.0"
                ||string.IsNullOrWhiteSpace(saved.mutation_id)||string.IsNullOrWhiteSpace(saved.runtime_id)
                ||(saved.kind!="checkpoint"&&saved.kind!="finished"&&saved.kind!="skipped")
                ||(candidate.destination!="lobby"&&candidate.destination!="character"&&candidate.destination!="replay"))throw new InvalidDataException();
            return candidate;
        }
        private IEnumerator Initialize()
        {
            if(File.Exists(journalPath)){try{journal=ReadJournal(File.ReadAllText(journalPath),server,role);saveRetry.Begin(Time.realtimeSinceStartup,Math.Max(0,(DateTime.UtcNow.Ticks-journal.started)/(double)TimeSpan.TicksPerSecond));}catch{recoveryBlocked=true;offline=true;notice="保存日志无法读取，已停止训练。请保留日志以便恢复。";Refresh();yield break;}yield return Resolve();yield break;}
            yield return OpenRuntime();
        }
        private IEnumerator OpenRuntime()
        {if(busy||!foreground||authExpired||recoveryBlocked||journal!=null)yield break;busy=true;offline=false;pausePending=false;state=null;Refresh();var data=Scope();data.open_id=openId;data.replay=replay;yield return Send("/training/open",JsonUtility.ToJson(data),(code,body)=>{if(body!=null)AcceptBody(body);else{offline=true;notice=code==409?"教程版本或检查点不兼容，请返回角色页。":"连接失败，恢复网络后重试。";}});busy=false;Refresh();if(!offline&&state!=null)StartCoroutine(Pump());}
        private bool CanAct(){return CanPlay()&&(((state.step==2||state.phase=="heal"||state.step==6&&!state.submitted)&&Vector2.Distance(displayedPlayer,new Vector2(state.target_x,state.target_y))<=110)||(state.step==4&&state.phase=="attack"&&state.identity=="attacker"&&Vector2.Distance(displayedPlayer,new Vector2(state.enemy_x,state.enemy_y))<=110));}
        private void QueueAction(){if(CanAct())queued=state.step==4&&state.phase=="attack"?"attack":"interact";}
        private void UpdateControls(){if(!action||!joystick)return;joystick.InputEnabled=CanPlay()&&state.phase!="stone";bool ready=CanAct();action.interactable=ready;actionIcon.color=actionLabel.color=ready?Color.white:new Color(.65f,.7f,.75f);actionHint.text=networkRecovering?"正在恢复连接…":!CanPlay()?"":state.phase=="stone"?"石化中":state.phase=="heal"?(ready?"回血（E）":"靠近血包"):state.step==6&&!state.submitted?(ready?"操作（E）":"靠近目标光圈"):state.step==2?(ready?"交互（E）":"靠近公共节点"):state.step==4&&state.phase=="attack"?(ready?"攻击（E）":"靠近教学机器人"):"当前无需操作";recoveryHint.gameObject.SetActive(CanPlay()&&Time.unscaledTime<recoveryUntil);}
        private bool CanPlay(){return !mapOverlay&&state!=null&&!state.paused&&!state.complete&&state.alive&&!offline&&!networkRecovering&&!wantsPause&&!pausePending&&!skipConfirm&&foreground&&journal==null;}
        private static bool Finite(float value){return !float.IsNaN(value)&&!float.IsInfinity(value);}
        private void AcceptBody(string body){State next=null;try{if(!string.IsNullOrEmpty(body))next=JsonUtility.FromJson<State>(body);}catch(ArgumentException){}Accept(next);}
        private void Accept(State next){
            if(next==null||string.IsNullOrWhiteSpace(next.runtime_id)||next.step<1||next.step>6||next.health<0||next.health>3||next.seq<0||next.input_ack<0
                ||!Finite(next.danger_aim_x)||!Finite(next.danger_aim_y)||!Finite(next.danger_timer)||next.danger_timer<0||!Finite(next.danger_radius)||next.danger_radius<=0||next.danger_radius>95||next.danger_degrees!=100||(next.danger_phase!="idle"&&next.danger_phase!="telegraph"&&next.danger_phase!="recover")
                ||!Finite(next.x)||!Finite(next.y)||!Finite(next.enemy_x)||!Finite(next.enemy_y)||!Finite(next.target_x)||!Finite(next.target_y)||!Finite(next.timer)||next.timer<0){
                offline=true;queued="";if(joystick)joystick.ResetInput();notice="训练状态无效，已暂停。请恢复检查点后继续。";return;
            }
            if(next.danger_version!=1||next.motion_version!=2||next.rules_version!="fd07-v1"||!TutorialProgressClient.ValidConfig(next.training_config)){offline=true;notice="训练服务版本不兼容，请更新服务后重试。";return;}if(state!=null&&next.step!=state.step&&next.health>state.health)recoveryUntil=Time.unscaledTime+3;bool snap=state==null||state.runtime_id!=next.runtime_id||state.step!=next.step||state.alive!=next.alive||next.paused||(next.phase=="stone"&&state.phase!="stone");if(state!=null&&state.runtime_id==next.runtime_id&&Time.realtimeSinceStartup-lastSnapshotTime<1&&!state.paused&&!next.paused){if(next.health<state.health)GameAudio.Cue("hit");else if(next.health>state.health||next.loot&&!state.loot)GameAudio.Cue("pickup");else if(next.submitted&&!state.submitted)GameAudio.Cue("confirm");else if(next.phase=="reverse_warning"&&state.phase!="reverse_warning")GameAudio.Cue("warning");}if(avatar!=null)avatar.Receive(next);state=next;if(mapAwaiting&&next.paused&&next.map_opened){mapAwaiting=false;if(mapResume){mapResume=false;queued="resume";}}if(next.paused)pausePending=false;lastSnapshotTime=Time.realtimeSinceStartup;motion.Receive(new Vector2(state.x,state.y),state.input_ack,snap||!displayReady);displayedPlayer=motion.Position;if(snap||!displayReady){displayedEnemy=new Vector2(state.enemy_x,state.enemy_y);displayReady=true;}DrawWorld();}
        private IEnumerator Pump()
        {
            while(gameObject.activeSelf&&state!=null&&!offline&&journal==null){
                float nextSend=Time.realtimeSinceStartup+.05f;
                if(!busy&&(!state.paused||!string.IsNullOrEmpty(queued)||wantsPause)){string command=queued;queued="";if(wantsPause){command="pause";wantsPause=false;pausePending=true;}if(string.IsNullOrEmpty(command))command="move";
                    var data=Scope();data.runtime_id=state.runtime_id;data.seq=state.seq+1;data.command=command;data.inputs=motion.Pending();
                    busy=true;yield return Send("/training/action",JsonUtility.ToJson(data),(code,body)=>{if(body!=null)AcceptBody(body);else{offline=true;joystick.ResetInput();notice="连接中断，训练已暂停。恢复时从本组起点继续。";}});busy=false;Refresh();
                }
                do{yield return null;}while(Time.realtimeSinceStartup<nextSend);
            }
        }
        private void Pause(){if(!joystick||journal!=null)return;joystick.ResetInput();queued="";wantsPause=true;skipConfirm=false;Refresh();}
        private void UpdateSaveRecovery(){if(journal==null)return;if(saveRetry.Expired(Time.realtimeSinceStartup)&&!saveWaitShown){saveWaitShown=true;notice="超过30秒仍未确认。日志已保留，请恢复网络后点击查询结果。";Refresh();}if(saveRetry.ShouldQuery(Time.realtimeSinceStartup,busy,foreground,authExpired))StartCoroutine(Resolve(true));}
        private void Update(){UpdateSaveRecovery();if(Input.GetKeyDown(KeyCode.M))ToggleMap();if(Input.GetKeyDown(KeyCode.E))QueueAction();if(Input.GetKeyDown(KeyCode.Escape)){if(mapOverlay)ToggleMap();else Pause();}if(Input.GetKeyDown(KeyCode.F3))diagnostics.gameObject.SetActive(!diagnostics.gameObject.activeSelf);float ms=Time.unscaledDeltaTime*1000;frameMs=frameCount==0?ms:Mathf.Lerp(frameMs,ms,.05f);frameCount++;peakFrameMs=Mathf.Max(peakFrameMs,ms);if(ms>33.4f)slowFrames++;if(diagnostics.gameObject.activeSelf&&Time.realtimeSinceStartup>nextDiagnostics){nextDiagnostics=Time.realtimeSinceStartup+.5f;diagnostics.text="帧耗时 "+frameMs.ToString("F1")+"ms  请求往返 "+(requestRtt*1000).ToString("F0")+"ms  慢帧 "+slowFrames+" / "+frameCount;}Resize();LayoutTrainingMap();}
        private void LateUpdate(){if(state==null)return;bool playing=CanPlay();displayedPlayer=motion.Tick(playing&&state.phase!="stone"?MoveInput():Vector2.zero,Time.unscaledDeltaTime,playing);if(CanPlay()&&Time.realtimeSinceStartup-lastSnapshotTime<.35f){float blend=1-Mathf.Exp(-Time.unscaledDeltaTime/0.065f);displayedEnemy=Vector2.Lerp(displayedEnemy,new Vector2(state.enemy_x,state.enemy_y),blend);}DrawWorld();UpdateMarkers();UpdateControls();UpdateCompactText();}
        private void UpdateMarkers(){if(state==null)return;stoneMark.anchoredPosition=new Vector2(displayedPlayer.x-36,-displayedPlayer.y+210);stoneTimer.rectTransform.anchoredPosition=new Vector2(displayedPlayer.x-150,-displayedPlayer.y+255);enemyName.rectTransform.anchoredPosition=new Vector2(displayedEnemy.x-enemyName.rectTransform.sizeDelta.x/2,-displayedEnemy.y+160);Vector2 target;string caption;GuidedTarget(out target,out caption);var direction=target-displayedPlayer;var point=displayedPlayer+Vector2.ClampMagnitude(direction,170);arrow.anchoredPosition=new Vector2(point.x-75,-point.y-25);arrow.localEulerAngles=new Vector3(0,0,-Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg);}
        private void DrawWorld(){if(state==null||!actor)return;world.anchoredPosition=new Vector2(-Mathf.Clamp(displayedPlayer.x-960,0,TrainingGeometry.Width-1920),Mathf.Clamp(displayedPlayer.y-540,0,TrainingGeometry.Height-1080));Place(actor,displayedPlayer.x,displayedPlayer.y,83,124);if(avatar!=null)avatar.Draw(actorImage,state,displayedPlayer,CanPlay());playerName.anchoredPosition=new Vector2(displayedPlayer.x-90,-displayedPlayer.y+170);if(state.danger_version==1&&state.danger_phase!="idle")displayedEnemy=new Vector2(state.enemy_x,state.enemy_y);Place(enemy,displayedEnemy.x,displayedEnemy.y,110,124);DrawDanger();Place(loot,displayedEnemy.x+55,displayedEnemy.y,50,50);if(state.phase=="heal")Place(pack,state.target_x,state.target_y,38,38);else Place(pack,displayedEnemy.x-55,displayedEnemy.y,38,38);RefreshTargetGuidance();UpdateLocalMap();}
        private bool HasDangerLesson=>state!=null&&state.alive&&state.step>=5&&!state.complete&&state.phase!="stone";
        private void DrawDanger(){
            bool directional=state.danger_version==1;
            float radius=directional?state.danger_radius:(state.step==5?95:55);
            danger.sizeDelta=Vector2.one*radius*2;
            var center=directional?new Vector2(state.enemy_x,state.enemy_y):displayedEnemy;
            danger.anchoredPosition=new Vector2(center.x-radius,-center.y+radius);
            danger.GetComponent<TrainingDangerCircle>().SetSector(state.danger_aim_x,state.danger_aim_y,directional?state.danger_degrees:360);
            danger.GetComponent<TrainingDangerCircle>().color=new Color(1,.32f,.25f,directional&&state.danger_phase!="telegraph"?.12f:.28f);
            danger.gameObject.SetActive(HasDangerLesson);
        }
        private bool lastLeftLayout;private Text movementLabel;
        private void Resize(){if(!canvas)return;var rt=(RectTransform)transform;var a=Screen.safeArea;if(lastSize==rt.rect.size&&lastSafeArea==a&&lastLeftLayout==SettingsRuntime.LeftHanded)return;lastLeftLayout=SettingsRuntime.LeftHanded;lastSize=rt.rect.size;lastSafeArea=a;float k=Mathf.Min(rt.rect.width*a.width/Mathf.Max(1,Screen.width)/1920,rt.rect.height*a.height/Mathf.Max(1,Screen.height)/1080);canvas.localScale=Vector3.one*k;canvas.anchoredPosition=new Vector2(rt.rect.width*(a.x+a.width/2)/Mathf.Max(1,Screen.width)-960*k,-rt.rect.height*(1-(a.y+a.height/2)/Mathf.Max(1,Screen.height))+540*k);float density=MobileLayout.Density;ApplyCompact(Mathf.Min(a.width/1920,a.height/1080)/density);}
        private static void Place(RectTransform r,float x,float y,float w,float h){r.anchoredPosition=new Vector2(x-w/2,-y+h);}
        private string VisualState(){if(state==null)return "move";if(state.step==4&&state.phase=="stone")return "stone";if(state.step==3||state.phase=="reverse_warning")return "role_warning";return new[]{"","move","interact","role_warning","attack","patrol","final"}[Mathf.Clamp(state.step,1,6)];}
        private void ModalAction(string evt){if(busy)return;switch(evt){case "BeginRequested":case "ResumeRequested":welcomeDismissed=true;queued="resume";break;case "SkipRequested":skipConfirm=true;break;case "SkipCancelled":skipConfirm=false;welcomeDismissed=true;queued="resume";break;case "SkipConfirmed":StartCoroutine(Save("skipped","lobby"));break;case "FinishRequested":StartCoroutine(Save("finished","lobby"));break;case "ReplayRequested":StartCoroutine(Save("finished","replay"));break;case "LeaveRequested":StartCoroutine(Save("checkpoint",state!=null&&state.rules_version=="fd07-v1"?"lobby":"character"));break;case "RetryStepRequested":queued="retry";break;case "CommitRetryRequested":StartCoroutine(Resolve());break;case "StayRequested":notice="保存结果仍待确认，训练保持暂停。";break;}Refresh();}
        private void Refresh()
        {
            if(state!=null){Place(goal,state.target_x,state.target_y+48,180,96);Place(item,state.target_x,state.target_y,48,54);objectName.anchoredPosition=new Vector2(state.target_x-100,-state.target_y+100);objectName.gameObject.SetActive(state.step==2);
                DrawDanger();
                goal.gameObject.SetActive(state.step==1||state.step==2||state.step==5);item.gameObject.SetActive(state.step==2);enemy.gameObject.SetActive(state.step>=3);loot.gameObject.SetActive(state.loot);pack.gameObject.SetActive(state.health_pack);actorImage.color=state.phase=="stone"?Color.gray:Color.white;
                hud.text="引导 "+state.step+"/6";stepTitle.text=StepTitles[Mathf.Clamp(state.step,1,6)];healthText.text=state.health+"/3";taskText.text="② 找到记忆碎片    "+state.task_count+"/1";identityText.text=state.identity=="attacker"?"进攻身份":"防守身份";for(int i=0;i<3;i++)hearts[i].sprite=i<state.health?heartFull:heartEmpty;
                guideTitle.text=StepTitles[Mathf.Clamp(state.step,1,6)];warning.gameObject.SetActive(state.timer>0);warningText.text=(state.step==3?"防守 → 进攻":state.phase=="reverse_warning"?"进攻 → 防守":state.phase=="stone"?"石化中，暂时无法行动":"终局生存")+"\n"+Mathf.CeilToInt(state.timer)+" 秒";
                string[] instructions={"","拖动摇杆或 WASD 走到光圈。","靠近记忆碎片，按 E 或点击交互。","观察15秒预警；结束后转为进攻。","靠近教学机器人，按 E 攻击。","新练习生命已恢复；避开巡逻者，走到光圈。","新练习生命已恢复；躲避追猎者，存活满60秒。"};
                callout.text=state.step==4&&state.phase!="attack"?(state.phase=="reverse_warning"?"进攻 → 防守：完整15秒预警，随后机器人反击。":state.phase=="stone"?"被命中扣1生命，石化2秒，期间不能移动或攻击。":"机器人正在接近，请体验一次命中。"):instructions[Mathf.Clamp(state.step,1,6)];
                visualState=VisualState();var titleNode=visuals.Find(visualState,"GuideTitle");var bodyNode=visuals.Find(visualState,"GuideBody");var iconNode=visuals.Find(visualState,"GuideIcon");
                var stepNode=visuals.Find(visualState,"StepTitle");if(stepNode!=null)stepTitle.text=stepNode.text;
                if(titleNode!=null)guideTitle.text=titleNode.text;if(bodyNode!=null)callout.text=bodyNode.text;if(iconNode!=null)guideIcon.sprite=Cached("UI05/"+iconNode.asset);
                if(state.phase=="receive_hit"){guideTitle.text="观察防守时被命中的反馈";callout.text="机器人正在接近；命中后扣除1生命并石化2秒。";}
                if(state.phase=="reverse_warning")callout.text="15秒后转回防守，随后体验机器人命中。";
                warningIcon.sprite=Cached("UI05/"+(state.step==6?"icon_skull":state.phase=="stone"?"icon_shield":"icon_swap"));warning.gameObject.SetActive(state.timer>0&&state.phase!="stone");
                if(state.step==3||state.phase=="reverse_warning")warningText.text="身份即将互换\n"+Mathf.CeilToInt(state.timer)+" 秒 · "+(state.step==3?"防守 → 进攻":"进攻 → 防守");
                if(state.step==6)warningText.text="最后一分钟\n"+TimeSpan.FromSeconds(Mathf.CeilToInt(state.timer)).ToString(@"mm\:ss")+" · 活到倒计时结束";
                arrow.gameObject.SetActive(state.step==1);stoneMark.gameObject.SetActive(state.phase=="stone");threat.gameObject.SetActive(state.step==6&&Vector2.Distance(displayedPlayer,displayedEnemy)<400);
                stoneTimer.gameObject.SetActive(state.phase=="stone");stoneTimer.text="石化中  "+state.timer.ToString("F1")+" 秒";enemyName.gameObject.SetActive(state.step>=3);enemyName.text=state.step>=5?(state.step==5?"巡逻者 · 教学投影":"追猎者 · 教学投影"):"教学机器人";
            }
            UpdateMarkers();actionLabel.text=state!=null&&state.step==2?"交互":"攻击";actionIcon.sprite=state!=null&&state.step==2?handIcon:attackIcon;
            var actionText=visuals.Find(VisualState(),"ContextActionLabel");var actionArt=visuals.Find(VisualState(),"ContextActionIcon");if(actionText!=null)actionLabel.text=actionText.text;if(actionArt!=null)actionIcon.sprite=Cached("UI05/"+actionArt.asset);
            RefreshGroups();RefreshTargetGuidance();UpdateControls();
            if(mapOverlay){if(modal)modal.SetActive(false);return;}
            string template=journal!=null?"save_failed":offline||state==null?"reconnecting":state.complete?"complete":!state.alive?"retry_step":skipConfirm?"skip_confirm":state.paused||wantsPause||pausePending?(!welcomeDismissed&&state.step==1?"welcome":"paused"):"";
            string nextModal=template+busy+notice+authExpired;
            if(nextModal==modalKey)return;modalKey=nextModal;
            if(modal){modal.SetActive(false);Destroy(modal);}modal=null;
            if(template=="")return;
            joystick.ResetInput();var copy=new Dictionary<string,string>();
            if(template=="complete"){
                copy["ModalTitle"]=state!=null&&state.rules_version=="fd07-v1"?"三组训练已完成":"训练已完成";
                copy["ModalBody1"]=state!=null&&state.rules_version=="fd07-v1"?"采集后必须提交，提交后还要活到结束。":"本次私人演练已完成，请保存训练结果。";
                copy["ModalBody2"]="训练不发放正式奖励；保存后返回大厅。";
            }
            if(template=="paused"){copy["ModalSecondaryLabel"]="保存返回大厅";copy["ModalBody2"]="已完成整组会保留；本组下次从起点继续。";}
            if(template=="welcome"){copy["ModalBody1"]="三组教学：探索、攻击与回血、采集提交并存活。";copy["ModalBody2"]="私人训练不消耗贡献资格，不发放正式奖励。";}
            if(template=="skip_confirm"){copy["ModalBody1"]="跳过后进入大厅，不会标记已完成三组教学。";copy["ModalBody2"]="之后可在大厅点击「再次练习」补做。";}
            if(template=="save_failed"){copy["ModalBody1"]=saveWaitShown?"本次结果待确认，训练保持暂停。":"正在自动查询原操作，确认后继续。";copy["ModalPrimaryLabel"]="查询结果";}
            if(template=="save_failed"&&busy){
                var pending=JsonUtility.FromJson<Request>(journal.payload);
                copy["ModalTitle"]=journal.destination=="character"?"正在保存当前进度":pending!=null&&pending.kind=="skipped"?"正在记录跳过选择":"正在同步训练结果";
                copy["ModalBody1"]="正在确认原操作，请稍候。";
                copy["ModalBody2"]=journal.destination=="character"?"确认保存后返回角色页。":"服务器确认前，训练保持暂停。";
            }else if(template=="reconnecting"){
                copy["ModalTitle"]=busy?"正在准备私人训练":"训练暂时无法恢复";
                copy["ModalBody1"]=busy?"正在加载角色与训练检查点。":recoveryBlocked?"本机保存日志无法读取。":"请恢复连接后重试。";
                copy["ModalBody2"]=busy?"请稍候，训练尚未开始。":recoveryBlocked?"日志已保留，暂不能开启新的训练。":"从本组起点继续，不会重复创建角色。";
            }else if(busy)copy["ModalBody2"]="正在连接服务器，请稍候…";
            if(!busy&&!string.IsNullOrEmpty(notice)&&(offline||journal!=null))copy["ModalBody2"]=notice;
            if(authExpired){template="paused";copy["ModalTitle"]="登录已过期";copy["ModalBody1"]="重新登录后恢复原角色与待确认操作。";copy["ModalBody2"]="本机保存日志将保留。";copy["ModalPrimaryLabel"]="重新登录";copy["ModalSecondaryLabel"]="返回角色";}
            Action<string> callback=ModalAction;
            if(authExpired)callback=evt=>{owner.TrainingAuthExpired();Close();};
            modal=visuals.Modal(canvas,template,callback,copy,!busy);
            var restoreSpinner=modal.transform.Find("RestoreSpinner");if(restoreSpinner)restoreSpinner.gameObject.SetActive(busy);
            if(!canSkip&&template=="welcome"){var button=modal.transform.Find("ModalSecondary");if(button)button.GetComponent<Button>().interactable=false;}
            if(template=="reconnecting"&&!busy){Button(modal.transform,"恢复检查点",600,700,340,()=>{openId=Guid.NewGuid().ToString("N");StartCoroutine(OpenRuntime());}).interactable=!recoveryBlocked;Button(modal.transform,"返回角色",980,700,340,()=>{owner.TrainingReturn(false);Close();});}
            LayoutCompactModal();
        }
        private IEnumerator Save(string kind,string destination)
        {
            if(busy||!foreground||authExpired||recoveryBlocked||journal!=null||state==null||kind=="skipped"&&!canSkip)yield break;
            var data=Scope();data.runtime_id=state.runtime_id;data.mutation_id=Guid.NewGuid().ToString("N");data.expected_revision=state.progress_revision;data.kind=kind;
            var next=new Journal{payload=JsonUtility.ToJson(data),destination=destination,started=DateTime.UtcNow.Ticks};
            try{File.WriteAllText(journalPath+".tmp",JsonUtility.ToJson(next));if(File.Exists(journalPath))throw new IOException("pending operation");File.Move(journalPath+".tmp",journalPath);journal=next;saveWaitShown=false;notice="";saveRetry.Begin(Time.realtimeSinceStartup);}catch{notice="无法写入本机操作日志，未发送保存。";offline=true;Refresh();yield break;}
            yield return Submit();
        }
        private static string SaveStatus(string body){try{return string.IsNullOrEmpty(body)?null:JsonUtility.FromJson<Reply>(body).kind;}catch{return null;}}
        private IEnumerator Submit()
        {busy=true;Refresh();long code=0;string body=null;yield return Send("/training/save",journal.payload,(c,b)=>{code=c;body=b;});busy=false;saveRetry.QueryFinished(Time.realtimeSinceStartup);
            if(SaveStatus(body)=="committed"){FinishSave();yield break;}
            if(code==409||code==400||code==404){if(!ClearJournal())yield break;offline=true;notice="当前运行已失效或版本变化，请恢复检查点后再保存。";Refresh();yield break;}
            Refresh();
        }
        private IEnumerator Resolve(bool automatic=false)
        {
            if(busy||journal==null||authExpired||!foreground)yield break;
            busy=true;Refresh();string kind=null;
            yield return Send("/training/status",journal.payload,(code,body)=>{kind=SaveStatus(body);});
            busy=false;saveRetry.QueryFinished(Time.realtimeSinceStartup);
            if(kind=="committed"){FinishSave();yield break;}
            if(foreground&&!authExpired&&TrainingSaveRetry.MayResubmit(kind)&&(!automatic||!saveRetry.Expired(Time.realtimeSinceStartup))){yield return Submit();yield break;}
            Refresh();
        }
        private bool ClearJournal(){try{File.Delete(journalPath);journal=null;return true;}catch{notice="服务器结果已返回，但本机操作日志无法清除。请恢复存储权限后查询。";Refresh();return false;}}
        private void FinishSave(){if(!foreground||journal==null)return;string target=journal.destination;if(!ClearJournal())return;if(target=="replay"){replay=true;state=null;openId=Guid.NewGuid().ToString("N");StartCoroutine(OpenRuntime());}else{owner.TrainingReturn(target=="lobby");Close();}}
        private void Close(){gameObject.SetActive(false);Destroy(gameObject);}
        private void OnApplicationFocus(bool focus){hasFocus=focus;foreground=hasFocus&&!applicationPaused;if(!foreground)Pause();}
        private void OnApplicationPause(bool paused){applicationPaused=paused;foreground=hasFocus&&!applicationPaused;if(!foreground)Pause();}
        private void OnDisable(){if(joystick)joystick.ResetInput();if(active!=null)active.Abort();StopAllCoroutines();}
        private void OnDestroy(){if(visuals!=null)visuals.Dispose();if(frameCount>0)Debug.Log("UI05 performance: frames="+frameCount+" slow="+slowFrames+" peak_ms="+peakFrameMs.ToString("F1")+" last_rtt_ms="+(requestRtt*1000).ToString("F0")+" requests="+requestCount);foreach(var s in sprites.Values)if(s)Destroy(s);}
    }
}
