using System;
using System.Collections;
using System.Reflection;
using System.Text;
using CivilizationReset;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

[InitializeOnLoad] public static class AuthHttpChecks
{
    static AuthHttpChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("AuthHttpChecks",false)){SessionState.SetBool("AuthHttpChecks",false);new GameObject("Auth QA").AddComponent<AuthHttpRunner>();}};}
    public static void Run(){if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/ui05-visual-check/"))throw new Exception("Isolated QA required");PlayerSettings.companyName="CivilizationResetQA";PlayerSettings.productName="AuthHttpChecks";SessionState.SetBool("AuthHttpChecks",true);EditorApplication.isPlaying=true;}
    public static void RunSession(){SessionState.SetBool("AuthSessionOnly",true);Run();}
}
public sealed class AuthHttpRunner:MonoBehaviour
{
    const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Instance;
    long status;string body;int checks;string engineError;
    [Serializable] sealed class Context {public string session_handle;public Role[] roles;}
    [Serializable] sealed class Role {public string role_id;}
    [Serializable] sealed class Created {public string kind;public Role role;}
    [Serializable] sealed class WorldProfile {public string player_id,world_id,role_id;}
    [Serializable] sealed class ProfileData {public WorldProfile profile; public Role[] roles;}
    [Serializable] sealed class ProfileReply {public ProfileData data;}
    [Serializable] sealed class Servers {public ServerSelectPage.Reply data;}
    void Check(bool value,string label){if(!value)throw new Exception(label);checks++;}
    IEnumerator Call(string path,string json=null,string token=null,bool resolve=false){using(var r=new UnityWebRequest("http://127.0.0.1:18793"+path,json==null?"GET":"POST")){r.downloadHandler=new DownloadHandlerBuffer();r.timeout=8;r.redirectLimit=0;if(json!=null){r.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));r.SetRequestHeader("Content-Type","application/json");}if(token!=null){if(resolve)DevelopmentSession.Authorize(r,token);else r.SetRequestHeader("Authorization","Bearer "+token);}yield return r.SendWebRequest();status=r.responseCode;body=r.downloadHandler.text;}}
    IEnumerator Start(){Application.logMessageReceived+=Capture;var suite=Suite();while(true){bool next;try{next=suite.MoveNext();}catch(Exception e){Debug.LogError("FD03 AUTH FAIL "+e);EditorApplication.Exit(1);yield break;}if(!next)break;yield return suite.Current;}Check(engineError==null,"Unexpected runtime exception");Debug.Log("FD03 AUTH HTTP PASS assertions="+checks);EditorApplication.Exit(0);}
    void Capture(string message,string stack,LogType type){if(type==LogType.Exception||message.Contains("while activating or deactivating"))engineError=message;}
    GameObject OpenServer(string token){var root=new GameObject("Auth QA canvas",typeof(RectTransform),typeof(Canvas));var previous=new GameObject("Previous",typeof(RectTransform),typeof(BootPage));previous.transform.SetParent(root.transform,false);previous.GetComponent<BootPage>().ResourceFolder="UI02";ServerSelectPage.Open(previous.GetComponent<BootPage>(),token);return root;}
    IEnumerator Suite(){
        typeof(ServiceEndpoint).GetField("loaded",BindingFlags.NonPublic|BindingFlags.Static).SetValue(null,true);typeof(ServiceEndpoint).GetField("origin",BindingFlags.NonPublic|BindingFlags.Static).SetValue(null,"http://127.0.0.1:18793");
        string key=Guid.NewGuid().ToString("N")+Guid.NewGuid().ToString("N");string login="{\"acknowledge_test_mode\":true,\"policy_version\":\"local-test-v1\",\"resume_key\":\""+key+"\"}";
        yield return Call("/dev/login",login);Check(status==200,"real API login");var first=JsonUtility.FromJson<DevelopmentSession.Data>(body);Check(DevelopmentSession.Valid(first),"session contract");DevelopmentSession.Accept(first);
        string restored=null;yield return DevelopmentSession.Restore(value=>restored=value);Check(restored!=null&&restored!=first.token,"existing session verified with rotated access");
        if(SessionState.GetBool("AuthSessionOnly",false)){
            SessionState.SetBool("AuthSessionOnly",false);
            var canvas=new GameObject("Restore QA",typeof(RectTransform),typeof(Canvas));var previous=new GameObject("Previous",typeof(RectTransform),typeof(BootPage));previous.transform.SetParent(canvas.transform,false);
            var boot=previous.GetComponent<BootPage>();boot.ResourceFolder="UI02";boot.Initialize(Resources.Load<Font>("GameUI/PrototypeChinese"),null);boot.ShowLogin();
            float limit=Time.realtimeSinceStartup+12;while(Time.realtimeSinceStartup<limit&&canvas.GetComponentInChildren<ServerSelectPage>()==null)yield return null;
            Check(canvas.GetComponentsInChildren<ServerSelectPage>().Length==1,"login page restores one server route");
            var current=FindObjectOfType<DevelopmentSession>();var value=(DevelopmentSession.Data)typeof(DevelopmentSession).GetField("session",F).GetValue(current);
            Check(value.session_id==first.session_id&&value.account_id==first.account_id,"restore keeps original session and account");
            Destroy(canvas);yield return null;
            yield return Call("/dev/login",login);Check(status==200,"replacement login");
            restored="unexpected";yield return DevelopmentSession.Restore(v=>restored=v);
            Check(restored==null&&!DevelopmentSession.HasSession&&DevelopmentSession.LastError=="SESSION_REPLACED","replaced session cannot restore");
            var replacement=JsonUtility.FromJson<DevelopmentSession.Data>(body);DevelopmentSession.Accept(replacement);
            bool loggedOut=false;yield return DevelopmentSession.Logout(replacement.token,ok=>loggedOut=ok);Check(loggedOut&&!DevelopmentSession.HasSession,"logout clears current session");
            restored="unexpected";yield return DevelopmentSession.Restore(v=>restored=v);Check(restored==null,"logged out session cannot restore");
            yield break;
        }
        yield return Call("/character/context","{\"server_id\":\"local-1\"}",first.token);Check(status==200,"role context");var context=JsonUtility.FromJson<Context>(body);
        yield return Call("/characters","{\"server_id\":\"local-1\",\"session_handle\":\""+context.session_handle+"\",\"mutation_id\":\"auth-qa\",\"appearance_id\":\"appearance_female_01\",\"normalized_name\":\"测"+key.Substring(0,8)+"\"}",first.token);Check(status==200&&JsonUtility.FromJson<Created>(body).kind=="created","create QA role");string role=JsonUtility.FromJson<Created>(body).role.role_id;
        yield return Call("/v1/profile/roles?world_id=development-main",null,first.token);var world=JsonUtility.FromJson<ProfileReply>(body).data;
        Check(status==200&&world.profile!=null&&world.profile.role_id==role&&world.profile.world_id=="development-main"&&world.roles.Length==1,"legacy create produces one world profile");
        yield return Call("/v1/profile/roles/"+role,null,first.token);Check(status==200&&body.Contains(world.profile.player_id),"owned role detail available");
        TutorialProgressClient.Result progress=null;
        yield return TutorialProgressClient.Read(first.token,world.profile.player_id,r=>progress=r);
        Check(progress.Success&&progress.Progress.status=="not_started","FD07 read does not complete old training");
        yield return TutorialProgressClient.Start(first.token,world.profile.player_id,r=>progress=r);
        Check(progress.Success&&progress.Progress.stage_id=="G01"&&progress.Progress.revision==1,"FD07 starts G01");
        Check(TutorialProgressClient.ValidConfig(progress.Progress.training_config),"start supplies training configuration");
        var badConfig=JsonUtility.FromJson<TutorialProgressClient.Config>(JsonUtility.ToJson(progress.Progress.training_config));badConfig.move_speed=999;
        Check(!TutorialProgressClient.ValidConfig(badConfig)&&!TutorialProgressClient.ValidConfig(null),"unsupported or missing configuration rejected");
        var originalProgress=progress.Progress;
        Check(!TutorialProgressClient.Valid(originalProgress,"foreign-player"),"FD07 rejects foreign player response");
        yield return TutorialProgressClient.Complete(first.token,originalProgress,r=>progress=r);
        Check(progress.Success&&progress.Progress.stage_id=="G02","FD07 completes only current stage");
        yield return TutorialProgressClient.Complete(first.token,originalProgress,r=>progress=r);
        Check(!progress.Success&&progress.Error=="REVISION_CONFLICT","FD07 duplicate report does not advance twice");
        yield return TutorialProgressClient.Skip(first.token,world.profile.player_id,r=>progress=r);
        Check(progress.Success&&progress.Progress.status=="skipped","FD07 records skip separately");
        int skippedRevision=progress.Progress.revision;
        yield return TutorialProgressClient.Start(first.token,world.profile.player_id,r=>progress=r);
        Check(progress.Success&&progress.Progress.status=="skipped"&&progress.Progress.revision==skippedRevision,"FD07 restart preserves historical progress");
        var root=OpenServer(first.token);yield return new WaitForSecondsRealtime(.5f);var select=root.GetComponentInChildren<ServerSelectPage>();Check(select&&(bool)typeof(ServerSelectPage).GetField("listReady",F).GetValue(select),"actual server page ready");
        var host=FindObjectOfType<DevelopmentSession>();typeof(DevelopmentSession).GetField("expires",F).SetValue(host,Time.realtimeSinceStartup+30);
        float deadline=Time.realtimeSinceStartup+10;DevelopmentSession.Data renewed=first;
        while(Time.realtimeSinceStartup<deadline){yield return null;renewed=(DevelopmentSession.Data)typeof(DevelopmentSession).GetField("session",F).GetValue(host);if(renewed!=null&&renewed.token!=first.token)break;}
        Check(renewed!=null&&renewed.token!=first.token&&renewed.account_id==first.account_id,"automatic renewal preserves identity");
        using(var probe=UnityWebRequest.Get("http://127.0.0.1:18793/servers")){DevelopmentSession.Authorize(probe,first.token);Check(probe.GetRequestHeader("Authorization")=="Bearer "+renewed.token,"existing page resolves renewed token");}
        yield return Call("/character/context","{\"server_id\":\"local-1\"}",first.token,true);Check(status==200&&JsonUtility.FromJson<Context>(body).roles[0].role_id==role,"role after renewal");
        typeof(DevelopmentSession).GetField("expires",F).SetValue(host,Time.realtimeSinceStartup-1);select.Handle("ListRetry");deadline=Time.realtimeSinceStartup+10;
        while(Time.realtimeSinceStartup<deadline&&(bool)typeof(ServerSelectPage).GetField("busy",F).GetValue(select))yield return null;
        Check((bool)typeof(ServerSelectPage).GetField("listReady",F).GetValue(select)&&DevelopmentSession.LastError==null,"expired local clock waits for refresh before page request");
        yield return Call("/dev/login",login);var second=JsonUtility.FromJson<DevelopmentSession.Data>(body);Check(status==200&&second.account_id==first.account_id,"second device same account");
        select.Handle("ListRetry");deadline=Time.realtimeSinceStartup+10;while(Time.realtimeSinceStartup<deadline&&root.GetComponentInChildren<LoginPage>()==null)yield return null;
        Check(root.GetComponentInChildren<LoginPage>()!=null&&DevelopmentSession.LastError=="SESSION_REPLACED"&&DevelopmentIdentity.AccountId==null,"replaced page routes to login");Destroy(root);yield return null;
        DevelopmentSession.Accept(second);root=OpenServer(second.token);yield return new WaitForSecondsRealtime(.5f);select=root.GetComponentInChildren<ServerSelectPage>();select.Handle("BackToLogin");
        deadline=Time.realtimeSinceStartup+10;while(Time.realtimeSinceStartup<deadline&&root.GetComponentInChildren<LoginPage>()==null)yield return null;
        Check(root.GetComponentInChildren<LoginPage>()!=null,"logout route");yield return Call("/servers",null,second.token);Check(status==401,"server revoked logout");
        yield return Call("/dev/login",login);var third=JsonUtility.FromJson<DevelopmentSession.Data>(body);yield return Call("/character/context","{\"server_id\":\"local-1\"}",third.token);Check(status==200&&JsonUtility.FromJson<Context>(body).roles[0].role_id==role,"logout preserves role");Destroy(root);
        DevelopmentSession.Accept(third);yield return null;
        root=OpenServer(third.token);yield return new WaitForSecondsRealtime(.5f);select=root.GetComponentInChildren<ServerSelectPage>();select.Handle("Tab_recommended");
        Check((bool)typeof(ServerSelectPage).GetMethod("CanEnter",F).Invoke(select,null),"recommended tab permits eligible entry");select.Handle("EnterServer");select.Handle("EnterServer");deadline=Time.realtimeSinceStartup+10;
        while(Time.realtimeSinceStartup<deadline&&root.GetComponentInChildren<CharacterPage>()==null)yield return null;
        Check(root.GetComponentsInChildren<CharacterPage>().Length==1,"real admission routes once to character");
        var character=root.GetComponentInChildren<CharacterPage>();deadline=Time.realtimeSinceStartup+10;
        while(Time.realtimeSinceStartup<deadline&&typeof(CharacterPage).GetField("context",F).GetValue(character)==null)yield return null;
        var profileContext=typeof(CharacterPage).GetField("context",F).GetValue(character);
        Check(profileContext!=null&&(bool)typeof(CharacterPage).GetMethod("ValidWorldProfile",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new[]{profileContext}),"actual page accepts restored world profile");
        var selectedBefore=typeof(CharacterPage).GetField("selected",F).GetValue(character);
        typeof(ServiceEndpoint).GetField("origin",BindingFlags.NonPublic|BindingFlags.Static).SetValue(null,"http://127.0.0.1:18794");
        character.Handle("PrimaryAction");yield return null;deadline=Time.realtimeSinceStartup+10;
        while(Time.realtimeSinceStartup<deadline&&(bool)typeof(CharacterPage).GetField("busy",F).GetValue(character))yield return null;
        Check(root.GetComponentInChildren<TutorialEntryPage>()==null&&object.ReferenceEquals(selectedBefore,typeof(CharacterPage).GetField("selected",F).GetValue(character))&&typeof(CharacterPage).GetField("pending",F).GetValue(character)==null,"FD06 failed read preserves role without creating mutation journal");
        typeof(ServiceEndpoint).GetField("origin",BindingFlags.NonPublic|BindingFlags.Static).SetValue(null,"http://127.0.0.1:18793");
        character.Handle("PrimaryAction");character.Handle("PrimaryAction");deadline=Time.realtimeSinceStartup+10;
        while(Time.realtimeSinceStartup<deadline&&root.GetComponentInChildren<TutorialEntryPage>()==null)yield return null;
        var restoredEntry=root.GetComponentInChildren<TutorialEntryPage>();
        Check(restoredEntry!=null&&root.GetComponentsInChildren<TutorialEntryPage>().Length==1,"FD06 repeated click opens only one restored page");
        Check((string)typeof(TutorialEntryPage).GetField("destination",F).GetValue(restoredEntry)=="lobby","FD06 skipped FD07 restores lobby");
        yield return Call("/tutorial/skip","{\"server_id\":\"local-1\",\"role_id\":\""+role+"\",\"mutation_id\":\"entry-qa-skip\",\"expected_revision\":0}",third.token);
        Check(status==200,"server acknowledges tutorial skip");deadline=Time.realtimeSinceStartup+10;
        while(Time.realtimeSinceStartup<deadline&&(bool)typeof(TutorialEntryPage).GetField("busy",F).GetValue(restoredEntry))yield return null;
        typeof(TutorialEntryPage).GetMethod("Back",F).Invoke(restoredEntry,null);yield return null;
        deadline=Time.realtimeSinceStartup+10;
        while(Time.realtimeSinceStartup<deadline&&(bool)typeof(CharacterPage).GetField("busy",F).GetValue(character))yield return null;
        character.Handle("PrimaryAction");deadline=Time.realtimeSinceStartup+10;
        while(Time.realtimeSinceStartup<deadline&&root.GetComponentInChildren<TutorialEntryPage>()==null)yield return null;
        restoredEntry=root.GetComponentInChildren<TutorialEntryPage>();
        Check(restoredEntry!=null&&(string)typeof(TutorialEntryPage).GetField("destination",F).GetValue(restoredEntry)=="lobby","FD06 reentry uses current server progress and restores lobby");

        deadline=Time.realtimeSinceStartup+10;
        while(Time.realtimeSinceStartup<deadline&&(bool)typeof(TutorialEntryPage).GetField("busy",F).GetValue(restoredEntry))yield return null;
        yield return Call("/v1/lobby",null,third.token);
        Check(status==200&&body.Contains("MATCH_SERVICE_UNAVAILABLE")&&body.Contains("wallet_available"),"FD08 actual aggregate exposes unavailable dependencies");
        var parser=typeof(TutorialEntryPage).GetMethod("ParseAggregate",BindingFlags.Static|BindingFlags.NonPublic);
        Check(parser.Invoke(null,new object[]{body,"local-1",role})!=null,"FD08 current aggregate accepted");
        Check(parser.Invoke(null,new object[]{body,"foreign",role})==null&&parser.Invoke(null,new object[]{body,"local-1","foreign"})==null,"FD08 wrong server or role rejected");
        Check(parser.Invoke(null,new object[]{"{}","local-1",role})==null,"FD08 missing aggregate rejected");
        var settingsView=(LobbyView)typeof(TutorialEntryPage).GetField("lobbyView",F).GetValue(restoredEntry);
        settingsView.Handle("SettingsRequested");
        var settingsModal=FindObjectOfType<ProfileSettingsPanel>();
        Check(settingsModal!=null,"settings opens responsive panel");
        settingsModal.transform.Find("Settings panel/再次训练").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
        var training=root.GetComponentInChildren<TrainingPage>();deadline=Time.realtimeSinceStartup+10;
        while(Time.realtimeSinceStartup<deadline&&typeof(TrainingPage).GetField("state",F).GetValue(training)==null)yield return null;
        var trainingState=(TrainingPage.State)typeof(TrainingPage).GetField("state",F).GetValue(training);
        Check(trainingState!=null&&trainingState.rules_version=="fd07-v1"&&trainingState.stage_id=="G01","actual training opens FD07 replay");
        Check(TutorialProgressClient.ValidConfig(trainingState.training_config),"actual training uses supported server configuration");
        typeof(TrainingPage).GetMethod("ModalAction",F).Invoke(training,new object[]{"BeginRequested"});deadline=Time.realtimeSinceStartup+10;
        while(Time.realtimeSinceStartup<deadline&&((TrainingPage.State)typeof(TrainingPage).GetField("state",F).GetValue(training)).paused)yield return null;
        Check(!((TrainingPage.State)typeof(TrainingPage).GetField("state",F).GetValue(training)).paused,"actual training resumes");
        typeof(TrainingPage).GetMethod("ToggleMap",F).Invoke(training,null);deadline=Time.realtimeSinceStartup+10;
        while(Time.realtimeSinceStartup<deadline&&!((TrainingPage.State)typeof(TrainingPage).GetField("state",F).GetValue(training)).map_opened)yield return null;
        trainingState=(TrainingPage.State)typeof(TrainingPage).GetField("state",F).GetValue(training);
        Check(trainingState.map_opened&&trainingState.paused,"map request credited and paused by server");
        typeof(TrainingPage).GetMethod("ToggleMap",F).Invoke(training,null);deadline=Time.realtimeSinceStartup+10;
        while(Time.realtimeSinceStartup<deadline&&((TrainingPage.State)typeof(TrainingPage).GetField("state",F).GetValue(training)).paused)yield return null;
        Check(!((TrainingPage.State)typeof(TrainingPage).GetField("state",F).GetValue(training)).paused,"closing map resumes actual runtime");
        deadline=Time.realtimeSinceStartup+10;
        while(Time.realtimeSinceStartup<deadline&&(bool)typeof(TrainingPage).GetField("busy",F).GetValue(training))yield return null;
        typeof(TrainingPage).GetMethod("ModalAction",F).Invoke(training,new object[]{"LeaveRequested"});deadline=Time.realtimeSinceStartup+10;
        while(Time.realtimeSinceStartup<deadline&&training!=null)yield return null;
        Check(training==null&&restoredEntry.gameObject.activeSelf,"saved checkpoint returns to lobby");

        yield return Call("/v1/servers",null,third.token);var directory=JsonUtility.FromJson<Servers>(body).data;Check(status==200&&directory.last_server_id=="local-1"&&directory.last_world_id=="development-main","real admission persists recent server");Destroy(root);yield return null;
        typeof(ServiceEndpoint).GetField("origin",BindingFlags.NonPublic|BindingFlags.Static).SetValue(null,"http://127.0.0.1:18794");
        bool logoutSucceeded=true;yield return DevelopmentSession.Logout(third.token,ok=>logoutSucceeded=ok);Check(!logoutSucceeded&&DevelopmentIdentity.AccountId==third.account_id,"logout network failure does not claim server revocation");
        host=FindObjectOfType<DevelopmentSession>();typeof(DevelopmentSession).GetField("expires",F).SetValue(host,Time.realtimeSinceStartup+30);
        deadline=Time.realtimeSinceStartup+10;while(Time.realtimeSinceStartup<deadline&&DevelopmentSession.LastError==null)yield return null;Check(DevelopmentSession.LastError=="AUTH_EXPIRED"&&DevelopmentIdentity.AccountId==null,"refresh transport failure stops identity");
    }
}
