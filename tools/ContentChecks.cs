using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using CivilizationReset.Content;
using CivilizationReset;
using UnityEngine.UI;
using System.Reflection;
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
    void Capture(ProfileSettingsPanel panel){var canvas=panel.GetComponent<Canvas>();var camera=new GameObject("Cache camera",typeof(Camera)).GetComponent<Camera>();camera.orthographic=true;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;var rt=new RenderTexture(Screen.width,Screen.height,24);camera.targetTexture=rt;Canvas.ForceUpdateCanvases();camera.Render();var prior=RenderTexture.active;RenderTexture.active=rt;var png=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);png.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);png.Apply();File.WriteAllBytes(Path.GetFullPath("../settings-cache.png"),png.EncodeToPNG());RenderTexture.active=prior;canvas.renderMode=RenderMode.ScreenSpaceOverlay;camera.targetTexture=null;rt.Release();Destroy(rt);Destroy(png);Destroy(camera.gameObject);}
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
        if(ctx.Request.Url.AbsolutePath=="/card")body=Encoding.UTF8.GetBytes("optional card");
        if(ctx.Request.Url.AbsolutePath=="/video")ctx.Response.StatusCode=500;
        ctx.Response.ContentLength64=body.Length;ctx.Response.OutputStream.Write(body,0,body.Length);ctx.Response.Close();
    }catch{/* aborted request */}});}}
    IEnumerator Suite(){
        root=Path.GetFullPath(Path.Combine(Application.dataPath,"../../fd02-cache-"+Guid.NewGuid().ToString("N")));Directory.CreateDirectory(root);
        Check(ContentCache.CleanRegistered().caches==0,"no cache means no cleanup");
        var settings=new GameObject("Settings QA").AddComponent<ProfileSettingsClient>();settings.enabled=false;
        typeof(ProfileSettingsClient).GetProperty("Sync").SetValue(settings,new ProfileSettingsSync(new System.Collections.Generic.Dictionary<string,object>()));
        ProfileSettingsPanel.Open(this,settings,_=>{});yield return null;
        var panel=FindObjectOfType<ProfileSettingsPanel>();var rows=panel.transform.Find("Settings panel/Viewport/Rows");
        rows.Find("清理资源缓存").GetComponent<Button>().onClick.Invoke();
        Check(rows.Find("Cache status").GetComponent<Text>().text.Contains("没有已接入"),"empty UI honest");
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
        File.WriteAllText(unused,"unused");string staging=c.NewDownloadPath();File.WriteAllText(staging,"pending");
        string foreign=Path.Combine(root,"core/blobs/not-a-hash.bin");File.WriteAllText(foreign,"unknown");
        var lease=c.HoldUse();var same=Cache("core");var second=same.HoldUse();
        Reject(()=>same.CleanUnused(),"same path shared lease");var skipped=ContentCache.CleanRegistered();Check(skipped.caches==1&&skipped.busy==1&&skipped.removed==0&&File.Exists(unused),"skip busy and dedupe root");
        lease.Dispose();lease.Dispose();Reject(()=>same.CleanUnused(),"second lease still protects");second.Dispose();
        rows.Find("清理资源缓存").GetComponent<Button>().onClick.Invoke();
        Check(!File.Exists(unused)&&rows.Find("Cache status").GetComponent<Text>().text.Contains("1 个文件（6 字节）"),"UI actual file count and bytes");
        Check(File.Exists(c.ResolvePinned(pin,"base"))&&File.Exists(staging)&&File.Exists(foreign)&&File.ReadAllText(Path.Combine(root,"account.json"))=="account sentinel"&&settings.Sync.Local.Count==0,"preserve current pin temporary unknown and account");
        var scroller=panel.GetComponentInChildren<ScrollRect>();scroller.verticalNormalizedPosition=0;yield return null;Capture(panel);Destroy(panel.gameObject);Destroy(settings.gameObject);yield return null;
        Check(ContentCache.CleanRegistered().removed==0,"idempotent cleanup");
        c.ReleasePin(pin);c.Activate(newer,"v2","lobby");Check(c.ReadActive().manifest.manifest_version=="v2","atomic replace");File.WriteAllText(c.BlobPath(m.resources[0]),"corrupt");Reject(()=>c.ReadActive(),"cache tamper");Put(c,m.resources[0],bytes);
        File.WriteAllText(Path.Combine(root,"core/pins/broken.json"),"{}");Reject(()=>c.CleanUnused(),"invalid pin blocks cleanup");File.WriteAllText(unused,"unused");Check(ContentCache.CleanRegistered().failed==1&&File.Exists(unused),"corrupt pin reported and retains blobs");
        listener=new HttpListener();listener.Prefixes.Add("http://127.0.0.1:18792/");listener.Start();new Thread(Serve){IsBackground=true}.Start();
        foreach(string scenario in new[]{"good","retry","bad","slow","disable","redirect","invalid-manifest","tampered-manifest"}){
            mode=scenario;requests=0;var cache=Cache(scenario);var go=new GameObject("download "+scenario);var downloader=go.AddComponent<ContentDownloader>();
            manifestJson="{\"request_id\":\"qa\",\"server_time\":\"2026-10-07T00:00:00Z\",\"data\":"+JsonUtility.ToJson(Manifest())+"}";
            if(scenario=="tampered-manifest")manifestJson=manifestJson.Replace("\"content_version\":\"v1\"","\"content_version\":\"tampered\"");
            Check(downloader.BeginRemote("http://127.0.0.1:18792/manifest?version=v1","v1","lobby",trust,cache),"begin "+scenario);Reject(()=>cache.CleanUnused(),"download holds cache "+scenario);Check(!downloader.Begin(Manifest(),"v1","lobby",trust,cache),"single job");
            if(scenario=="slow"){yield return new WaitForSecondsRealtime(.2f);downloader.Cancel();}
            if(scenario=="disable"){yield return new WaitForSecondsRealtime(.2f);go.SetActive(false);}
            float until=Time.realtimeSinceStartup+15;while(downloader.Busy&&Time.realtimeSinceStartup<until)yield return null;
            Check(!downloader.Busy,"bounded job "+scenario);Check(cache.CleanUnused()==0,"lease released on terminal state "+scenario);
            if(scenario=="good"||scenario=="retry"){
                Check(downloader.Current.stage==ContentDownloader.Stage.Ready&&cache.ReadActive()!=null,"download activate "+scenario);
                Check(requests==(scenario=="good"?1:3),"retry count and optional exclusion "+scenario);
                Check(downloader.Current.received==downloader.Current.total,"true complete progress");
            }else Check(cache.ReadActive()==null&&downloader.Current.stage==((scenario=="slow"||scenario=="disable")?ContentDownloader.Stage.Cancelled:ContentDownloader.Stage.Failed),"failure cannot activate");
            if(scenario=="invalid-manifest"||scenario=="tampered-manifest")Check(requests==0,"invalid manifest downloaded no resources");
            if(scenario=="bad"||scenario=="redirect")Check(requests==3,"bounded retries without following redirects");
            Check(Directory.GetFiles(Path.Combine(root,scenario,"staging")).Length==0,"temporary cleanup");
            if(scenario=="slow"||scenario=="disable"){
                mode="good";go.SetActive(true);
                // Reopen the same cache, as after returning to the interrupted startup flow.
                cache=Cache(scenario);
                Check(downloader.BeginRemote("http://127.0.0.1:18792/manifest?version=v1","v1","lobby",trust,cache),"restart interrupted download "+scenario);
                until=Time.realtimeSinceStartup+15;while(downloader.Busy&&Time.realtimeSinceStartup<until)yield return null;
                Check(!downloader.Busy&&downloader.Current.stage==ContentDownloader.Stage.Ready&&cache.ReadActive()!=null,"interrupted flow recovers "+scenario);
                Check(Directory.GetFiles(Path.Combine(root,scenario,"staging")).Length==0,"recovery removes temporary files "+scenario);
            }
            if(scenario=="good"){
                var resource=Manifest().resources[0];File.WriteAllBytes(cache.BlobPath(resource),new byte[bytes.Length]);
                Reject(()=>cache.ReadActive(),"same-size cached group corruption rejected before reuse");
                int before=requests;
                Check(downloader.BeginRemote("http://127.0.0.1:18792/manifest?version=v1","v1","lobby",trust,cache),"repair corrupt cached group");
                until=Time.realtimeSinceStartup+15;while(downloader.Busy&&Time.realtimeSinceStartup<until)yield return null;
                Check(downloader.Current.stage==ContentDownloader.Stage.Ready&&cache.ReadActive()!=null&&cache.Has(resource)&&requests==before+1,"corrupt blob redownloaded and verified once");
            }
            Destroy(go);yield return null;
        }
        mode="good";requests=0;
        var optional=Manifest();var cardBytes=Encoding.UTF8.GetBytes("optional card");
        var card=new ContentResource{resource_id="card",group="codex",url="http://127.0.0.1:18792/card",size_bytes=cardBytes.Length,sha256=ContentCache.Digest(cardBytes),dependencies=new[]{"base"},required=false};
        optional.resources=optional.resources.Concat(new[]{card}).ToArray();Sign(optional);
        Check(ManifestRules.PlanResource(optional,"card").Select(r=>r.resource_id).SequenceEqual(new[]{"base","card"}),"individual dependency plan");
        Reject(()=>ManifestRules.PlanResource(optional,"unknown"),"unknown optional rejected");
        var optionalCache=Cache("optional");var optionalGo=new GameObject("optional download");var optionalDownloader=optionalGo.AddComponent<ContentDownloader>();
        manifestJson="{\"request_id\":\"qa\",\"server_time\":\"2026-10-10T00:00:00Z\",\"data\":"+JsonUtility.ToJson(optional)+"}";
        Check(optionalDownloader.BeginRemoteResource("http://127.0.0.1:18792/manifest?version=v1","v1","card",trust,optionalCache),"remote individual begin");
        float optionalDeadline=Time.realtimeSinceStartup+15;while(optionalDownloader.Busy&&Time.realtimeSinceStartup<optionalDeadline)yield return null;
        Check(optionalDownloader.Current.stage==ContentDownloader.Stage.Ready&&requests==2,"individual downloads only dependency and card");
        optionalCache=Cache("optional");Check(optionalCache.ReadActive().resource_ids.SequenceEqual(new[]{"card"}),"individual-only index survives reopening");
        optionalCache.Activate(optional,"v1","lobby");Check(optionalCache.ReadActive().groups.SequenceEqual(new[]{"lobby"})&&optionalCache.ReadActive().resource_ids.SequenceEqual(new[]{"card"}),"group activation preserves optional selection");
        string optionalPin=optionalCache.PinActive();Check(optionalCache.CleanUnused()==0&&File.Exists(optionalCache.ResolvePinned(optionalPin,"card")),"optional pin and cleanup preservation");
        string savedIndex=File.ReadAllText(Path.Combine(root,"optional/active.json"));requests=0;
        Check(optionalDownloader.BeginResource(optional,"v1","video",trust,optionalCache),"video explicitly requested");
        optionalDeadline=Time.realtimeSinceStartup+15;while(optionalDownloader.Busy&&Time.realtimeSinceStartup<optionalDeadline)yield return null;
        Check(optionalDownloader.Current.stage==ContentDownloader.Stage.Failed&&requests==3,"video bounded failure");
        Check(savedIndex==File.ReadAllText(Path.Combine(root,"optional/active.json"))&&optionalCache.ReadActive().groups.Contains("lobby"),"video failure leaves lobby ready");
        File.WriteAllBytes(optionalCache.BlobPath(card),new byte[cardBytes.Length]);Reject(()=>optionalCache.ReadActive(),"same-size optional tamper detected");Reject(()=>optionalCache.ResolvePinned(optionalPin,"card"),"pinned optional tamper detected");
        Put(optionalCache,card,cardBytes);optionalCache.ReleasePin(optionalPin);Destroy(optionalGo);
    }
}
