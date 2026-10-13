using System;
using System.Collections;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading;
using CivilizationReset;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad] public static class FormalCharacterNetworkChecks
{
    static FormalCharacterNetworkChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("FormalCharacterNetwork",false)){SessionState.SetBool("FormalCharacterNetwork",false);new GameObject("Formal character HTTP QA").AddComponent<FormalCharacterNetworkRunner>();}};}
    public static void Run(){if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/ui05-visual-check/"))throw new Exception("Isolated project required");EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);SessionState.SetBool("FormalCharacterNetwork",true);EditorApplication.isPlaying=true;}
}
public sealed class FormalCharacterNetworkRunner:MonoBehaviour
{
    static readonly BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    TcpListener listener;Thread worker;volatile bool stopping;volatile int mode,gets,creates;volatile bool authorized=true,pathsValid=true,created;

    CharacterPage page;GameObject root;
    object Get(string field)=>typeof(CharacterPage).GetField(field,Flags).GetValue(page);
    void Set(string field,object value)=>typeof(CharacterPage).GetField(field,Flags).SetValue(page,value);
    IEnumerator RunPage(string method)=> (IEnumerator)typeof(CharacterPage).GetMethod(method,Flags).Invoke(page,null);
    void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    IEnumerator Start(){var work=Verify();while(true){bool next;try{next=work.MoveNext();}catch(Exception e){Debug.LogError("FORMAL CHARACTER HTTP FAIL "+e);Cleanup();EditorApplication.Exit(1);yield break;}if(!next)break;yield return work.Current;}Cleanup();Debug.Log("FORMAL CHARACTER HTTP PASS: empty world, unknown create response reconciliation, duplicate guard, existing role, read failure preserves role, authorized scoped requests");EditorApplication.Exit(0);}
    IEnumerator Verify(){
        listener=new TcpListener(IPAddress.Loopback,0);listener.Start();int port=((IPEndPoint)listener.LocalEndpoint).Port;worker=new Thread(Serve){IsBackground=true};worker.Start();
        typeof(ServiceEndpoint).GetField("loaded",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,true);typeof(ServiceEndpoint).GetField("origin",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,"http://127.0.0.1:"+port);
        root=new GameObject("Canvas",typeof(RectTransform),typeof(Canvas));var child=new GameObject("Character",typeof(RectTransform),typeof(BootPage),typeof(CharacterPage));child.transform.SetParent(root.transform,false);
        var boot=child.GetComponent<BootPage>();boot.ResourceFolder="UI04";boot.Initialize(Resources.Load<Font>("GameUI/PrototypeChinese"),null);page=child.GetComponent<CharacterPage>();
        Set("formal",true);Set("formalWorld","world-main");Set("account","fixture-account");Set("serverId","formal-1");Set("token","fixture-token");page.Prepare();
        yield return StartCoroutine(RunPage("LoadContext"));Check(Get("context")!=null&&Get("selected")==null&&gets==1,"First role not creatable");
        var input=(UnityEngine.UI.InputField)Get("input");input.text="角色测试";mode=1;
        page.Handle("PrimaryAction");page.Handle("PrimaryAction");
        for(int i=0;i<600&&(bool)Get("busy");i++)yield return null;
        Check(!(bool)Get("busy")&&Get("selected")!=null&&creates==1&&gets==2,"Unknown create result or duplicate not reconciled");
        mode=0;yield return StartCoroutine(RunPage("LoadContext"));Check(Get("selected")!=null&&creates==1,"Existing role lost");
        mode=2;yield return StartCoroutine(RunPage("LoadContext"));Check(Get("context")==null&&Get("selected")!=null,"Read failure overwrote role");
        Check(authorized&&pathsValid,"Wrong token or legacy endpoint used");
        UnityEngine.Object.Destroy(root);
    }
    void Serve(){while(!stopping){try{using(var client=listener.AcceptTcpClient()){
        client.ReceiveTimeout=2000;var stream=client.GetStream();var input=new StreamReader(stream,Encoding.UTF8,false,1024,true);string line=input.ReadLine()??"",part;int length=0;bool auth=false;
        while(!string.IsNullOrEmpty(part=input.ReadLine())){if(part.StartsWith("Content-Length:",StringComparison.OrdinalIgnoreCase))int.TryParse(part.Substring(15).Trim(),out length);if(part.Equals("Authorization: Bearer fixture-token",StringComparison.OrdinalIgnoreCase))auth=true;}
        authorized&=auth;bool post=line.StartsWith("POST ");pathsValid&=post?line.StartsWith("POST /v1/profile/roles HTTP/"):line.StartsWith("GET /v1/profile/roles?world_id=world-main HTTP/");
        // Deliberately close the POST connection to simulate an unknown committed result.
        if(post){Interlocked.Increment(ref creates);created=true;}else Interlocked.Increment(ref gets);
        int state=mode;if(post&&state==1)continue;
        string role="{\"role_id\":\"r1\",\"player_id\":\"p1\",\"world_id\":\"world-main\",\"display_name\":\"角色测试\",\"base_avatar_id\":\"appearance_female_01\"}";
        string profile="{\"role_id\":\"r1\",\"player_id\":\"p1\",\"world_id\":\"world-main\",\"revision\":1}";
        string body=state==2?"{\"code\":\"PROFILE_UNAVAILABLE\"}":"{\"data\":{\"world_id\":\"world-main\",\"profile\":"+(created?profile:"null")+",\"roles\":"+(created?"["+role+"]":"[]")+"}}";
        byte[] data=Encoding.UTF8.GetBytes(body),header=Encoding.ASCII.GetBytes("HTTP/1.1 "+(state==2?"503 Unavailable":"200 OK")+"\r\nContent-Type: application/json\r\nContent-Length: "+data.Length+"\r\nConnection: close\r\n\r\n");stream.Write(header,0,header.Length);stream.Write(data,0,data.Length);
    }}catch{if(stopping)return;}}}
    void Cleanup(){stopping=true;listener?.Stop();if(worker!=null)worker.Join(1500);}
    void OnDestroy(){Cleanup();}
}
