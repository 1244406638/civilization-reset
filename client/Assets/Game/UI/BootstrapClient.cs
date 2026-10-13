using System;
using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.Networking;

namespace CivilizationReset
{
    // Consumer of tools/protocols/bootstrap-v1.md, not a resource updater or login service.
    public sealed class BootstrapClient : MonoBehaviour
    {
        [Serializable] public sealed class Maintenance { public bool enabled; public string message,estimated_end_at; }
        [Serializable] public sealed class Flags { public bool supported_environment,development_environment,bundled_resources_allowed,matching_available; }
        [Serializable] public sealed class Agreement { public string id,version; }
        [Serializable] public sealed class Data { public Maintenance maintenance; public int min_client_build,recommended_client_build; public string manifest_version,server_time; public Flags feature_flags; public Agreement[] required_agreements; }
        [Serializable] public sealed class Response { public string request_id,server_time; public Data data; }
        [Serializable] public sealed class Config { public int client_build; public string channel,protocol_version,bundled_manifest; }
        private BootStatusPage page;
        private Config config;
        private Coroutine routine;
        private UnityWebRequest active;
        private int generation;
        private bool initialized,paused,focused=true,busy,canEnter,routed;
        public bool IsBusy=>busy;
        public bool EntryAuthorized=>routed&&Foreground&&isActiveAndEnabled;
        public int Attempts {get;private set;}
        public Data LastBootstrap {get;private set;}
        private bool Foreground=>!paused&&focused;

        public void Initialize()
        {
            if(initialized)return;initialized=true;
            page=GetComponent<BootStatusPage>();page.Requested=Handle;
            try { var asset=Resources.Load<TextAsset>(ConfigurationResource);config=asset?JsonUtility.FromJson<Config>(asset.text):null; } catch {config=null;}
            Begin();
        }
        public static string ConfigurationResource {
            get {
#if UNITY_WEBGL && !UNITY_EDITOR
                return "WechatBootstrapConfig";
#else
                return "BootstrapConfig";
#endif
            }
        }
        public void Begin()
        {
            if(!initialized||!isActiveAndEnabled||!Foreground||busy||routed)return;
            canEnter=false;LastBootstrap=null;
            if(config==null||config.client_build<1||string.IsNullOrEmpty(config.channel)||string.IsNullOrEmpty(config.protocol_version)||string.IsNullOrEmpty(config.bundled_manifest)) { Show(BootStatusPage.Stage.Offline,"启动配置缺失或无效，请检查版本配置。");return; }
            string origin;
            if(!ServiceEndpoint.TryUrl("/v1/bootstrap",out origin)){Show(BootStatusPage.Stage.Offline,ServiceEndpoint.ConfigurationError);return;}
            busy=true;Attempts=0;int epoch=++generation;
            routine=StartCoroutine(Check(origin,epoch));
        }
        private string PlatformName(){
#if UNITY_WEBGL && !UNITY_EDITOR
            return config.channel=="wechat"?"wechat-minigame":"tuanjie-player";
#else
            return Application.isEditor?"tuanjie-editor":"tuanjie-player";
#endif
        }
        public static bool AgreementsSupported(string channel,Data data){
            if(data==null||data.feature_flags==null||data.required_agreements==null||data.required_agreements.Length!=2)return false;
            var terms=Array.Find(data.required_agreements,a=>a!=null&&a.id=="terms");
            var privacy=Array.Find(data.required_agreements,a=>a!=null&&a.id=="privacy");
            if(terms==null||privacy==null||string.IsNullOrWhiteSpace(terms.version)||string.IsNullOrWhiteSpace(privacy.version))return false;
            if(channel=="development")return data.feature_flags.development_environment&&terms.version=="local-test-v1"&&privacy.version=="local-test-v1";
            return channel=="wechat"&&!data.feature_flags.development_environment&&!data.feature_flags.bundled_resources_allowed&&data.manifest_version!="local-bundled-v1"&&terms.version!="local-test-v1"&&privacy.version!="local-test-v1";
        }
        private bool Current(int epoch)=>epoch==generation&&isActiveAndEnabled&&Foreground&&!routed;
        private IEnumerator Check(string origin,int epoch)
        {
            string url=origin+"?platform="+PlatformName()+"&channel="+UnityWebRequest.EscapeURL(config.channel)+"&client_build="+config.client_build+"&protocol_version="+UnityWebRequest.EscapeURL(config.protocol_version)+"&locale=zh-CN";
            for(int attempt=0;attempt<3;attempt++)
            {
                Attempts=attempt+1;Show(BootStatusPage.Stage.Checking,"正在连接服务器（第 "+Attempts+" 次）…",true);
                active=UnityWebRequest.Get(url);active.timeout=8;active.redirectLimit=0;
                yield return DesktopTransport.Send(active);
                if(!Current(epoch))yield break;
                long code=active.responseCode;bool success=active.result==UnityWebRequest.Result.Success&&code==200;
                string body=success?active.downloadHandler.text:null;
                bool retry=code==0||code==408||code==429||code>=500;
                active.Dispose();active=null;
                if(success)
                {
                    Response response=null;
                    try { if(body!=null&&body.Length<=65536){response=new Response{data=new Data{maintenance=new Maintenance{enabled=true}}};JsonUtility.FromJsonOverwrite(body,response);} } catch {response=null;}
                    busy=false;routine=null;
                    if(!Valid(response)){Show(BootStatusPage.Stage.Offline,"启动服务返回了无效数据，请检查服务版本后重试。");yield break;}
                    Apply(response.data);yield break;
                }
                if(!retry||attempt==2)
                {
                    busy=false;routine=null;Show(BootStatusPage.Stage.Offline,code==404?"启动接口尚未部署，请同步开发服务后重试。":"启动检查失败，请检查网络或服务后重试。");yield break;
                }
                float delay=attempt==0?1:3;
                Show(BootStatusPage.Stage.Checking,"连接失败，"+delay+" 秒后重试…",true);
                yield return new WaitForSecondsRealtime(delay);
                if(!Current(epoch))yield break;
            }
        }
        public static bool Valid(Response response)
        {
            DateTimeOffset parsed;
            if(response==null||string.IsNullOrEmpty(response.request_id)||!DateTimeOffset.TryParse(response.server_time,CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind,out parsed)||parsed.Offset!=TimeSpan.Zero)return false;
            var d=response.data;
            if(d==null||d.maintenance==null||d.feature_flags==null||d.required_agreements==null||d.min_client_build<1||d.recommended_client_build<d.min_client_build||string.IsNullOrWhiteSpace(d.manifest_version)||d.manifest_version.Length>128||d.server_time!=response.server_time)return false;
            if(d.maintenance.message==null||d.maintenance.message.Length>1024||d.maintenance.estimated_end_at==null)return false;
            if(d.maintenance.estimated_end_at!=""&&(!DateTimeOffset.TryParse(d.maintenance.estimated_end_at,CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind,out parsed)||parsed.Offset!=TimeSpan.Zero))return false;
            foreach(var a in d.required_agreements)if(a==null||string.IsNullOrWhiteSpace(a.id)||string.IsNullOrWhiteSpace(a.version))return false;
            return true;
        }
        private void Apply(Data data)
        {
            LastBootstrap=data;
            if(data.maintenance.enabled){Show(BootStatusPage.Stage.Maintenance,data.maintenance.message);return;}
            if(config.client_build<data.min_client_build){Show(BootStatusPage.Stage.UpgradeRequired,"当前版本过低，需要更新后再进入。");return;}
            if(!data.feature_flags.supported_environment){Show(BootStatusPage.Stage.Unsupported,"当前平台、渠道或协议版本暂不受支持。");return;}
            if(!AgreementsSupported(config.channel,data)){Show(BootStatusPage.Stage.ContentRequired,"协议或渠道配置不兼容，请更新配置后重试。");return;}
            if(config.channel=="wechat"&&!CivilizationReset.Content.ContentRuntime.Instance.Enabled){Show(BootStatusPage.Stage.ContentRequired,"正式渠道需要签名资源配置，请更新游戏后重试。");return;}
            if(CivilizationReset.Content.ContentRuntime.Instance.Enabled){busy=true;routine=StartCoroutine(PrepareContent(data,generation));return;}
            if(config.channel!="development"||!data.feature_flags.development_environment||!data.feature_flags.bundled_resources_allowed||data.manifest_version!=config.bundled_manifest)
            {Show(BootStatusPage.Stage.ContentRequired,"当前资源版本需要更新，请更新游戏资源后重新打开。");return;}
            // Existing UI02 can only acknowledge these development agreements.
            if(!AgreementsSupported(config.channel,data))
            {Show(BootStatusPage.Stage.ContentRequired,"协议版本已变化，需要同步登录模块后继续。");return;}
            canEnter=true;Show(BootStatusPage.Stage.Ready,"启动检查通过，开发资源已就绪。进入后完成测试登录。");
        }
        private IEnumerator PrepareContent(Data data,int epoch){
            Show(BootStatusPage.Stage.Verifying,"正在校验签名资源清单…",true);
            var content=CivilizationReset.Content.ContentRuntime.Instance;yield return content.Initialize(data.manifest_version);
            if(!Current(epoch))yield break;busy=false;
            if(!content.Success){Show(BootStatusPage.Stage.Offline,content.Error);yield break;}
            if(!AgreementsSupported(config.channel,data)){Show(BootStatusPage.Stage.ContentRequired,"协议版本已变化，需要同步登录模块后继续。");yield break;}
            busy=true;var prepare=content.Prepare("entry");
            try{while(prepare.MoveNext()){if(!Current(epoch))yield break;var progress=content.Progress;page.Apply(new BootStatusPage.Snapshot{State=progress.stage==CivilizationReset.Content.ContentDownloader.Stage.Verifying?BootStatusPage.Stage.Verifying:progress.stage==CivilizationReset.Content.ContentDownloader.Stage.Activating?BootStatusPage.Stage.Activating:BootStatusPage.Stage.Downloading,Downloaded=(ulong)Math.Max(0,progress.received),Total=(ulong)Math.Max(0,progress.total),RequestPending=true,Message="正在准备登录与选角资源…"});yield return prepare.Current;}}
            finally{(prepare as IDisposable)?.Dispose();busy=false;routine=null;}
            if(!Current(epoch))yield break;if(!content.Success){Show(BootStatusPage.Stage.Offline,content.Error);yield break;}
            canEnter=true;Show(BootStatusPage.Stage.Ready,"签名清单已校验，进入页面时按需加载资源。");
        }
        private void Show(BootStatusPage.Stage stage,string message,bool pending=false)
        { if(page&&isActiveAndEnabled)page.Apply(new BootStatusPage.Snapshot{State=stage,CanEnter=canEnter,RequestPending=pending,Message=message,Version=config==null?"":"构建 "+config.client_build}); }
        private void Handle(string action)
        {
            if(!isActiveAndEnabled||!Foreground||busy||routed)return;
            if(action=="RetryRequested"){Begin();return;}
            if(action=="AnnouncementsRequested"){page.ShowMaintenanceNotice();return;}
            if(action=="PlatformUpdateRequested"){var adapter=GetComponent<CivilizationReset.Content.PlatformCodeUpdate>()??gameObject.AddComponent<CivilizationReset.Content.PlatformCodeUpdate>();Show(BootStatusPage.Stage.UpgradeRequired,adapter.Request());return;}
            if(action=="EnterRequested"&&canEnter){routed=true;canEnter=false;GetComponent<BootPage>().ShowLogin();}
        }
        private void Suspend()
        {
            generation++;canEnter=false;LastBootstrap=null;busy=false;
            if(active!=null){active.Abort();active.Dispose();active=null;}
            if(routine!=null){StopCoroutine(routine);routine=null;CivilizationReset.Content.ContentRuntime.Instance.CancelDownload();}
        }
        private void OnApplicationPause(bool value){bool before=Foreground;paused=value;Lifecycle(before);}
        private void OnApplicationFocus(bool value){bool before=Foreground;focused=value;Lifecycle(before);}
        private void Lifecycle(bool before){if(!initialized||before==Foreground)return;if(!Foreground){Suspend();Show(BootStatusPage.Stage.Checking,"返回游戏后将重新检查启动状态。",true);}else Begin();}
        private void OnDisable(){Suspend();}
        private void OnEnable(){if(initialized)Begin();}
    }
}
