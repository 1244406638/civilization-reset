using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
namespace CivilizationReset
{
    public sealed class ServerSelectPage : MonoBehaviour
    {
        [Serializable] public sealed class Entry { public string id,name,status; }
        [Serializable] public sealed class Reply { public Entry[] servers; }
        private string token,tab="all",selected;
        private Entry[] entries=new Entry[0];
        private bool prepared,busy;
        private UnityWebRequest active;
        private readonly Dictionary<string,Sprite> art=new Dictionary<string,Sprite>();
        public static void Open(BootPage previous,string session){
            var prefab=Resources.Load<GameObject>("UI03/ServerSelectPage");
            var go=prefab?Instantiate(prefab,previous.transform.parent,false):new GameObject("UI03 Server Select",typeof(RectTransform),typeof(BootPage),typeof(ServerSelectPage));
            if(!prefab){go.transform.SetParent(previous.transform.parent,false);go.GetComponent<BootPage>().ResourceFolder="UI03";}
            var rect=go.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            go.GetComponent<BootPage>().Initialize(Resources.Load<Font>("GameUI/PrototypeChinese"),null);
            var page=go.GetComponent<ServerSelectPage>();page.Prepare();page.token=session;page.StartCoroutine(page.Fetch());
            previous.gameObject.SetActive(false);Destroy(previous.gameObject);
        }
        private void Start(){Prepare();}
        private Transform Node(string id){return transform.Find(id);}
        private void Show(string id,bool value){var n=Node(id);if(n)n.gameObject.SetActive(value);}
        private void Text(string id,string value){var n=Node(id);if(n){var t=n.GetComponentInChildren<Text>(true);if(t){t.text=value;t.supportRichText=false;}}}
        public void Prepare(){if(prepared)return;prepared=true;ServerTypography.Apply(transform);Render();Message("请从登录页完成本地测试登录",false);}
        private Sprite Art(string key){Sprite sprite;if(art.TryGetValue(key,out sprite))return sprite;var t=Resources.Load<Texture2D>("UI03/"+key);if(!t)return null;sprite=Sprite.Create(t,new Rect(0,0,t.width,t.height),new Vector2(.5f,.5f),200);art[key]=sprite;return sprite;}
        private void Message(string message,bool retry){
            foreach(var id in new[]{"ListSpinner","ListLoadingTitle","EmptyOrFailureIcon","GoRecommended"})Show(id,false);
            Show("EmptyOrFailureTitle",true);Show("EmptyOrFailureHint",false);Text("EmptyOrFailureTitle",message);Show("ListRetry",retry);
        }
        private IEnumerator Fetch(){
            if(busy)yield break;
            if(string.IsNullOrEmpty(token)){Message("登录已失效，请返回登录",false);yield break;}
            busy=true;Render();Message("正在获取本地服务器列表…",false);
            using(var r=UnityWebRequest.Get("http://127.0.0.1:8787/servers")){
                active=r;r.timeout=8;r.SetRequestHeader("Authorization","Bearer "+token);yield return r.SendWebRequest();
                if(r.result!=UnityWebRequest.Result.Success){
                    busy=false;entries=new Entry[0];selected=null;Render();
                    if(r.responseCode==401){token=null;Message("登录已过期，请返回登录",false);}else Message("列表加载失败，请重试",true);
                    active=null;yield break;
                }
                Reply data=null;try{data=JsonUtility.FromJson<Reply>(r.downloadHandler.text);}catch{}
                if(data==null||data.servers==null){busy=false;entries=new Entry[0];selected=null;Render();Message("列表数据无效，请重试",true);active=null;yield break;}
                entries=data.servers;
            }
            active=null;busy=false;Render();
        }
        private void Render(){
            foreach(var id in new[]{"ListSpinner","ListLoadingTitle","EmptyOrFailureIcon","EmptyOrFailureTitle","EmptyOrFailureHint","ListRetry","GoRecommended","RecommendedHint"})Show(id,false);
            for(int i=0;i<4;i++){
                bool visible=!busy&&tab=="all"&&i<entries.Length;
                foreach(var prefix in new[]{"ServerCard_","ServerTitle_","ServerStatus_","ServerTrailing_","ServerSelected_"})Show(prefix+i,visible);
                if(!visible)continue;
                var e=entries[i];Text("ServerTitle_"+i,e.id+" "+e.name);Text("ServerStatus_"+i,e.status=="api-only"?"接口测试服":"暂不可用");Text("ServerTrailing_"+i,"延迟 —");
                Show("ServerSelected_"+i,selected==e.id);Node("ServerCard_"+i).GetComponentInChildren<Image>().sprite=Art(selected==e.id?"server_card_selected":"server_card_normal");
            }
            Text("SelectedSummary",string.IsNullOrEmpty(selected)?"请选择测试服务器":"已选："+selected);Text("RoleHint","准入与角色服务尚未接入");
            Node("EnterServer").GetComponentInChildren<Button>().interactable=false;
            Text("EnterLabel","暂未开放");
            foreach(var name in new[]{"recommended","recent","all"}){
                var n=Node("Tab_"+name);var image=n.GetComponentInChildren<Image>();if(Application.isPlaying)image.sprite=Art(tab==name?"btn_compact_normal":"btn_secondary_normal");n.GetComponentInChildren<Text>().color=tab==name?Color.white:new Color(.07f,.23f,.39f);
            }
            if(!busy&&(tab!="all"||entries.Length==0))Message(tab=="recent"?"暂无成功进入记录":tab=="recommended"?"暂无推荐，请查看全部服务器":"暂无服务器",false);
        }
        public bool Handle(string id){
            if(id=="BackToLogin"){token=null;GetComponent<BootPage>().ShowLogin();return true;}
            if(busy)return true;
            if(id.StartsWith("Tab_")){tab=id.Substring(4);if(tab!="all")selected=null;Render();return true;}
            if(id.StartsWith("ServerCard_")){int i;if(int.TryParse(id.Substring(11),out i)&&i<entries.Length){selected=entries[i].id;Render();}return true;}
            if(id=="ListRetry"){StartCoroutine(Fetch());return true;}
            if(id=="GoRecommended"){tab="recommended";Render();return true;}
            if(id=="Settings"||id=="Notice"||id=="Help"){Text("RoleHint","本地联调阶段，暂未接入此服务");return true;}
            return true;
        }
        private void OnDisable(){if(active!=null)active.Abort();StopAllCoroutines();active=null;busy=false;token=null;}
        private void OnDestroy(){foreach(var sprite in art.Values)if(sprite)Destroy(sprite);}
    }
}
