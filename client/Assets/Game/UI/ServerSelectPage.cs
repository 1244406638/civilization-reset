using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
namespace CivilizationReset
{
    public sealed partial class ServerSelectPage : MonoBehaviour
    {
        [Serializable] public sealed class Entry { public string id,name,status; }
        [Serializable] public sealed class Reply { public Entry[] servers; }
        private string token,tab="all",account,message="";
        private readonly ServerListCatalog catalog=new ServerListCatalog();
        private ServerListView list;
        private bool prepared,busy,listReady,foreground=true,retry;
        private int generation;
        private UnityWebRequest active;
        private readonly Dictionary<string,Sprite> art=new Dictionary<string,Sprite>();
        public static void Open(BootPage previous,string session){
            var prefab=Resources.Load<GameObject>("UI03/ServerSelectPage");
            var go=prefab?Instantiate(prefab,previous.transform.parent,false):new GameObject("UI03 Server Select",typeof(RectTransform),typeof(BootPage),typeof(ServerSelectPage));
            if(!prefab){go.transform.SetParent(previous.transform.parent,false);go.GetComponent<BootPage>().ResourceFolder="UI03";}
            var rect=go.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            go.GetComponent<BootPage>().Initialize(Resources.Load<Font>("GameUI/PrototypeChinese"),null);
            var page=go.GetComponent<ServerSelectPage>();page.Prepare();page.token=session;page.account=DevelopmentIdentity.AccountId;page.StartCoroutine(page.Fetch());
            previous.gameObject.SetActive(false);Destroy(previous.gameObject);
        }
        private void Start(){Prepare();}
        private Transform Node(string id){return transform.Find(id);}
        private void Show(string id,bool value){var n=Node(id);if(n)n.gameObject.SetActive(value);}
        private void Text(string id,string value){var n=Node(id);if(n){var t=n.GetComponentInChildren<Text>(true);if(t){t.text=value;t.supportRichText=false;}}}
        public void Prepare(){if(prepared)return;prepared=true;ServerTypography.Apply(transform);list=new ServerListView(transform,Art,Select);CreateRefreshButton();Message("请从登录页完成本地测试登录",false);Render();}
        private Sprite Art(string key){Sprite sprite;if(art.TryGetValue(key,out sprite))return sprite;var t=Resources.Load<Texture2D>("UI03/"+key);if(!t)return null;sprite=Sprite.Create(t,new Rect(0,0,t.width,t.height),new Vector2(.5f,.5f),200);art[key]=sprite;return sprite;}
        private void Message(string message,bool retry){
            this.message=message;this.retry=retry;
            foreach(var id in new[]{"ListSpinner","ListLoadingTitle","EmptyOrFailureIcon","GoRecommended"})Show(id,false);
            Show("EmptyOrFailureTitle",true);Show("EmptyOrFailureHint",false);Text("EmptyOrFailureTitle",message);Show("ListRetry",retry);
        }
        private IEnumerator Fetch(){
            if(busy)yield break;
            if(string.IsNullOrEmpty(token)){Message("登录已失效，请返回登录",false);yield break;}
            busy=true;listReady=false;message="正在获取服务器列表…";retry=false;Render();int requestGeneration=++generation;string requestAccount=account;
            string url;if(!ServiceEndpoint.TryUrl("/servers",out url)){busy=false;message=ServiceEndpoint.ConfigurationError;retry=false;Render();yield break;}
            using(var r=UnityWebRequest.Get(url)){
                active=r;r.timeout=8;r.SetRequestHeader("Authorization","Bearer "+token);yield return r.SendWebRequest();
                if(requestGeneration!=generation||!foreground||!isActiveAndEnabled||account!=requestAccount||DevelopmentIdentity.AccountId!=requestAccount)yield break;
                if(r.result!=UnityWebRequest.Result.Success){
                    busy=false;
                    if(r.responseCode==401){token=null;message="登录已过期，请返回登录";retry=false;}else{message="列表加载失败，请重试";retry=true;}Render();
                    active=null;yield break;
                }
                Reply data=null;try{data=JsonUtility.FromJson<Reply>(r.downloadHandler.text);}catch{}
                if(data==null||!catalog.Apply(data.servers)){busy=false;message="列表数据无效，请重试";retry=true;Render();active=null;yield break;}
                listReady=true;message=catalog.Notice;retry=false;
            }
            active=null;busy=false;Render();
        }
        private void Render(){
            foreach(var id in new[]{"ListSpinner","ListLoadingTitle","EmptyOrFailureIcon","EmptyOrFailureTitle","EmptyOrFailureHint","ListRetry","GoRecommended","RecommendedHint"})Show(id,false);
            for(int i=0;i<4;i++)foreach(var prefix in new[]{"ServerCard_","ServerTitle_","ServerStatus_","ServerTrailing_","ServerSelected_"})Show(prefix+i,false);
            bool showList=!busy&&listReady&&tab=="all";
            if(list!=null)list.SetEntries(showList?catalog.Entries:new Entry[0],catalog.Selected,showList);
            Text("SelectedSummary",catalog.Selected==null?"请选择服务器":"已选："+catalog.Selected);Text("RoleHint",string.IsNullOrEmpty(message)?"角色存档以服务器返回资料为准":message);
            Node("EnterServer").GetComponentInChildren<Button>().interactable=CanEnter();
            Text("EnterLabel","进入角色页");
            foreach(var name in new[]{"recommended","recent","all"}){
                var n=Node("Tab_"+name);var image=n.GetComponentInChildren<Image>();image.sprite=Art(tab==name?"btn_compact_normal":"btn_secondary_normal");n.GetComponentInChildren<Text>().color=tab==name?Color.white:new Color(.07f,.23f,.39f);n.GetComponentInChildren<Button>().interactable=!busy;
            }
            if(!showList||catalog.Entries.Length==0){string empty=busy||!listReady?message:tab=="recent"?"暂无成功进入记录":tab=="recommended"?"暂无推荐，请查看全部服务器":"暂无服务器";Text("EmptyOrFailureTitle",empty);Show("EmptyOrFailureTitle",true);Show("ListRetry",retry&&!busy);}
            RefreshLayout();
        }
        private bool CanEnter(){return foreground&&listReady&&!busy&&tab=="all"&&!string.IsNullOrEmpty(token)&&account==DevelopmentIdentity.AccountId&&ServerListCatalog.CanEnter(catalog.Current);}
        private void Select(string id){if(busy||!foreground||!listReady||tab!="all")return;if(catalog.Select(id)){message=catalog.Notice;Render();}}
        public bool Handle(string id){
            if(id=="BackToLogin"){Invalidate();token=null;GetComponent<BootPage>().ShowLogin();return true;}
            if(busy)return true;
            if(id.StartsWith("Tab_")){string next=id.Substring(4);if(next!="all"&&next!="recent"&&next!="recommended")return true;if(tab!=next){tab=next;catalog.ChangeTab(tab);if(list!=null)list.Scroll.verticalNormalizedPosition=1;}message="";Render();return true;}
            if(id.StartsWith("ServerCard_")){int i;if(int.TryParse(id.Substring(11),out i)&&i>=0&&i<catalog.Entries.Length)Select(catalog.Entries[i].id);return true;}
            if(id=="EnterServer"&&CanEnter()){CharacterPage.Open(GetComponent<BootPage>(),token,catalog.Selected);return true;}
            if(id=="ListRetry"){StartCoroutine(Fetch());return true;}
            if(id=="GoRecommended"){Handle("Tab_recommended");return true;}
            if(id=="Settings"||id=="Notice"||id=="Help"){message=id=="Help"?"选择服务器后查看角色，选服不会加入对局。":"此功能尚未开放。";Render();return true;}
            return true;
        }
        private void Invalidate(){generation++;if(active!=null)active.Abort();StopAllCoroutines();active=null;busy=false;listReady=false;}
        private void OnApplicationPause(bool paused){foreground=!paused;Invalidate();if(paused){message="返回前台后将重新读取服务器列表。";Render();}else if(!string.IsNullOrEmpty(token))StartCoroutine(Fetch());}
        private void OnDisable(){Invalidate();token=null;}
        private void LateUpdate(){if(!prepared)return;if(token!=null&&account!=DevelopmentIdentity.AccountId){Invalidate();token=null;message="账号已变化，请返回登录。";Render();}else RefreshLayout();}
        private void OnDestroy(){list?.Dispose();foreach(var sprite in art.Values)if(sprite){if(Application.isPlaying)Destroy(sprite);else DestroyImmediate(sprite);}}
    }
}
