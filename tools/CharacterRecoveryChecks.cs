using System;
using System.Collections;
using System.IO;
using System.Reflection;
using CivilizationReset;
using UnityEngine;
using UnityEngine.UI;

public static class CharacterRecoveryChecks
{
    private const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    private static void Require(bool value,string message){if(!value)throw new Exception(message);}
    private static void Set(object page,string name,object value){page.GetType().GetField(name,Flags).SetValue(page,value);}
    private static object Get(object page,string name){return page.GetType().GetField(name,Flags).GetValue(page);}
    private static object Call(object page,string name,params object[] values){return page.GetType().GetMethod(name,Flags).Invoke(page,values);}
    private static CharacterRecovery.Operation Operation()=>new CharacterRecovery.Operation{account="qa-account",server="local-1",kind="create",id="qa-operation",name="恢复测试",appearance="appearance_female_01",contextVersion="local-context-0",started=DateTime.UtcNow.Ticks};
    public static void Run()
    {
        var contextType=typeof(CharacterPage).GetField("context",Flags).FieldType;
        var profileCheck=typeof(CharacterPage).GetMethod("ValidWorldProfile",BindingFlags.NonPublic|BindingFlags.Static);
        foreach(var profile in new[]{"null","{}","{\"player_id\":\"orphan\"}","{\"world_id\":\"development-main\"}","{\"role_id\":\"orphan\"}","{\"revision\":1}"}){
            var empty=JsonUtility.FromJson("{\"profile_version\":1,\"world_id\":\"development-main\",\"roles\":[],\"profile\":"+profile+"}",contextType);
            Require((bool)profileCheck.Invoke(null,new[]{empty})==(profile=="null"||profile=="{}"),"Empty profile/orphan classification mismatch");
        }
        string profileJson="{\"profile_version\":1,\"world_id\":\"development-main\",\"profile\":{\"player_id\":\"p1\",\"world_id\":\"development-main\",\"role_id\":\"r1\",\"revision\":1},\"roles\":[{\"role_id\":\"r1\",\"world_id\":\"development-main\",\"player_id\":\"p1\"}]}";
        Require((bool)profileCheck.Invoke(null,new[]{JsonUtility.FromJson(profileJson,contextType)}),"Valid world profile rejected");
        Require(!(bool)profileCheck.Invoke(null,new[]{JsonUtility.FromJson(profileJson.Replace("\"player_id\":\"p1\"}","\"player_id\":\"other\"}"),contextType)}),"Foreign profile accepted");
        Require(!(bool)profileCheck.Invoke(null,new[]{JsonUtility.FromJson("{\"profile_version\":1,\"world_id\":\"development-main\",\"roles\":[{\"role_id\":\"r1\"}]}",contextType)}),"Missing profile accepted as new role");
        var count=typeof(CharacterPage).GetMethod("NicknameCount",BindingFlags.NonPublic|BindingFlags.Static);
        Require((int)count.Invoke(null,new object[]{"  ＡＢ  "})==2,"Displayed normalized count mismatch");
        Require((int)count.Invoke(null,new object[]{"𠀀文"})==2,"Displayed scalar count mismatch");
        var validate=typeof(CharacterPage).GetMethod("TryNickname",BindingFlags.NonPublic|BindingFlags.Static);
        foreach(var raw in new[]{"  ＡＢ  ","中文","é文","𠀀文",new string('文',10),"١文"}){
            object[] args={raw,null,null};Require((bool)validate.Invoke(null,args),"Valid FD05 nickname rejected");
            if(raw=="  ＡＢ  ")Require((string)args[1]=="AB","NFKC/trim mismatch");
        }
        foreach(var raw in new[]{"","文",new string('文',11),"文 名","文😀","文_名","文\ud800"}){
            object[] args={raw,null,null};Require(!(bool)validate.Invoke(null,args),"Invalid FD05 nickname accepted");
        }
        string folder=Path.GetFullPath("../ui04-recovery");Directory.CreateDirectory(folder);
        string journal=CharacterRecovery.PathFor(folder,"qa-account","local-1");if(File.Exists(journal))File.Delete(journal);
        Require(journal!=CharacterRecovery.PathFor(folder,"other","local-1")&&journal!=CharacterRecovery.PathFor(folder,"qa-account","other"),"Journal scope collision");
        CharacterRecovery.SaveDraft("qa-account","local-1","未提交昵称","appearance_male_01");CharacterRecovery.SaveDraft("qa-account","other","其他服","appearance_female_01");
        Require(CharacterRecovery.GetDraft("qa-account","local-1").Name=="未提交昵称","Draft lost across servers");
        var draft=CharacterRecovery.GetDraft("qa-account","local-1");draft.Name="mutated";Require(CharacterRecovery.GetDraft("qa-account","local-1").Name=="未提交昵称","Draft exposed mutable storage");
        Require(CharacterRecovery.GetDraft("other-account","local-1")==null&&CharacterRecovery.GetDraft("qa-account","local-1")==null,"Draft leaked across accounts");
        Require(CharacterRecovery.ConsumeNavigation("qa-account","local-1","nav")&&!CharacterRecovery.ConsumeNavigation("qa-account","local-1","nav"),"Duplicate navigation accepted");
        CharacterRecovery.Write(journal,Operation());Require(CharacterRecovery.Read(journal,"qa-account","local-1").id=="qa-operation","Journal restore failed");
        bool rejected=false;try{CharacterRecovery.Write(journal,Operation());}catch(IOException){rejected=true;}Require(rejected,"Pending journal overwritten");
        rejected=false;try{CharacterRecovery.Read(journal,"other-account","local-1");}catch(InvalidDataException){rejected=true;}Require(rejected,"Other account journal accepted");
        var valid=File.ReadAllText(journal);Require(!valid.Contains("session_handle")&&!valid.Contains("Bearer"),"Credential persisted");File.WriteAllText(journal,valid.Replace("恢复测试","损坏测试"));
        rejected=false;try{CharacterRecovery.Read(journal,"qa-account","local-1");}catch(InvalidDataException){rejected=true;}Require(rejected,"Corrupt journal accepted");File.Delete(journal);
        var cameraObject=new GameObject("Camera",typeof(Camera));var camera=cameraObject.GetComponent<Camera>();camera.orthographic=true;camera.orthographicSize=540;var target=new RenderTexture(1920,1080,24);camera.targetTexture=target;
        for(int i=0;i<4;i++){
            var canvasObject=new GameObject("Canvas",typeof(RectTransform),typeof(Canvas));var canvas=canvasObject.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;
            var go=new GameObject("UI04",typeof(RectTransform),typeof(BootPage),typeof(CharacterPage));go.transform.SetParent(canvas.transform,false);var rect=go.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            var boot=go.GetComponent<BootPage>();boot.ResourceFolder="UI04";boot.Initialize(Resources.Load<Font>("GameUI/PrototypeChinese"),null);
            var page=go.GetComponent<CharacterPage>();Set(page,"account","qa-account");Set(page,"serverId","local-1");Set(page,"journalPath",journal);page.Prepare();
            var context=JsonUtility.FromJson("{\"context_version\":\"local-context-0\",\"session_handle\":\"qa-only\",\"account_scope\":\"qa-account\",\"recovery_version\":1,\"can_create\":true,\"roles\":[]}",typeof(CharacterPage).GetField("context",Flags).FieldType);Set(page,"context",context);
            var input=(InputField)Get(page,"input");input.text="恢复测试";
            if(i>0){CharacterRecovery.Write(journal,Operation());Set(page,"pending",CharacterRecovery.Read(journal,"qa-account","local-1"));Call(page,"BeginRecovery");Call(page,"Message","原操作结果待确认，请恢复连接后继续查询。");}
            if(i==2){
                var parse=typeof(CharacterPage).GetMethod("ParseResult",BindingFlags.NonPublic|BindingFlags.Static);
                var invalid=parse.Invoke(null,new object[]{"{\"kind\":\"created\"}"});Require(!(bool)Call(page,"ApplyResult",invalid)&&File.Exists(journal),"Invalid result cleared pending journal");
                var result=parse.Invoke(null,new object[]{"{\"kind\":\"created\",\"role\":{\"role_id\":\"qa-role\",\"player_id\":\"player-0123456789abcdef01234567\",\"world_id\":\"development-main\",\"display_name\":\"恢复测试\",\"appearance_id\":\"appearance_female_01\",\"level\":1}}"});
                Require((bool)Call(page,"ApplyResult",result)&&!File.Exists(journal)&&Get(page,"pending")==null,"Committed role not applied");Require(CharacterRecovery.GetDraft("qa-account","local-1")==null,"Successful create retained draft");
            }
            if(i==2){
                context.GetType().GetField("world_id").SetValue(context,"development-main");
                var restoreType=typeof(CharacterPage).GetNestedType("RestoreData",BindingFlags.NonPublic);
                string restored="{\"entry_state\":\"tutorial\",\"profile_revision\":1,\"player_snapshot\":{\"role_id\":\"qa-role\",\"player_id\":\"player-0123456789abcdef01234567\",\"world_id\":\"development-main\",\"display_name\":\"恢复测试\"},\"selected_server\":{\"server_id\":\"local-1\",\"world_id\":\"development-main\"},\"tutorial_state\":{\"state\":\"not_started\",\"checkpoint_id\":\"tutorial_intro\",\"revision\":0}}";
                Require((bool)Call(page,"ValidRestore",JsonUtility.FromJson(restored,restoreType)),"Valid FD06 restore rejected");
                string match=restored.Replace("\"entry_state\":\"tutorial\"","\"entry_state\":\"reconnect\"");
                match=match.Substring(0,match.Length-1)+",\"match_status_available\":true,\"active_match\":{\"ticket_id\":\"11111111-1111-1111-1111-111111111111\",\"actor_id\":\"player-0123456789abcdef01234567\",\"world_id\":\"development-main\",\"status\":\"started\",\"alive\":true}}";
                Require((bool)Call(page,"ValidRestore",JsonUtility.FromJson(match,restoreType)),"Active match restore rejected");
                foreach(var invalidMatch in new[]{match.Replace("\"alive\":true","\"alive\":false"),match.Replace("\"match_status_available\":true","\"match_status_available\":false"),match.Replace("\"actor_id\":\"player-0123456789abcdef01234567\"","\"actor_id\":\"other\"")})Require(!(bool)Call(page,"ValidRestore",JsonUtility.FromJson(invalidMatch,restoreType)),"Unsafe match restore accepted");
                foreach(var invalid in new[]{restored.Replace("local-1","foreign"),restored.Replace("development-main","foreign"),restored.Replace("qa-role","foreign"),restored.Replace("\"entry_state\":\"tutorial\"","\"entry_state\":\"lobby\""),restored.Replace("\"profile_revision\":1","\"profile_revision\":0")})
                    Require(!(bool)Call(page,"ValidRestore",JsonUtility.FromJson(invalid,restoreType)),"Invalid FD06 scope or route accepted");
            }
            if(i==3){Set(page,"recoveryBlocked",true);Call(page,"Message","操作日志无法读取，已停止提交，请保留日志以便恢复。");}
            Call(page,"Render");
            if(i==0){page.Handle("BackToServers");Require(!input.interactable&&go.transform.Find("ModalScrim").GetComponentInChildren<Image>(true).raycastTarget,"Leave confirmation leaks input");page.Handle("leave_confirm_right");Require(input.interactable&&CharacterRecovery.GetDraft("qa-account","local-1").Name=="恢复测试","Closing leave modal lost draft/input");}
            if(i==1){Require(!input.interactable,"Pending operation allows editing");var duplicate=(IEnumerator)Call(page,"CreateRole");Require(!duplicate.MoveNext(),"Pending operation created duplicate request");Set(page,"foreground",false);Require(!((IEnumerator)Call(page,"ResolveOperation",false)).MoveNext(),"Background recovery sent request");int generation=(int)Get(page,"generation");Call(page,"SuspendRequests");Require((int)Get(page,"generation")==generation+1&&File.Exists(journal),"Suspension lost operation or generation");}
            if(i==3)Require(!go.transform.Find("PrimaryAction").GetComponentInChildren<Button>(true).interactable,"Corrupt journal allowed submit");
            page.LayoutForSize(false,1920,1080,Vector2.zero,1);Canvas.ForceUpdateCanvases();camera.Render();var previous=RenderTexture.active;RenderTexture.active=target;var png=new Texture2D(1920,1080,TextureFormat.RGB24,false);png.ReadPixels(new Rect(0,0,1920,1080),0,0);png.Apply();File.WriteAllBytes(Path.Combine(folder,i+".png"),png.EncodeToPNG());RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(png);
            UnityEngine.Object.DestroyImmediate(canvasObject);if(File.Exists(journal))File.Delete(journal);
        }
        camera.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(cameraObject);
        Debug.Log("UI04 recovery checks PASS: FD05 nickname boundaries/Unicode/normalization, journal integrity/scope, drafts, duplicate submission/navigation, lifecycle, result validation, 4 renders");
    }
}
