// Run only in an isolated Unity Editor QA project; synthetic snapshots never enter gameplay.
using System;
using System.IO;
using System.Reflection;
using CivilizationReset;
using UnityEngine;
using UnityEngine.UI;
public static class TrainingStatesRender
{
    static void Set(object p,string k,object v){p.GetType().GetField(k,BindingFlags.NonPublic|BindingFlags.Instance).SetValue(p,v);}
    static void Call(object p,string k,params object[] args){p.GetType().GetMethod(k,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(p,args);}
    static object Get(object p,string k){return p.GetType().GetField(k,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(p);}
    static void Check(bool ok,string why){if(!ok)throw new Exception("Interaction: "+why);}
    static void CheckControls(TrainingPage page,TrainingPage.State state){
        var button=(Button)Get(page,"action");var stick=(PrototypeJoystick)Get(page,"joystick");
        Check(button.GetComponent<RectTransform>().sizeDelta==new Vector2(250,250),"action capture dimensions");
        Check(stick.GetComponent<RectTransform>().sizeDelta==new Vector2(300,300),"joystick capture dimensions");
        if(state.step==2){
            Set(page,"displayedPlayer",new Vector2(state.target_x-111,state.target_y));Call(page,"UpdateControls");Check(!button.interactable,"out-of-range interaction");
            Call(page,"QueueAction");Check((string)Get(page,"queued")=="","keyboard bypassed range");
            Set(page,"displayedPlayer",new Vector2(state.target_x-110,state.target_y));Call(page,"UpdateControls");Check(button.interactable,"valid interaction disabled");
            Call(page,"QueueAction");Check((string)Get(page,"queued")=="interact","interaction not queued");Set(page,"queued","");
            state.paused=true;Call(page,"UpdateControls");Check(!button.interactable&&!stick.InputEnabled,"pause did not block controls");state.paused=false;
            Set(page,"pausePending",true);Call(page,"UpdateControls");Check(!button.interactable&&!stick.InputEnabled,"in-flight pause reopened controls");Set(page,"pausePending",false);
            Set(page,"skipConfirm",true);Call(page,"UpdateControls");Check(!button.interactable&&!stick.InputEnabled,"skip modal reopened controls");Set(page,"skipConfirm",false);
        }
        if(state.step==4&&state.phase=="attack"){
            Set(page,"displayedPlayer",new Vector2(state.enemy_x-100,state.enemy_y));Call(page,"UpdateControls");Check(button.interactable,"attacker in range disabled");
            state.identity="defender";Call(page,"UpdateControls");Check(!button.interactable,"defender attack enabled");state.identity="attacker";
        }
        if(state.phase=="stone")Check(!button.interactable&&!stick.InputEnabled,"stone controls enabled");
        Set(page,"displayedPlayer",new Vector2(state.x,state.y));Call(page,"UpdateControls");Call(page,"DrawWorld");
    }
    static void CaptureExtra(TrainingPage page,Camera camera,RenderTexture desktop,string folder,string name){
        var safe=(RectTransform)Get(page,"canvas");
        foreach(bool compact in new[]{false,true}){
            int w=compact?640:1920,h=compact?360:1080;
            Call(page,"ApplyCompact",compact?1f/3:1f);Call(page,"DrawWorld");Call(page,"UpdateMarkers");Call(page,"LayoutTrainingMap");safe.localScale=Vector3.one*(compact?1f/3:1f);safe.anchoredPosition=Vector2.zero;
            var target=new RenderTexture(w,h,24);camera.targetTexture=target;Canvas.ForceUpdateCanvases();camera.Render();
            var prior=RenderTexture.active;RenderTexture.active=target;var png=new Texture2D(w,h,TextureFormat.RGB24,false);
            png.ReadPixels(new Rect(0,0,w,h),0,0);png.Apply();File.WriteAllBytes(Path.Combine(folder,"extra-"+name+"-"+w+".png"),png.EncodeToPNG());
            RenderTexture.active=prior;camera.targetTexture=desktop;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(png);
        }
        Call(page,"ApplyCompact",1f);safe.localScale=Vector3.one;
    }
    static void CheckLocalMapAndJoystick(){
        Check(TrainingGeometry.Obstacles.Length==0&&TrainingGeometry.Walls.Length==4,"reference walls/removed stands");
        foreach(var p in new[]{new Vector2(500,400),new Vector2(1900,400),new Vector2(500,1300),new Vector2(1900,1300)})Check(!TrainingGeometry.Walkable(p),"corner wall traversable");
        foreach(var p in new[]{new Vector2(400,700),new Vector2(1200,400),new Vector2(1200,1300),new Vector2(2000,800),new Vector2(1520,970)})Check(TrainingGeometry.Walkable(p),"cross corridor blocked");
        Check(!TrainingGeometry.Walkable(new Vector2(float.NaN,700)),"nonfinite geometry accepted");
        Debug.Log("UI05 generated geometry parity PASS");
        var method=typeof(TrainingPage).GetMethod("LocalMapRegion",BindingFlags.NonPublic|BindingFlags.Static);
        foreach(var position in new[]{Vector2.zero,new Vector2(1200,800),new Vector2(2400,1600)}){
            var region=(Rect)method.Invoke(null,new object[]{position});
            Check(region.xMin>=0&&region.yMin>=0&&region.xMax<=2400&&region.yMax<=1600,"local map bounds");
            Check(region==new Rect(0,0,2400,1600),"reference schematic extent");
            Check(position.x>=region.xMin&&position.x<=region.xMax&&position.y>=region.yMin&&position.y<=region.yMax,"player outside local map");
        }
        var go=new GameObject("Joystick QA",typeof(RectTransform),typeof(PrototypeJoystick));var stick=go.GetComponent<PrototypeJoystick>();
        var knob=new GameObject("Knob",typeof(RectTransform)).GetComponent<RectTransform>();knob.SetParent(go.transform,false);stick.Knob=knob;stick.Center=(RectTransform)go.transform;
        var first=new UnityEngine.EventSystems.PointerEventData(null){pointerId=1,position=RectTransformUtility.WorldToScreenPoint(null,stick.Center.TransformPoint(Vector3.right*50))};
        var second=new UnityEngine.EventSystems.PointerEventData(null){pointerId=2,position=RectTransformUtility.WorldToScreenPoint(null,stick.Center.TransformPoint(Vector3.left*50))};
        stick.OnPointerDown(first);Check(stick.Value.x>0,"joystick did not capture");var original=stick.Value;
        stick.OnPointerDown(second);stick.OnDrag(second);stick.OnPointerUp(second);Check(stick.Value==original,"second pointer stole capture");
        stick.OnCancel(new UnityEngine.EventSystems.BaseEventData(null));Check(stick.Value==Vector2.zero&&knob.anchoredPosition==Vector2.zero,"cancel retained input");
        stick.OnPointerDown(second);Check(stick.Value.x<0,"cancel did not release pointer");stick.InputEnabled=false;Check(stick.Value==Vector2.zero,"disable retained input");
        UnityEngine.Object.DestroyImmediate(go);Debug.Log("UI05 local-map bounds/aspect and joystick ownership/cancel PASS");
    }
    public static void Run()
    {
        var sectorGo=new GameObject("sector QA",typeof(RectTransform),typeof(TrainingDangerCircle));
        var sector=sectorGo.GetComponent<TrainingDangerCircle>();sector.rectTransform.sizeDelta=new Vector2(190,190);
        foreach(var direction in new[]{Vector2.right,Vector2.left,Vector2.up,Vector2.down}){
            sector.SetSector(direction.x,direction.y,100);
            using(var mesh=new UnityEngine.UI.VertexHelper()){
                typeof(TrainingDangerCircle).GetMethod("OnPopulateMesh",BindingFlags.Instance|BindingFlags.NonPublic,null,new[]{typeof(UnityEngine.UI.VertexHelper)},null).Invoke(sector,new object[]{mesh});
                for(int vertex=1;vertex<mesh.currentVertCount;vertex++){
                    var value=new UIVertex();mesh.PopulateUIVertex(ref value,vertex);
                    var delta=(Vector2)value.position-sector.rectTransform.rect.center;
                    Check(vertex<66?Mathf.Abs(delta.magnitude-95)<.01f:delta.magnitude<=95.01f&&delta.magnitude>=89,"sector radius mismatch");
                    Check(Vector2.Angle(delta,new Vector2(direction.x,-direction.y))<=50.01f,"sector direction mismatch");
                }
            }
        }
        sector.color=new Color(1,.05f,.04f,.42f);
        using(var mesh=new VertexHelper()){
            typeof(TrainingDangerCircle).GetMethod("OnPopulateMesh",BindingFlags.Instance|BindingFlags.NonPublic,null,new[]{typeof(VertexHelper)},null).Invoke(sector,new object[]{mesh});
            var fill=new UIVertex();var rim=new UIVertex();mesh.PopulateUIVertex(ref fill,1);mesh.PopulateUIVertex(ref rim,66);
            Check(rim.color.a>fill.color.a,"danger arc contrast missing");
        }
        UnityEngine.Object.DestroyImmediate(sectorGo);Debug.Log("UI05 four-direction sector geometry PASS");
        CheckLocalMapAndJoystick();
        var read=typeof(TrainingPage).GetMethod("ReadJournal",BindingFlags.NonPublic|BindingFlags.Static);
        string valid="{\"server_id\":\"s\",\"role_id\":\"r\",\"tutorial_version\":\"1.0\",\"mutation_id\":\"m\",\"runtime_id\":\"run\",\"kind\":\"checkpoint\"}";
        foreach(var payload in new[]{valid,valid.Replace("checkpoint","finished"),valid.Replace("checkpoint","skipped")}){
            var wrapper="{\"destination\":\"character\",\"payload\":"+"\""+payload.Replace("\"","\\\"")+"\"}";
            var result=read.Invoke(null,new object[]{wrapper,"s","r"});Check((string)result.GetType().GetField("payload").GetValue(result)==payload,"restored payload changed");
        }
        foreach(var payload in new[]{"{", "{}",valid.Replace("checkpoint","invalid"),valid.Replace("run",""),valid.Replace("\"m\"","\"\""),valid.Replace("1.0","2.0"),valid.Replace("\"r\"","\"other\"")}){
            var wrapper="{\"destination\":\"character\",\"payload\":"+"\""+payload.Replace("\"","\\\"")+"\"}";bool rejected=false;
            try{read.Invoke(null,new object[]{wrapper,"s","r"});}catch(TargetInvocationException){rejected=true;}Check(rejected,"invalid journal accepted");
        }
        Debug.Log("UI05 journal validation PASS: valid payload preserved; malformed/scope/version/id/kind rejected");
        TrainingMotionChecks.Run();
        var retry=new TrainingSaveRetry();retry.Begin(100);
        Check(!retry.ShouldQuery(101,false,true,false),"save retry interval");
        Check(retry.ShouldQuery(102,false,true,false),"save retry not scheduled");
        Check(!retry.ShouldQuery(102,true,true,false)&&!retry.ShouldQuery(102,false,false,false)&&!retry.ShouldQuery(102,false,true,true),"save busy/background/auth gate");
        retry.QueryFinished(108);Check(!retry.ShouldQuery(109,false,true,false)&&retry.ShouldQuery(110,false,true,false),"save backoff after slow request");
        Check(retry.Expired(130)&&!retry.ShouldQuery(130,false,true,false),"30 second confirmation boundary");
        retry.Begin(200,40);Check(retry.Expired(200),"old journal lost wait deadline");
        Check(!TrainingSaveRetry.MayResubmit(null)&&!TrainingSaveRetry.MayResubmit("pending")&&!TrainingSaveRetry.MayResubmit("committed")&&TrainingSaveRetry.MayResubmit("not_received"),"unknown save result resubmitted");
        var parse=typeof(TrainingPage).GetMethod("SaveStatus",BindingFlags.NonPublic|BindingFlags.Static);
        Check(parse.Invoke(null,new object[]{"broken response"})==null,"malformed save response");
        Debug.Log("UI05 save recovery policy PASS: polling, busy/background/auth, 30s, restored age, unknown/pending, malformed response");
        string[] names={"welcome","move","interact","role_warning","attack","stone","patrol","final","complete","skip_confirm","save_failed","reconnecting","paused","retry_step","move_male"};
        int[] steps={1,1,2,3,4,4,5,6,6,1,6,2,5,6,1};
        var directory=Path.GetFullPath("../ui05-states");Directory.CreateDirectory(directory);
        var camera=new GameObject("QA Camera",typeof(Camera)).GetComponent<Camera>();camera.orthographic=true;camera.orthographicSize=540;camera.clearFlags=CameraClearFlags.SolidColor;
        var rt=new RenderTexture(1920,1080,24);camera.targetTexture=rt;
        for(int i=0;i<names.Length;i++){
            var root=new GameObject("Canvas",typeof(RectTransform),typeof(Canvas));var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;
            var go=new GameObject("Training",typeof(RectTransform),typeof(TrainingPage));go.transform.SetParent(root.transform,false);var rect=go.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            var page=go.GetComponent<TrainingPage>();Set(page,"font",Resources.Load<Font>("GameUI/PrototypeChinese"));Set(page,"appearance",i==14?"appearance_male_01":"appearance_female_01");Set(page,"canSkip",true);Call(page,"Build");
            var state=new TrainingPage.State{danger_version=1,danger_phase=steps[i]>=5?"telegraph":"idle",danger_radius=steps[i]==5?95:55,danger_degrees=100,danger_aim_x=-1,danger_timer=.8f,training_config=JsonUtility.FromJson<TutorialProgressClient.Config>("{\"rules_version\":\"fd07-v1\",\"motion_version\":2,\"move_speed\":260,\"identity_warning_seconds\":15,\"stone_seconds\":2,\"survival_seconds\":60,\"stage_ids\":[\"G01\",\"G02\",\"G03\"]}"),rules_version="fd07-v1",stage_id=steps[i]<=2?"G01":steps[i]<=5?"G02":"G03",motion_version=2,runtime_id="QA",step=steps[i],phase=i==5?"stone":i==3?"warning":"attack",identity=i==4?"attacker":"defender",health=i==5?2:3,alive=i!=13,x=1100,y=780,enemy_x=1450,enemy_y=730,target_x=1250,target_y=780,timer=i==3?15:i==5?2:i==7||i==13?43:0,task_count=i>=3?1:0,complete=i==8,paused=i==0||i==8||i==9||i==12||i==13,loot=i==5,health_pack=i==5};
            if(i==9)Set(page,"skipConfirm",true);if(i==11){Set(page,"offline",true);Set(page,"busy",true);}
            if(i==10){var type=typeof(TrainingPage).GetNestedType("Journal",BindingFlags.NonPublic);var j=Activator.CreateInstance(type);type.GetField("payload").SetValue(j,"{}");type.GetField("started").SetValue(j,DateTime.UtcNow.Ticks);Set(page,"journal",j);}
            Call(page,"Accept",state);Call(page,"Refresh");
            if(i==10){((TrainingSaveRetry)Get(page,"saveRetry")).Begin(Time.realtimeSinceStartup-31);Set(page,"busy",true);Call(page,"UpdateSaveRecovery");Check((bool)Get(page,"saveWaitShown")&&((string)Get(page,"notice")).Contains("30"),"30 second notice missing during request");Set(page,"busy",false);Call(page,"Refresh");}
            if(i==4){ControlLayoutChecks.Training(page);SettingsRuntime.LeftHanded=true;CaptureExtra(page,camera,rt,directory,"left-hand");SettingsRuntime.LeftHanded=false;Call(page,"ApplyCompact",1f);}
            if(i==6||i==7)CaptureExtra(page,camera,rt,directory,i==6?"patrol-sector":"final-sector");
            if(i==6){
                state.danger_phase="recover";Call(page,"Accept",state);Call(page,"Refresh");
                Check(((Text)Get(page,"callout")).text.Contains("恢复中"),"recovery guide missing");
                CaptureExtra(page,camera,rt,directory,"danger-recovery");
                state.danger_phase="telegraph";
                foreach(string terminal in new[]{"dead","complete","stone"}){
                    state.alive=terminal!="dead";state.complete=terminal=="complete";state.phase=terminal=="stone"?"stone":"attack";
                    Set(page,"state",state);Call(page,"RefreshGroups");Call(page,"DrawWorld");
                    Check(!((RectTransform)Get(page,"danger")).gameObject.activeSelf,"inactive danger lesson still visible: "+terminal);
                    Check(!((Text)Get(page,"callout")).text.Contains("方向已锁定"),"terminal instructions overwritten: "+terminal);
                }
                state.alive=true;state.complete=false;state.phase="attack";Call(page,"Accept",state);Call(page,"Refresh");
                Debug.Log("UI05 danger recovery and terminal precedence PASS");
            }
            if(i==6){state.danger_phase="idle";Call(page,"Accept",state);Call(page,"Refresh");Check(((RectTransform)Get(page,"danger")).gameObject.activeSelf,"idle attack range missing");CaptureExtra(page,camera,rt,directory,"idle-range");state.danger_phase="telegraph";Call(page,"Accept",state);Call(page,"Refresh");}
            var renderedModal=(GameObject)Get(page,"modal");
            if(renderedModal)foreach(var label in renderedModal.GetComponentsInChildren<Text>()){
                if(!label.name.StartsWith("Modal"))continue;
                var baseline=label.GetComponent<BootTextSpacing>();Check(baseline&&baseline.AlignBaseline,"Desktop modal baseline missing");Check(label.fontStyle==FontStyle.Normal,"Synthetic bold in modal");
                var source=((TrainingVisuals)Get(page,"visuals")).Find(names[i],label.name);
                if(source!=null)Check(Mathf.Abs(-label.rectTransform.anchoredPosition.y+baseline.BaselineFromTop-source.baseline)<.01f,"SVG baseline differs");
            }
            if(i==2||i==4||i==5)CheckControls(page,state);Canvas.ForceUpdateCanvases();var safe=go.transform.Find("Safe canvas").GetComponent<RectTransform>();safe.localScale=Vector3.one;safe.anchoredPosition=Vector2.zero;Canvas.ForceUpdateCanvases();camera.Render();
            var previous=RenderTexture.active;RenderTexture.active=rt;var png=new Texture2D(1920,1080,TextureFormat.RGB24,false);png.ReadPixels(new Rect(0,0,1920,1080),0,0);png.Apply();File.WriteAllBytes(Path.Combine(directory,(i+1).ToString("D2")+"-"+names[i]+".png"),png.EncodeToPNG());RenderTexture.active=previous;
            if(i==0||i==2||i>=8&&i<=13){
                Call(page,"ApplyCompact",1f/3);var smallModal=(GameObject)Get(page,"modal");if(smallModal)foreach(var baseline in smallModal.GetComponentsInChildren<BootTextSpacing>())Check(!baseline.AlignBaseline,"Compact inherited desktop baseline");Canvas.ForceUpdateCanvases();
                var small=new RenderTexture(640,360,24);camera.targetTexture=small;safe.localScale=Vector3.one/3;Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=small;
                var shot=new Texture2D(640,360,TextureFormat.RGB24,false);shot.ReadPixels(new Rect(0,0,640,360),0,0);shot.Apply();File.WriteAllBytes(Path.Combine(directory,"compact-"+names[i]+".png"),shot.EncodeToPNG());
                var compact=(RectTransform)Get(page,"compactRoot");foreach(var text in compact.GetComponentsInChildren<Text>())Check(text.fontSize>=16,"compact font too small");
                Check(((RectTransform)((Button)Get(page,"action")).transform).localScale.x*250/3>=44,"compact action too small");
                RenderTexture.active=previous;camera.targetTexture=rt;safe.localScale=Vector3.one;Canvas.ForceUpdateCanvases();small.Release();UnityEngine.Object.DestroyImmediate(shot);
                if(i==8){
                    var texts=page.GetComponentsInChildren<Text>(true);
                    Check(Array.Exists(texts,t=>t.text=="采集后必须提交，提交后还要活到结束。"),"Completion lost submit and survival lesson");
                    Check(Array.Exists(texts,t=>t.text=="训练不发放正式奖励；保存后返回大厅。"),"Completion lost reward isolation message");
                    Check(!Array.Exists(texts,t=>t.text.Contains("匹配功能暂未开放")),"Stale matchmaking message remained");
                }
                if(i==2){
                    float q=390f/1080;Call(page,"ApplyCompact",q);var wide=new RenderTexture(844,390,24);camera.targetTexture=wide;safe.localScale=Vector3.one*q;safe.anchoredPosition=new Vector2((844-1920*q)/2,0);Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=wide;
                    var wideShot=new Texture2D(844,390,TextureFormat.RGB24,false);wideShot.ReadPixels(new Rect(0,0,844,390),0,0);wideShot.Apply();File.WriteAllBytes(Path.Combine(directory,"compact-safe-844.png"),wideShot.EncodeToPNG());
                    Check(safe.anchoredPosition.x>=40,"safe area left margin");RenderTexture.active=previous;camera.targetTexture=rt;safe.localScale=Vector3.one;safe.anchoredPosition=Vector2.zero;Canvas.ForceUpdateCanvases();wide.Release();UnityEngine.Object.DestroyImmediate(wideShot);
                }
                Call(page,"ApplyCompact",1f);Check(((PrototypeJoystick)Get(page,"joystick")).transform.localScale==Vector3.one,"desktop controls not restored");
            }
            if(i==2){
                var accepted=Get(page,"state");
                foreach(var body in new[]{"{", "null", "{}", ""}){
                    Set(page,"offline",false);Call(page,"AcceptBody",body);
                    Check((bool)Get(page,"offline")&&ReferenceEquals(Get(page,"state"),accepted),"invalid response replaced state");
                }
                foreach(var field in new[]{"x","y","enemy_x","enemy_y","target_x","target_y","timer"}){
                    var bad=JsonUtility.FromJson<TrainingPage.State>(JsonUtility.ToJson(accepted));typeof(TrainingPage.State).GetField(field).SetValue(bad,float.NaN);
                    Set(page,"offline",false);Call(page,"Accept",bad);Check((bool)Get(page,"offline")&&ReferenceEquals(Get(page,"state"),accepted),"nonfinite snapshot accepted");
                }
                foreach(var field in new[]{"step","health","seq","input_ack"}){
                    var bad=JsonUtility.FromJson<TrainingPage.State>(JsonUtility.ToJson(accepted));typeof(TrainingPage.State).GetField(field).SetValue(bad,-1);
                    Set(page,"offline",false);Call(page,"Accept",bad);Check((bool)Get(page,"offline")&&ReferenceEquals(Get(page,"state"),accepted),"invalid snapshot range accepted");
                }
                Set(page,"offline",false);Call(page,"AcceptBody",JsonUtility.ToJson(accepted));Check(!(bool)Get(page,"offline"),"valid snapshot rejected");
                accepted=Get(page,"state");
                var unsupported=JsonUtility.FromJson<TrainingPage.State>(JsonUtility.ToJson(accepted));unsupported.training_config=null;
                Call(page,"Accept",unsupported);Check((bool)Get(page,"offline")&&ReferenceEquals(Get(page,"state"),accepted),"missing configuration did not freeze training");Set(page,"offline",false);
                Debug.Log("UI05 malformed snapshot fail-closed PASS");
            }
            if(i==10){
                var j=Get(page,"journal");var jt=j.GetType();
                foreach(var target in new[]{"character","lobby","replay"}){
                    jt.GetField("destination").SetValue(j,target);jt.GetField("payload").SetValue(j,target=="lobby"?"{\"kind\":\"skipped\"}":"{\"kind\":\"finished\"}");
                    Set(page,"busy",true);Set(page,"modalKey","");Call(page,"Refresh");var panel=(GameObject)Get(page,"modal");
                    string expected=target=="character"?"正在保存当前进度":target=="lobby"?"正在记录跳过选择":"正在同步训练结果";
                    Check(panel.transform.Find("ModalTitle").GetComponent<Text>().text==expected,"save waiting title mismatch");
                    foreach(var b in panel.GetComponentsInChildren<Button>())Check(!b.interactable,"saving modal button enabled");
                    CaptureExtra(page,camera,rt,directory,target=="character"?"leave-saving":target=="lobby"?"skip-saving":"saving");
                }
                Set(page,"busy",false);Call(page,"Refresh");Debug.Log("UI05 saving/leave/skip presentation PASS");
            }
            if(i==11){
                foreach(bool waiting in new[]{true,false}){
                    Set(page,"busy",waiting);Call(page,"Refresh");var panel=(GameObject)Get(page,"modal");
                    Check(panel.transform.Find("ModalTitle").GetComponent<Text>().text==(waiting?"正在准备私人训练":"训练暂时无法恢复"),"restore loading/failure title mismatch");
                    if(waiting)foreach(var b in panel.GetComponentsInChildren<Button>())Check(!b.interactable,"loading button enabled");
                    var spinner=panel.transform.Find("RestoreSpinner");Check(spinner!=null&&spinner.gameObject.activeSelf==waiting,"failed request still displays spinner");
                    if(!waiting){int enabledCount=0;foreach(var b in panel.GetComponentsInChildren<Button>())if(b.interactable){enabledCount++;var label=b.GetComponentInChildren<Text>();Check(label!=null&&label.color==Color.white,"recovery button contrast");}Check(enabledCount==2,"failure recovery exits missing");}

                    CaptureExtra(page,camera,rt,directory,waiting?"tutorial-loading":"restore-failed");
                }
                Debug.Log("UI05 loading/restore failure presentation PASS");
            }
            if(i==1){
                foreach(string phase in new[]{"heal","collect","submit"}){
                    state.step=phase=="heal"?4:6;state.phase=phase;state.stage_id=phase=="heal"?"G02":"G03";state.task_count=phase=="submit"?1:0;state.health_pack=phase=="heal";
                    Call(page,"Accept",state);Set(page,"displayedPlayer",new Vector2(state.target_x,state.target_y));Call(page,"Refresh");
                    Check(((Button)Get(page,"action")).interactable,"group interaction disabled: "+phase);
                    Call(page,"QueueAction");Check((string)Get(page,"queued")=="interact","group command: "+phase);Set(page,"queued","");
                    Call(page,"DrawWorld");
                    Check(((RectTransform)Get(page,"goal")).gameObject.activeSelf,"missing stage goal "+phase);
                    Check(((RectTransform)Get(page,"objectName")).gameObject.activeSelf,"missing target label "+phase);
                    Check(((RectTransform)Get(page,"minimapTarget")).gameObject.activeSelf,"missing minimap target "+phase);
                    if(phase=="heal"){var pack=(RectTransform)Get(page,"pack");Check(pack.anchoredPosition==new Vector2(state.target_x-19,-state.target_y+38),"blood pack moved away from authoritative target");}
                    CaptureExtra(page,camera,rt,directory,"group-"+phase);
                }
                foreach(bool submitted in new[]{false,true}){
                    state.step=6;state.stage_id="G03";state.phase="survive";state.submitted=submitted;state.complete=false;Call(page,"Accept",state);Call(page,"Refresh");
                    var body=((Text)Get(page,"callout")).text;Check(body.Contains(submitted?"已经提交":"尚未提交"),"Survival hint contradicted submitted flag");
                    Check(((Text)Get(page,"taskText")).text.Contains(submitted?"已提交":"尚未提交"),"Task hint contradicted submitted flag");
                    CaptureExtra(page,camera,rt,directory,submitted?"submitted-survival":"unsubmitted-fallback");
                }
                state.complete=true;Call(page,"Accept",state);Call(page,"Refresh");Check(((Text)Get(page,"taskText")).text.Contains("已完成"),"Completed objective still asks survival");state.complete=false;state.submitted=false;state.phase="submit";Call(page,"Accept",state);Call(page,"Refresh");
                Call(page,"ToggleMap");Check(Get(page,"mapOverlay")!=null&&(string)Get(page,"queued")=="map","map intent missing");
                Check(!((PrototypeJoystick)Get(page,"joystick")).InputEnabled,"map movement still enabled");
                Call(page,"LayoutTrainingMap");var geometry=(RectTransform)Get(page,"mapGeometry");Check(Mathf.Abs(geometry.rect.width/geometry.rect.height-1.5f)<.001f,"Map stretched world aspect");
                state.x=1200;state.y=800;Call(page,"LayoutTrainingMap");var marker=(RectTransform)Get(page,"mapPlayer");Check(Mathf.Abs(marker.anchoredPosition.x+5-geometry.rect.width/2)<.01f&&Mathf.Abs(marker.anchoredPosition.y-5+geometry.rect.height/2)<.01f,"Map marker not updated from authority");
                CaptureExtra(page,camera,rt,directory,"expanded-map");
                state.submitted=true;Call(page,"LayoutTrainingMap");Check(!((RectTransform)Get(page,"mapTarget")).gameObject.activeSelf,"Submitted map retained old target");state.submitted=false;Call(page,"LayoutTrainingMap");

                Call(page,"ToggleMap");Check((string)Get(page,"queued")=="map","quick close lost map intent");
                state.map_opened=true;state.paused=true;Call(page,"Accept",state);
                Check((string)Get(page,"queued")=="resume","map acknowledgment did not resume after quick close");
                Debug.Log("FD07 heal/collect/submit controls and map race PASS");
            }
            if(i==10){
                var pending=Get(page,"journal");
                Call(page,"OnApplicationFocus",false);Call(page,"OnApplicationPause",false);Check(!(bool)Get(page,"foreground"),"pause(false) cleared focus loss");
                Call(page,"OnApplicationPause",true);Call(page,"OnApplicationFocus",true);Check(!(bool)Get(page,"foreground"),"focus cleared pause");
                Call(page,"FinishSave");Check(ReferenceEquals(pending,Get(page,"journal")),"background receipt cleared journal");
                var open=(System.Collections.IEnumerator)typeof(TrainingPage).GetMethod("OpenRuntime",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(page,null);Check(!open.MoveNext(),"background opened runtime");
                Call(page,"OnApplicationPause",false);Check((bool)Get(page,"foreground"),"foreground never restored");
                Debug.Log("UI05 background receipt and interleaved lifecycle PASS");
            }
            if(i==11){
                var file=Path.Combine(directory,"invalid-journal-test.json");File.WriteAllText(file,"{invalid");Set(page,"journalPath",file);Set(page,"busy",false);
                var init=(System.Collections.IEnumerator)typeof(TrainingPage).GetMethod("Initialize",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(page,null);
                Check(!init.MoveNext()&&(bool)Get(page,"recoveryBlocked")&&Get(page,"journal")==null,"bad journal did not block recovery");
                var open=(System.Collections.IEnumerator)typeof(TrainingPage).GetMethod("OpenRuntime",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(page,null);
                Check(!open.MoveNext()&&!(bool)Get(page,"busy")&&Get(page,"active")==null,"bad journal opened runtime");
                bool found=false;foreach(var b in ((GameObject)Get(page,"modal")).GetComponentsInChildren<Button>()){
                    var label=b.GetComponentInChildren<Text>();if(label!=null&&label.text=="恢复检查点"){found=true;Check(!b.interactable,"bad journal restore button active");}
                }
                Check(found&&File.ReadAllText(file)=="{invalid","bad journal file changed or button missing");File.Delete(file);
                Debug.Log("UI05 invalid journal entry lock PASS");
            }
            foreach(var g in go.GetComponentsInChildren<Graphic>(true))if(!g.GetComponent<CanvasRenderer>())throw new Exception("Missing CanvasRenderer: "+g.name);
            UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(png);
        }
        UnityEngine.Object.DestroyImmediate(camera.gameObject);rt.Release();Debug.Log("UI05 interaction checks and 15-state engine render PASS");
    }
}
