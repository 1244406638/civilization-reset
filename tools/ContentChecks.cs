using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using CivilizationReset.Content;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class ContentChecks
{
    static ContentChecks(){EditorApplication.playModeStateChanged+=state=>{if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("ContentChecks",false)){SessionState.SetBool("ContentChecks",false);new GameObject("Content QA").AddComponent<ContentChecksRunner>();}};}
    public static void Run(){if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/ui05-visual-check/"))throw new Exception("Isolated project required");SessionState.SetBool("ContentChecks",true);EditorApplication.isPlaying=true;}
}
public sealed class ContentChecksRunner:MonoBehaviour
{
    readonly byte[] bytes=Encoding.UTF8.GetBytes("FD02 QA bytes; not a game resource");
    RSA signer;ContentTrust trust;HttpListener listener;string root;int assertions,requests;volatile string mode;string manifestJson;
    void Check(bool value,string label){if(!value)throw new Exception(label);assertions++;}
    void Reject(Action action,string label){bool failed=false;try{action();}catch(Exception){failed=true;}Check(failed,label);}
    ContentManifest Manifest(string version="v1"){
        var m=new ContentManifest{manifest_version=version,content_version=version,rules_version="fd1-baseline-1",protocol_version="local-test-v0",min_client_build=1,signature=new ContentSignature{algorithm="RSA-SHA256-PKCS1",key_id="qa",value="pending"},resources=new[]{new ContentResource{resource_id="base",group="base",url="http://127.0.0.1:18792/base",size_bytes=bytes.Length,sha256=ContentCache.Digest(bytes),dependencies=new string[0],required=false},new ContentResource{resource_id="lobby",group="lobby",url="http://127.0.0.1:18792/lobby",size_bytes=bytes.Length,sha256=ContentCache.Digest(bytes),dependencies=new[]{"base"},required=true},new ContentResource{resource_id="video",group="lobby",url="http://127.0.0.1:18792/video",size_bytes=1,sha256=new string('a',64),dependencies=new string[0],required=false}}};Sign(m);return m;
    }
    void Sign(ContentManifest m){m.signature.value=Convert.ToBase64String(signer.SignData(ManifestRules.Canonical(m),HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1));}
    ContentCache Cache(string name)=>new ContentCache(Path.Combine(root,name),trust);
    void Put(ContentCache c,ContentResource r,byte[] body){string temp=c.NewDownloadPath();File.WriteAllBytes(temp,body);c.Install(temp,r);}
    IEnumerator Start(){var suite=Suite();while(true){bool next;try{next=suite.MoveNext();}catch(Exception e){Debug.LogError("FD02 FAIL "+e);Cleanup();EditorApplication.Exit(1);yield break;}if(!next)break;yield return suite.Current;}Debug.Log("FD02 PASS assertions="+assertions);Cleanup();EditorApplication.Exit(0);}
    void Cleanup(){if(listener!=null){listener.Close();listener=null;}if(signer!=null)signer.Dispose();/* QA files retained under .artifacts for inspection. */}
    void Serve(){while(listener!=null){HttpListenerContext ctx;try{ctx=listener.GetContext();}catch{return;}ThreadPool.QueueUserWorkItem(_=>{try{
        string captured=mode;
        if(ctx.Request.Url.AbsolutePath=="/manifest"){
            byte[] json=Encoding.UTF8.GetBytes(captured=="invalid-manifest"?"{}":manifestJson);
            ctx.Response.ContentLength64=json.Length;ctx.Response.OutputStream.Write(json,0,json.Length);ctx.Response.Close();return;
        }
        int count=Interlocked.Increment(ref requests);
        if(captured=="redirect"){ctx.Response.StatusCode=302;ctx.Response.RedirectLocation="http://127.0.0.1:18792/base";ctx.Response.Close();return;}
        if(captured=="slow"||captured=="disable")Thread.Sleep(1500);
        byte[] body=(captured=="bad"||captured=="retry"&&count<3)?new byte[bytes.Length]:bytes;
        if(ctx.Request.Url.AbsolutePath=="/video")ctx.Response.StatusCode=500;
        ctx.Response.ContentLength64=body.Length;ctx.Response.OutputStream.Write(body,0,body.Length);ctx.Response.Close();
    }catch{/* aborted request */}});}}
    IEnumerator Suite(){
        root=Path.GetFullPath(Path.Combine(Application.dataPath,"../../fd02-cache-"+Guid.NewGuid().ToString("N")));Directory.CreateDirectory(root);
        signer=new RSACryptoServiceProvider(2048);var pub=signer.ExportParameters(false);
        trust=new ContentTrust{client_build=1,rules_version="fd1-baseline-1",protocol_version="local-test-v0",allow_editor_loopback=true,allowed_origins=new[]{"http://127.0.0.1:18792"},keys=new[]{new ContentKey{key_id="qa",modulus=Convert.ToBase64String(pub.Modulus),exponent=Convert.ToBase64String(pub.Exponent)}}};
        var m=Manifest();trust.Verify(m,"v1");Check(ManifestRules.Plan(m,"lobby").Select(r=>r.resource_id).SequenceEqual(new[]{"base","lobby"}),"required dependency plan");
        Reject(()=>trust.Verify(m,"v2"),"version mismatch");m.content_version="tampered";Reject(()=>trust.Verify(m,"v1"),"signature tamper");m=Manifest();m.signature.key_id="unknown";Reject(()=>trust.Verify(m,"v1"),"unknown key");
        m=Manifest();m.resources[0].url="https://untrusted.invalid/a";Sign(m);Reject(()=>trust.Verify(m,"v1"),"untrusted origin");
        m=Manifest();m.resources[0].dependencies=new[]{"lobby"};Reject(()=>ManifestRules.Validate(m),"cycle");m.resources[0].dependencies=new[]{"missing"};Reject(()=>ManifestRules.Validate(m),"missing dependency");
        m=Manifest();m.resources[1].resource_id="base";Reject(()=>ManifestRules.Validate(m),"duplicate ID");m=Manifest();m.min_client_build=2;Sign(m);Reject(()=>trust.Verify(m,"v1"),"client build");
        Check(!trust.Allows("http://127.0.0.1:18792/a/../b")&&!trust.Allows("http://127.0.0.1:18792/%2e%2e/b")&&!trust.Allows("http://user@127.0.0.1:18792/x"),"URL safety");
        m=Manifest();var c=Cache("core");Reject(()=>c.Activate(m,"v1","lobby"),"incomplete activation");Check(c.ReadActive()==null,"no partial index");
        Reject(()=>Put(c,m.resources[0],new byte[bytes.Length]),"hash mismatch");Put(c,m.resources[0],bytes);c.Activate(m,"v1","lobby");Check(c.ReadActive().manifest.manifest_version=="v1","activate complete");
        string pin=c.PinActive();c=Cache("core");Check(File.Exists(c.ResolvePinned(pin,"lobby")),"durable pin");var newer=Manifest("v2");Reject(()=>c.Activate(newer,"v2","lobby"),"pinned switch");Check(c.ReadActive().manifest.manifest_version=="v1","retain previous");
        File.WriteAllText(Path.Combine(root,"account.json"),"account sentinel");string unused=Path.Combine(root,"core/blobs/"+new string('b',64)+".bin");File.WriteAllText(unused,"unused");Check(c.CleanUnused()==1&&File.Exists(c.ResolvePinned(pin,"base"))&&File.ReadAllText(Path.Combine(root,"account.json"))=="account sentinel","clean scope");
        c.ReleasePin(pin);c.Activate(newer,"v2","lobby");Check(c.ReadActive().manifest.manifest_version=="v2","atomic replace");File.WriteAllText(c.BlobPath(m.resources[0]),"corrupt");Reject(()=>c.ReadActive(),"cache tamper");Put(c,m.resources[0],bytes);
        File.WriteAllText(Path.Combine(root,"core/pins/broken.json"),"{}");Reject(()=>c.CleanUnused(),"invalid pin blocks cleanup");
        listener=new HttpListener();listener.Prefixes.Add("http://127.0.0.1:18792/");listener.Start();new Thread(Serve){IsBackground=true}.Start();
        foreach(string scenario in new[]{"good","retry","bad","slow","disable","redirect","invalid-manifest","tampered-manifest"}){
            mode=scenario;requests=0;var cache=Cache(scenario);var go=new GameObject("download "+scenario);var downloader=go.AddComponent<ContentDownloader>();
            manifestJson="{\"request_id\":\"qa\",\"server_time\":\"2026-10-07T00:00:00Z\",\"data\":"+JsonUtility.ToJson(Manifest())+"}";
            if(scenario=="tampered-manifest")manifestJson=manifestJson.Replace("\"content_version\":\"v1\"","\"content_version\":\"tampered\"");
            Check(downloader.BeginRemote("http://127.0.0.1:18792/manifest?version=v1","v1","lobby",trust,cache),"begin "+scenario);Check(!downloader.Begin(Manifest(),"v1","lobby",trust,cache),"single job");
            if(scenario=="slow"){yield return new WaitForSecondsRealtime(.2f);downloader.Cancel();}
            if(scenario=="disable"){yield return new WaitForSecondsRealtime(.2f);go.SetActive(false);}
            float until=Time.realtimeSinceStartup+15;while(downloader.Busy&&Time.realtimeSinceStartup<until)yield return null;
            Check(!downloader.Busy,"bounded job "+scenario);
            if(scenario=="good"||scenario=="retry"){
                Check(downloader.Current.stage==ContentDownloader.Stage.Ready&&cache.ReadActive()!=null,"download activate "+scenario);
                Check(requests==(scenario=="good"?1:3),"retry count and optional exclusion "+scenario);
                Check(downloader.Current.received==downloader.Current.total,"true complete progress");
            }else Check(cache.ReadActive()==null&&downloader.Current.stage==((scenario=="slow"||scenario=="disable")?ContentDownloader.Stage.Cancelled:ContentDownloader.Stage.Failed),"failure cannot activate");
            if(scenario=="invalid-manifest"||scenario=="tampered-manifest")Check(requests==0,"invalid manifest downloaded no resources");
            if(scenario=="bad"||scenario=="redirect")Check(requests==3,"bounded retries without following redirects");
            Check(Directory.GetFiles(Path.Combine(root,scenario,"staging")).Length==0,"temporary cleanup");Destroy(go);yield return null;
        }
    }
}
