using System;
using System.Collections;
using System.IO;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using UnityEditor;
using UnityEngine;
using CivilizationReset;
using CivilizationReset.Content;

[InitializeOnLoad] public static class ContentRuntimeChecks {
    static ContentRuntimeChecks(){EditorApplication.playModeStateChanged+=state=>{if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("ContentRuntimeChecks",false)){SessionState.SetBool("ContentRuntimeChecks",false);new GameObject("Content runtime QA").AddComponent<ContentRuntimeRunner>();}};}
    public static void Run(){
        if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/"))throw new Exception("Isolated QA only");
        File.WriteAllText("Assets/Resources/UI06/content_qa.txt","verified lobby");File.WriteAllText("Assets/Resources/WorldArt/content_qa.txt","verified map");AssetDatabase.Refresh();
        Directory.CreateDirectory("../content-runtime-bundles");
        var built=BuildPipeline.BuildAssetBundles("../content-runtime-bundles",new[]{new AssetBundleBuild{assetBundleName="qa_lobby",assetNames=new[]{"Assets/Resources/UI06/content_qa.txt"}},new AssetBundleBuild{assetBundleName="qa_map",assetNames=new[]{"Assets/Resources/WorldArt/content_qa.txt"}}},BuildAssetBundleOptions.ChunkBasedCompression,BuildTarget.StandaloneWindows64);
        if(!built)throw new Exception("QA bundle build failed");SessionState.SetBool("ContentRuntimeChecks",true);EditorApplication.isPlaying=true;
    }
}
public sealed class ContentRuntimeRunner:MonoBehaviour {
    int assertions,downloads;HttpListener listener;string body;byte[] lobby,map;RSA signer;ContentTrust trust;string root;ContentRuntime runtime;
    static BindingFlags fields=BindingFlags.NonPublic|BindingFlags.Instance;
    void Check(bool value,string text){if(!value)throw new Exception(text);assertions++;}
    void Reject(Action action,string text){bool rejected=false;try{action();}catch{rejected=true;}Check(rejected,text);}
    ContentRuntime Create(){var r=new GameObject("Runtime under test").AddComponent<ContentRuntime>();typeof(ContentRuntime).GetProperty("Enabled").SetValue(r,true);typeof(ContentRuntime).GetField("settings",fields).SetValue(r,new ContentRuntime.Settings{enabled=true,trust=trust});typeof(ContentRuntime).GetField("cache",fields).SetValue(r,new ContentCache(root,trust));typeof(ContentRuntime).GetField("downloader",fields).SetValue(r,r.gameObject.AddComponent<ContentDownloader>());return r;}
    ContentManifest Manifest(string version){var m=new ContentManifest{manifest_version=version,content_version=version,rules_version="fd1-baseline-1",protocol_version="local-test-v0",min_client_build=1,signature=new ContentSignature{algorithm="RSA-SHA256-PKCS1",key_id="qa",value="pending"},resources=new[]{new ContentResource{resource_id="qa_lobby",group="lobby",url="http://127.0.0.1:18793/lobby",size_bytes=lobby.Length,sha256=ContentCache.Digest(lobby),dependencies=new string[0],required=true},new ContentResource{resource_id="qa_map",group="map:M001",url="http://127.0.0.1:18793/map",size_bytes=map.Length,sha256=ContentCache.Digest(map),dependencies=new[]{"qa_lobby"},required=true}}};m.signature.value=Convert.ToBase64String(signer.SignData(ManifestRules.Canonical(m),HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1));return m;}
    void Publish(string version){body="{\"request_id\":\"qa\",\"server_time\":\"2026-10-10T00:00:00Z\",\"data\":"+JsonUtility.ToJson(Manifest(version))+"}";}
    void Serve(){while(listener!=null){HttpListenerContext c;try{c=listener.GetContext();}catch{return;}try{byte[] data;if(c.Request.Url.AbsolutePath.StartsWith("/v1/"))data=Encoding.UTF8.GetBytes(body);else{Interlocked.Increment(ref downloads);data=c.Request.Url.AbsolutePath=="/lobby"?lobby:map;}c.Response.ContentLength64=data.Length;c.Response.OutputStream.Write(data,0,data.Length);c.Response.Close();}catch{}}}
    IEnumerator Start(){var run=Suite();Exception failure=null;while(true){bool next;try{next=run.MoveNext();}catch(Exception e){failure=e;break;}if(!next)break;yield return run.Current;}try{listener?.Close();}catch{}listener=null;signer?.Dispose();if(failure!=null)Debug.LogException(failure);else Debug.Log("CONTENT RUNTIME PASS assertions="+assertions);EditorApplication.Exit(failure==null?0:1);}
    IEnumerator Suite(){
        root=Path.GetFullPath("../content-runtime-cache-"+Guid.NewGuid().ToString("N"));lobby=File.ReadAllBytes("../content-runtime-bundles/qa_lobby");map=File.ReadAllBytes("../content-runtime-bundles/qa_map");
        signer=new RSACryptoServiceProvider(2048);var pub=signer.ExportParameters(false);trust=new ContentTrust{client_build=1,rules_version="fd1-baseline-1",protocol_version="local-test-v0",allow_editor_loopback=true,allowed_origins=new[]{"http://127.0.0.1:18793"},keys=new[]{new ContentKey{key_id="qa",modulus=Convert.ToBase64String(pub.Modulus),exponent=Convert.ToBase64String(pub.Exponent)}}};
        typeof(ServiceEndpoint).GetField("loaded",BindingFlags.NonPublic|BindingFlags.Static).SetValue(null,true);typeof(ServiceEndpoint).GetField("origin",BindingFlags.NonPublic|BindingFlags.Static).SetValue(null,"http://127.0.0.1:18793");
        listener=new HttpListener();listener.Prefixes.Add("http://127.0.0.1:18793/");listener.Start();new Thread(Serve){IsBackground=true}.Start();Publish("v1");runtime=Create();
        yield return runtime.Initialize("v1");Check(runtime.Success&&downloads==0,"startup verifies without fetching lobby/map");
        Reject(()=>runtime.Load<TextAsset>("UI06/content_qa"),"no bundled bypass");
        yield return runtime.Prepare("lobby");Check(runtime.Success&&downloads==1,"only lobby downloaded");Check(runtime.Load<TextAsset>("UI06/content_qa").text=="verified lobby","real bundle consumed");
        string scope="content-qa-"+Guid.NewGuid().ToString("N");Check(!runtime.PinMatch(scope),"missing map blocks pin");
        yield return runtime.Prepare("map:M001");Check(runtime.Success&&downloads==2,"map and cached dependency prepared");Check(runtime.Load<TextAsset>("WorldArt/content_qa").text=="verified map","map bundle consumed");Check(runtime.PinMatch(scope),"match pin persisted");
        Publish("v2");yield return runtime.Initialize("v2");Check(runtime.Success&&runtime.ContentVersion=="v1","new release does not change match version");
        Destroy(runtime.gameObject);yield return null;runtime=Create();yield return runtime.Initialize("v2");Check(runtime.Success&&runtime.ContentVersion=="v1","pin survives process host recreation");
        yield return runtime.Prepare("map:M001");Check(runtime.Success&&downloads==2&&runtime.PinMatch(scope),"reconnect uses pinned files without redownload");
        Check(runtime.ReleaseMatch(scope+"-other")&&runtime.HasPinnedMatch,"confirmation for another scope cannot release this match");
        Check(runtime.ReleaseMatch(scope),"confirmed exit releases scoped pin");
        Destroy(runtime.gameObject);yield return null;runtime=Create();yield return runtime.Initialize("v2");Check(runtime.Success&&runtime.ContentVersion=="v2","new session adopts new release");
        var unavailable=Manifest("v3");unavailable.resources[1].sha256=new string('c',64);unavailable.signature.value=Convert.ToBase64String(signer.SignData(ManifestRules.Canonical(unavailable),HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1));
        body="{\"request_id\":\"qa\",\"server_time\":\"2026-10-10T00:00:00Z\",\"data\":"+JsonUtility.ToJson(unavailable)+"}";yield return runtime.Initialize("v3");yield return runtime.Prepare("map:M001");
        Check(runtime.Success&&runtime.UsingFallback&&runtime.ContentVersion=="v1","failed update retains and consumes compatible old group");
        var broken=Manifest("v3");broken.resources[0].sha256=new string('a',64);body="{\"request_id\":\"qa\",\"server_time\":\"2026-10-10T00:00:00Z\",\"data\":"+JsonUtility.ToJson(broken)+"}";yield return runtime.Initialize("v3");Check(!runtime.Success,"invalid signature cannot authorize bootstrap");
        Destroy(runtime.gameObject);
    }
}
