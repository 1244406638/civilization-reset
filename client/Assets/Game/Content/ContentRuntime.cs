using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Networking;

namespace CivilizationReset.Content
{
    // Trusted configuration is packaged with the executable, never supplied by a manifest.
    public sealed class ContentRuntime : MonoBehaviour
    {
        [Serializable] public sealed class Binding {public string kind,key,resource_id,asset_key,format;}
        [Serializable] public sealed class Settings { public bool enabled; public ContentTrust trust; public Binding[] bindings; }
        [Serializable] sealed class Envelope { public string request_id,server_time; public ContentManifest data; }
        [Serializable] sealed class MatchPin { public string scope,pin; public bool released; }
        static ContentRuntime instance;
        public static ContentRuntime Instance { get { if(!instance){var go=new GameObject("Verified content runtime");DontDestroyOnLoad(go);instance=go.AddComponent<ContentRuntime>();instance.Configure();}return instance;} }
        public bool Enabled {get;private set;}
        public bool Success {get;private set;}
        public bool UsingFallback {get;private set;}
        public string Error {get;private set;}
        public string ContentVersion=>manifest==null?"local-bundled-v1":manifest.content_version;
        public bool HasPinnedMatch {get {try{return Enabled&&cache!=null&&cache.ReadPinnedManifest()!=null;}catch{return true;}}}
        public string ManifestVersion=>manifest==null?"local-bundled-v1":manifest.manifest_version;
        public ContentDownloader.Progress Progress=>downloader?downloader.Current:default(ContentDownloader.Progress);
        Settings settings;ContentCache cache;ContentManifest manifest;ContentDownloader downloader;bool busy;
        readonly Dictionary<string,AssetBundle> bundles=new Dictionary<string,AssetBundle>();
        readonly Dictionary<string,List<Tuple<AssetBundle,string>>> assets=new Dictionary<string,List<Tuple<AssetBundle,string>>>(StringComparer.OrdinalIgnoreCase);
        string pinPath,pinId;
        readonly HashSet<string> loadedGroups=new HashSet<string>();
        public bool GroupLoaded(string group)=>!Enabled||loadedGroups.Contains(group);
        public Binding FindBinding(string kind,string key){if(!Enabled||settings?.bindings==null)return null;var found=settings.bindings.Where(x=>x!=null&&x.kind==kind&&x.key==key).ToArray();return found.Length==1?found[0]:null;}
        public IDisposable HoldResourceUse()=>cache?.HoldUse();
        public void CancelDownload(){if(downloader)downloader.Cancel();}
        void Configure(){
            var text=Resources.Load<TextAsset>("ContentConfig");if(!text)return;
            try{settings=JsonUtility.FromJson<Settings>(text.text);Enabled=settings!=null&&settings.enabled;if(Enabled){cache=new ContentCache(Path.Combine(Application.persistentDataPath,"content-cache-v1"),settings.trust);downloader=gameObject.AddComponent<ContentDownloader>();}}
            catch{Enabled=true;Error="资源信任配置无效，请安装正确版本。";}
        }
        public IEnumerator Initialize(string version){
            Success=false;if(!Enabled){Error="未配置签名资源更新。";yield break;}if(cache==null||busy){Error="资源配置不可用或正在更新。";yield break;}
            busy=true;try{string url;
            if(!ServiceEndpoint.TryUrl("/v1/content/manifest",out url)||!settings.trust.Allows(url)){busy=false;Error="清单来源不受信任。";yield break;}
            var body=new ContentDownloader.ManifestBody();
            using(var request=new UnityWebRequest(url+"?version="+UnityWebRequest.EscapeURL(version),"GET"){downloadHandler=body}){
                request.timeout=8;request.redirectLimit=0;yield return request.SendWebRequest();
                try{
                    if(request.result!=UnityWebRequest.Result.Success||request.responseCode!=200||request.downloadedBytes>4*1024*1024)throw new InvalidDataException();
                    var reply=JsonUtility.FromJson<Envelope>(body.Json);DateTimeOffset timestamp;if(reply==null||string.IsNullOrEmpty(reply.request_id)||!DateTimeOffset.TryParse(reply.server_time,out timestamp)||timestamp.Offset!=TimeSpan.Zero)throw new InvalidDataException();
                    settings.trust.Verify(reply.data,version);
                    // A new bootstrap cannot replace resources pinned by an unfinished match.
                    var pinned=cache.ReadPinnedManifest();var next=pinned??reply.data;
                    if(manifest!=null&&manifest.manifest_version!=next.manifest_version){foreach(var bundle in bundles.Values)bundle.Unload(false);bundles.Clear();assets.Clear();loadedGroups.Clear();}
                    manifest=next;Success=true;Error=null;
                }catch{Error="资源清单校验失败，请重试。";}
            }
            }finally{busy=false;}
        }
        public IEnumerator Prepare(string group){
            Success=false;if(!Enabled){Success=true;yield break;}
            if(busy||cache==null||manifest==null){Error="资源尚未初始化，请返回启动页重试。";yield break;}
            busy=true;try{
            downloader.Begin(manifest,manifest.manifest_version,group,settings.trust,cache);
            while(downloader.Busy)yield return null;
            if(downloader.Current.stage!=ContentDownloader.Stage.Ready){Error="资源下载或校验失败，请重试。";if(downloader.Current.stage!=ContentDownloader.Stage.Cancelled)TryFallback(group);yield break;}
            try{LoadGroup(group);loadedGroups.Add(group);Success=true;UsingFallback=false;Error=null;try{cache.CleanUnused();}catch(IOException){}catch(UnauthorizedAccessException){}}catch{Error="资源包加载失败，请重试或更新客户端。";}
            }finally{if(downloader.Busy)downloader.Cancel();busy=false;}
        }
        void TryFallback(string group){
            try{var previous=cache.ReadActive();if(previous==null||!previous.groups.Contains(group))return;
                if(manifest!=null&&manifest.manifest_version!=previous.manifest.manifest_version&&bundles.Count>0)return;
                manifest=previous.manifest;LoadGroup(group);loadedGroups.Add(group);Success=true;UsingFallback=true;Error="已保留兼容的缓存资源；新匹配仍由服务器校验版本。";
            }catch{Success=false;}
        }
        void LoadGroup(string group){
            var index=cache.ReadActive();if(index==null||!index.groups.Contains(group))throw new InvalidDataException("CONTENT_GROUP_UNAVAILABLE");
            foreach(var resource in ManifestRules.Plan(index.manifest,group))LoadBundle(resource);
        }
        void LoadBundle(ContentResource resource){
            if(bundles.ContainsKey(resource.sha256))return;
            if(!cache.Has(resource))throw new InvalidDataException("CONTENT_CACHE_INCOMPLETE");
            var bundle=AssetBundle.LoadFromFile(cache.BlobPath(resource));if(!bundle)throw new InvalidDataException("CONTENT_BUNDLE_INVALID");
            var additions=new Dictionary<string,List<Tuple<AssetBundle,string>>>(StringComparer.OrdinalIgnoreCase);
            try{
                foreach(string name in bundle.GetAllAssetNames()){
                    const string prefix="assets/resources/";if(!name.StartsWith(prefix,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("CONTENT_ASSET_PATH");
                    string key=name.Substring(prefix.Length);key=key.Substring(0,key.Length-Path.GetExtension(key).Length);
                    if(assets.ContainsKey(key))throw new InvalidDataException("CONTENT_ASSET_DUPLICATE");
                    if(!additions.ContainsKey(key))additions.Add(key,new List<Tuple<AssetBundle,string>>());additions[key].Add(Tuple.Create(bundle,name));
                }
                foreach(var item in additions)assets.Add(item.Key,item.Value);bundles.Add(resource.sha256,bundle);
            }catch{bundle.Unload(true);throw;}
        }
        public IEnumerator PrepareResource(string id,bool assetBundle){
            Success=false;if(!Enabled||busy||manifest==null){Error="按需资源未配置或忙碌。";yield break;}busy=true;try{
            downloader.BeginResource(manifest,manifest.manifest_version,id,settings.trust,cache);while(downloader.Busy)yield return null;
            try{if(downloader.Current.stage!=ContentDownloader.Stage.Ready)throw new InvalidDataException();if(assetBundle)foreach(var r in ManifestRules.PlanResource(manifest,id))LoadBundle(r);Success=true;Error=null;}
            catch{Error="此资源暂时无法加载，请重试。";}
            }finally{if(downloader.Busy)downloader.Cancel();busy=false;}
        }
        public string ResourcePath(string id){if(!Enabled||cache==null)throw new InvalidDataException();return cache.ResolveActive(id);}
        public bool PinMatch(string scope){
            if(!Enabled)return true;
            string pendingPin=null;
            try{
                if(string.IsNullOrEmpty(scope))throw new InvalidDataException();
                string path=Path.Combine(Application.persistentDataPath,"content-match-"+ContentCache.Digest(System.Text.Encoding.UTF8.GetBytes(scope))+".json");
                if(File.Exists(path)){
                    if(new FileInfo(path).Length>4096)throw new InvalidDataException();
                    var record=JsonUtility.FromJson<MatchPin>(File.ReadAllText(path));if(record==null||record.scope!=scope)throw new InvalidDataException();
                    if(record.released){cache.ReleasePin(record.pin);File.Delete(path);}
                    else{
                    var old=cache.ReadPin(record.pin);if(old==null||!old.groups.Contains("map:M001")||old.manifest.content_version!=ContentVersion)throw new InvalidDataException();
                    pinId=record.pin;pinPath=path;return true;
                    }
                }
                if(!cache.ReadActive().groups.Contains("map:M001"))throw new InvalidDataException();
                string id=cache.PinActive();pendingPin=id;var json=JsonUtility.ToJson(new MatchPin{scope=scope,pin=id});
                string temporary=path+".next";File.WriteAllText(temporary,json);File.Move(temporary,path);pinId=id;pinPath=path;return true;
            }catch{if(pendingPin!=null)try{cache.ReleasePin(pendingPin);}catch{}Error="对局资源锁定失败，未进入匹配。";return false;}
        }
        public bool ReleaseMatch(string confirmedScope=null){
            if(!Enabled)return true;
            try{
                if(!string.IsNullOrEmpty(confirmedScope)){
                    var path=Path.Combine(Application.persistentDataPath,"content-match-"+ContentCache.Digest(System.Text.Encoding.UTF8.GetBytes(confirmedScope))+".json");
                    if(File.Exists(path)){if(new FileInfo(path).Length>4096)throw new InvalidDataException();var saved=JsonUtility.FromJson<MatchPin>(File.ReadAllText(path));if(saved==null||saved.scope!=confirmedScope)throw new InvalidDataException();pinId=saved.pin;pinPath=path;}else return true;
                }
                if(pinId!=null){
                if(File.Exists(pinPath)){var record=JsonUtility.FromJson<MatchPin>(File.ReadAllText(pinPath));if(record==null||record.pin!=pinId)throw new InvalidDataException();record.released=true;File.WriteAllText(pinPath+".next",JsonUtility.ToJson(record));File.Replace(pinPath+".next",pinPath,null);}
                cache.ReleasePin(pinId);if(File.Exists(pinPath))File.Delete(pinPath);pinId=null;pinPath=null;
            }return true;}catch{Error="资源引用释放失败，请重试。";return false;}
        }
        public T Load<T>(string path) where T:UnityEngine.Object {
            List<Tuple<AssetBundle,string>> candidates;if(assets.TryGetValue(path,out candidates)){foreach(var candidate in candidates){var loaded=candidate.Item1.LoadAsset<T>(candidate.Item2);if(loaded)return loaded;}return null;}
            if(Enabled&&(Managed(path)||(settings?.bindings!=null&&settings.bindings.Any(x=>x!=null&&x.asset_key==path))))throw new InvalidDataException("CONTENT_ASSET_NOT_READY: "+path);
            return Resources.Load<T>(path);
        }
        static bool Managed(string path)=>path.StartsWith("UI02/",StringComparison.OrdinalIgnoreCase)||path.StartsWith("UI03/",StringComparison.OrdinalIgnoreCase)||path.StartsWith("UI04/",StringComparison.OrdinalIgnoreCase)||path.StartsWith("UI05/",StringComparison.OrdinalIgnoreCase)||path.StartsWith("UI06/",StringComparison.OrdinalIgnoreCase)||path.StartsWith("UI07/",StringComparison.OrdinalIgnoreCase)||path.StartsWith("WorldArt/",StringComparison.OrdinalIgnoreCase)||path.StartsWith("PlayerAnimations/",StringComparison.OrdinalIgnoreCase)||path.StartsWith("BossAnimations/",StringComparison.OrdinalIgnoreCase)||path.Equals("RoomMap",StringComparison.OrdinalIgnoreCase);
        void OnApplicationPause(bool paused){if(paused&&downloader)downloader.Cancel();}
        void OnDestroy(){foreach(var bundle in bundles.Values)if(bundle)bundle.Unload(false);if(instance==this)instance=null;}
    }
    public static class ContentAssets {public static T Load<T>(string path) where T:UnityEngine.Object=>Application.isPlaying?ContentRuntime.Instance.Load<T>(path):Resources.Load<T>(path);}
}
