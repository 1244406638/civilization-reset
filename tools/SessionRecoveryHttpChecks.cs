using System;
using System.Collections;
using System.Reflection;
using System.Text;
using CivilizationReset;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

[InitializeOnLoad] public static class SessionRecoveryHttpChecks
{
    static SessionRecoveryHttpChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("SessionRecoveryQA",false)){SessionState.SetBool("SessionRecoveryQA",false);new GameObject("Entry recovery QA").AddComponent<SessionRecoveryRunner>();}};}
    public static void Run(){if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/ui05-visual-check/"))throw new Exception("Isolated QA required");PlayerSettings.productName="SessionRecoveryQA"+Guid.NewGuid().ToString("N");SessionState.SetBool("SessionRecoveryQA",true);EditorApplication.isPlaying=true;}
}
public sealed class SessionRecoveryRunner:MonoBehaviour
{
    const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
    string body;long status;int checks;
    [Serializable] sealed class Role{public string role_id,player_id;}
    [Serializable] sealed class Data{public string token,entry_state;public Role role;public Ticket active_match;}
    [Serializable] sealed class Reply{public Data data;public string token;}
    [Serializable] sealed class Ticket{public string ticket_id,match_id;}
    IEnumerator Call(string path,string token,string payload){using(var r=new UnityWebRequest("http://127.0.0.1:18795"+path,"POST")){r.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(payload));r.downloadHandler=new DownloadHandlerBuffer();r.SetRequestHeader("Content-Type","application/json");if(token!=null)r.SetRequestHeader("Authorization","Bearer "+token);r.timeout=5;yield return r.SendWebRequest();status=r.responseCode;body=r.downloadHandler.text;}}
    void Check(bool ok,string label){if(!ok){Debug.LogError("FD06 FAIL: "+label);EditorApplication.Exit(1);throw new Exception(label);}checks++;}
    object Field(object obj,string key)=>obj.GetType().GetField(key,F).GetValue(obj);
    IEnumerator Start()
    {
        Application.runInBackground=true;
        typeof(ServiceEndpoint).GetField("loaded",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,true);
        typeof(ServiceEndpoint).GetField("origin",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,"http://127.0.0.1:18795");
        yield return Call("/dev/login",null,"{\"acknowledge_test_mode\":true,\"policy_version\":\"local-test-v1\"}");Check(status==200,"login");var token=JsonUtility.FromJson<Reply>(body).token;
        yield return Call("/v1/profile/roles",token,"{\"world_id\":\"development-main\",\"display_name\":\"恢复验证\",\"base_avatar_id\":\"appearance_male_01\"}");Check(status==200,"create");var role=JsonUtility.FromJson<Reply>(body).data.role;
        yield return Call("/v1/tutorial/skip",token,"{\"tutorial_version\":\"fd07-v1\"}");Check(status==200,"skip");
        yield return Call("/v1/match/tickets",token,"{\"map_id\":\"M001\",\"content_version\":\"local-bundled-v1\",\"protocol_version\":\"local-test-v0\"}");Check(status==200,"queue");
        string request="{\"server_id\":\"local-1\",\"role_id\":\""+role.role_id+"\",\"client_build\":1,\"manifest_version\":\"local-bundled-v1\",\"protocol_version\":\"local-test-v0\"}";
        yield return Call("/v1/sessions/enter",token,request);Check(status==200,"entry");var entry=JsonUtility.FromJson<Reply>(body).data;Check(entry.entry_state=="reconnect","queue recovery route");
        var previous=new GameObject("QA character",typeof(RectTransform)).AddComponent<CharacterPage>();
        TutorialEntryPage.Open(previous,token,"local-1",role.role_id,"reconnect",entry.active_match.ticket_id);
        RoomPreviewPage page=null;float deadline=Time.realtimeSinceStartup+20;
        while(Time.realtimeSinceStartup<deadline){page=FindObjectOfType<RoomPreviewPage>();if(page&&(bool)Field(page,"connected")&&Field(page,"snapshot")!=null)break;yield return null;}
        Check(page&&(bool)Field(page,"connected"),"actual entry opens room without new queue");
        var ticket=JsonUtility.FromJson<Ticket>(JsonUtility.ToJson(Field(page,"ticket")));Check(ticket.ticket_id==entry.active_match.ticket_id,"same ticket");
        var owner=(TutorialEntryPage)Field(page,"owner");Check(RoomPreviewPage.RecoveryHint(owner.MatchRecoveryScope)==ticket.match_id,"scoped recovery hint saved");
        var map=(RoomMapView)Field(page,"mapView");deadline=Time.realtimeSinceStartup+10;
        while(map.State==null&&Time.realtimeSinceStartup<deadline)yield return null;
        Check(map.State!=null&&map.State.self.actor_id==role.player_id,"original actor restored");
        Destroy(page.gameObject);yield return null;Destroy(owner.gameObject);yield return null;
        yield return Call("/v1/sessions/enter",token,request);entry=JsonUtility.FromJson<Reply>(body).data;Check(status==200&&entry.entry_state=="reconnect","disconnect entry recovery");
        TutorialEntryPage.Open(previous,token,"local-1",role.role_id,"reconnect",entry.active_match.ticket_id);
        deadline=Time.realtimeSinceStartup+15;page=null;
        while(Time.realtimeSinceStartup<deadline){page=FindObjectOfType<RoomPreviewPage>();if(page&&(bool)Field(page,"connected")&&((RoomMapView)Field(page,"mapView")).State!=null)break;yield return null;}
        Check(page&&(bool)Field(page,"connected")&&((RoomMapView)Field(page,"mapView")).State.self.actor_id==role.player_id,"page recreation restores same actor");
        owner=(TutorialEntryPage)Field(page,"owner");Destroy(page.gameObject);yield return null;Destroy(owner.gameObject);yield return null;
        TutorialEntryPage.Open(previous,token,"local-1",role.role_id,"reconnect",Guid.NewGuid().ToString());
        deadline=Time.realtimeSinceStartup+8;page=null;
        while(Time.realtimeSinceStartup<deadline){page=FindObjectOfType<RoomPreviewPage>();if(page&&Field(page,"ticket")!=null)break;yield return null;}
        Check(page&&JsonUtility.ToJson(Field(page,"ticket")).Contains("failed"),"missing original ticket offers terminal return without creating another");
        Debug.Log("FD06 HTTP PASS: "+checks+" checks");EditorApplication.Exit(0);
    }
}
