using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading;
using CivilizationReset;
using UnityEditor;
using UnityEngine;
[InitializeOnLoad] public static class TrainingNetworkChecks {
 static TrainingNetworkChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("TrainingNetworkChecks",false)){SessionState.SetBool("TrainingNetworkChecks",false);new GameObject("Network checks").AddComponent<TrainingNetworkRunner>();}};}
 public static void Run(){if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/"))throw new Exception("Isolated only");var scene=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene,"Assets/TrainingNetworkChecks.unity");SessionState.SetBool("TrainingNetworkChecks",true);EditorApplication.isPlaying=true;}
}
public class TrainingNetworkRunner:MonoBehaviour {
 const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
 sealed class Peer:IDisposable {
  public readonly List<string> bodies=new List<string>();public readonly TcpListener listener=new TcpListener(IPAddress.Loopback,0);public readonly string mode;volatile bool stopped;Thread worker;
  public Peer(string m){mode=m;listener.Start();worker=new Thread(Loop){IsBackground=true};worker.Start();}
  public int Port=>((IPEndPoint)listener.LocalEndpoint).Port;
  void Loop(){try{while(!stopped){using(var c=listener.AcceptTcpClient()){
   c.ReceiveTimeout=3000;var stream=c.GetStream();var reader=new StreamReader(stream,Encoding.UTF8,false,1024,true);string line;int size=0;
   while(!string.IsNullOrEmpty(line=reader.ReadLine()))if(line.StartsWith("Content-Length:",StringComparison.OrdinalIgnoreCase))size=int.Parse(line.Substring(15).Trim());
   var data=new char[size];int read=0;while(read<size){int n=reader.Read(data,read,size-read);if(n<=0)break;read+=n;}
   int count;lock(bodies){bodies.Add(new string(data));count=bodies.Count;}
   if(mode=="timeout"&&count==1){Thread.Sleep(8500);continue;}
   bool drop=mode=="drop"||mode=="background"||(mode=="recover"&&count==1);
   if(drop){c.Client.LingerState=new LingerOption(true,0);continue;}
   int status=mode=="auth"?401:mode=="conflict"?409:200;
   var response=Encoding.ASCII.GetBytes("HTTP/1.1 "+status+" Test\r\nContent-Type: application/json\r\nContent-Length: 2\r\nConnection: close\r\n\r\n{}");stream.Write(response,0,response.Length);
  }}}catch(Exception){if(!stopped)Debug.LogError("Test peer failed");}}
  public int Count{get{lock(bodies)return bodies.Count;}}
  public void Dispose(){stopped=true;listener.Stop();worker.Join(1000);}
 }
 IEnumerator Start(){
  yield return new WaitForSecondsRealtime(1);
  int cases=0;
  if(DesktopTransport.RouteLabel("https://example.com/v1/matches/test-id?ticket=test-value")!="v1/matches")throw new Exception("Trace leaked identifiers");
  foreach(var mode in new[]{"recover","timeout","drop","auth","conflict","open","background"}){
   using(var peer=new Peer(mode=="open"?"drop":mode)){
    typeof(ServiceEndpoint).GetField("loaded",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,true);typeof(ServiceEndpoint).GetField("origin",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,"http://127.0.0.1:"+peer.Port);
    var page=new GameObject("Training request fixture").AddComponent<TrainingPage>();page.enabled=false;typeof(TrainingPage).GetField("foreground",F).SetValue(page,true);
    bool done=false,freezeSeen=false;long code=-1;string received=null;
    var body="{\"runtime_id\":\"fixture\",\"seq\":8,\"command\":\"move\",\"inputs\":[{\"seq\":7,\"x\":1,\"y\":0}]}";
    Action<long,string> callback=(c,b)=>{code=c;received=b;done=true;};
    StartCoroutine((IEnumerator)typeof(TrainingPage).GetMethod("Send",F).Invoke(page,new object[]{mode=="open"?"/training/open":"/training/action",body,callback}));
    float until=Time.realtimeSinceStartup+24;
    while(!done&&Time.realtimeSinceStartup<until){bool recovering=(bool)typeof(TrainingPage).GetField("networkRecovering",F).GetValue(page);freezeSeen|=recovering;if(mode=="background"&&recovering)typeof(TrainingPage).GetField("foreground",F).SetValue(page,false);yield return null;}
    if(!done)throw new Exception(mode+" exceeded bound");int expected=mode=="recover"||mode=="timeout"||mode=="drop"?2:1;if(peer.Count!=expected)throw new Exception(mode+" requests="+peer.Count+" code="+code);
    lock(peer.bodies)foreach(var payload in peer.bodies)if(payload!=body)throw new Exception("Replay changed sequence/body");
    if((mode=="recover"||mode=="timeout")&&(code!=200||received!="{}"||!freezeSeen))throw new Exception("Lost response recovery failed");
    if(mode=="auth"&&code!=401||mode=="conflict"&&code!=409)throw new Exception("Business error swallowed");
    if((bool)typeof(TrainingPage).GetField("networkRecovering",F).GetValue(page))throw new Exception("Recovery remained frozen");
    Destroy(page.gameObject);cases++;Debug.Log("TRAINING NETWORK CASE PASS "+mode);
   }
  }
  TrainingMotionChecks.Run();Debug.Log("TRAINING NETWORK PASS: "+cases+" real socket cases + trace redaction + motion checks");EditorApplication.Exit(0);
 }
}
