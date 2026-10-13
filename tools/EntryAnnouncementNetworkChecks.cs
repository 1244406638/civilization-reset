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

[InitializeOnLoad] public static class EntryAnnouncementNetworkChecks
{
    static EntryAnnouncementNetworkChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("EntryAnnouncementNetwork",false)){SessionState.SetBool("EntryAnnouncementNetwork",false);new GameObject("Announcement HTTP QA").AddComponent<EntryAnnouncementNetworkRunner>();}};}
    public static void Run(){if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/ui05-visual-check/"))throw new Exception("Isolated project required");EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);SessionState.SetBool("EntryAnnouncementNetwork",true);EditorApplication.isPlaying=true;}
}
public sealed class EntryAnnouncementNetworkRunner:MonoBehaviour
{
    static readonly BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    TcpListener listener;Thread worker;volatile bool stopping;volatile int mode,gets,reads;volatile bool authorized=true;
    EntryAnnouncements controller;PolicyReader reader;
    void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    IEnumerator Start(){var work=Verify();while(true){bool next;try{next=work.MoveNext();}catch(Exception e){Debug.LogError("ANNOUNCEMENT HTTP FAIL "+e);Cleanup();EditorApplication.Exit(1);yield break;}if(!next)break;yield return work.Current;}Cleanup();Debug.Log("ANNOUNCEMENT HTTP PASS: GET, explicit read, duplicate guard, 503 retry, invalid read response, close late response, account switch");EditorApplication.Exit(0);}
    IEnumerator Verify(){
        listener=new TcpListener(IPAddress.Loopback,0);listener.Start();int port=((IPEndPoint)listener.LocalEndpoint).Port;worker=new Thread(Serve){IsBackground=true};worker.Start();
        typeof(ServiceEndpoint).GetField("loaded",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,true);typeof(ServiceEndpoint).GetField("origin",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,"http://127.0.0.1:"+port);
        DevelopmentIdentity.AccountId="announcement-fixture";reader=new PolicyReader(transform,()=>{},()=>{});controller=new EntryAnnouncements(this,reader,()=>true,"返回");
        controller.Open("fixture-not-a-real-token");for(int i=0;i<300&&(bool)typeof(EntryAnnouncements).GetField("busy",Flags).GetValue(controller);i++)yield return null;
        Check(reader.Body.text.Contains("公告正文")&&gets==1&&reads==0,"GET missing or implicitly marked read");
        controller.Action();controller.Action();for(int i=0;i<300&&(bool)typeof(EntryAnnouncements).GetField("busy",Flags).GetValue(controller);i++)yield return null;
        var data=(LobbyView.Announcements)typeof(EntryAnnouncements).GetField("page",Flags).GetValue(controller);Check(reads==1&&data.items[0].read,"Read not confirmed or duplicate POST");
        mode=1;controller.Open("fixture-not-a-real-token");yield return new WaitForSecondsRealtime(.3f);Check(reader.Body.text.Contains("失败"),"503 has no retry feedback");mode=0;controller.Action();yield return new WaitForSecondsRealtime(.3f);Check(reader.Body.text.Contains("公告正文"),"Retry failed");
        mode=2;controller.Action();yield return new WaitForSecondsRealtime(.3f);data=(LobbyView.Announcements)typeof(EntryAnnouncements).GetField("page",Flags).GetValue(controller);Check(!data.items[0].read&&reader.Body.text.Contains("尚未确认"),"Malformed read response accepted");
        mode=3;controller.Open("fixture-not-a-real-token");yield return new WaitForSecondsRealtime(.1f);controller.Close();reader.Close();yield return new WaitForSecondsRealtime(.7f);Check(!reader.Root.gameObject.activeSelf&&!controller.IsOpen,"Late response reopened dialog");
        mode=0;controller.Open("fixture-not-a-real-token");yield return new WaitForSecondsRealtime(.3f);int prior=reads;DevelopmentIdentity.AccountId="different-fixture";controller.Action();yield return new WaitForSecondsRealtime(.1f);Check(reads==prior&&authorized,"Account switch sent old action or auth header missing");
    }
    void Serve(){while(!stopping){try{using(var client=listener.AcceptTcpClient()){client.ReceiveTimeout=2000;var stream=client.GetStream();var input=new StreamReader(stream,Encoding.ASCII,false,1024,true);string line=input.ReadLine()??"",headers="",part;while(!string.IsNullOrEmpty(part=input.ReadLine()))headers+=part+"\n";authorized&=headers.Contains("Bearer fixture-not-a-real-token");bool post=line.StartsWith("POST ");if(post)Interlocked.Increment(ref reads);else Interlocked.Increment(ref gets);int state=mode;if(state==3)Thread.Sleep(500);string body=post?(state==2?"{\"data\":{\"read\":true,\"announcement_id\":\"wrong\",\"version\":1}}":"{\"data\":{\"read\":true,\"announcement_id\":\"a\",\"version\":1}}"):("{\"data\":{\"configured\":true,\"unread_count\":1,\"items\":[{\"announcement_id\":\"a\",\"title\":\"测试公告\",\"body\":\"公告正文\",\"version\":1,\"read\":false}]}}");var bytes=Encoding.UTF8.GetBytes(body);var head=Encoding.ASCII.GetBytes("HTTP/1.1 "+(state==1?"503 Service Unavailable":"200 OK")+"\r\nContent-Type: application/json; charset=utf-8\r\nContent-Length: "+bytes.Length+"\r\nConnection: close\r\n\r\n");stream.Write(head,0,head.Length);stream.Write(bytes,0,bytes.Length);}}catch(Exception){if(stopping)return;}}}
    void Cleanup(){controller?.Close();stopping=true;listener?.Stop();worker?.Join(1000);}
    void OnDestroy(){Cleanup();}
}
