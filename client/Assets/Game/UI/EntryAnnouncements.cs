using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace CivilizationReset
{
    // Authenticated entry pages share the existing announcement contract, before role creation.
    public sealed class EntryAnnouncements
    {
        [Serializable] private sealed class Envelope {public LobbyView.Announcements data;}
        [Serializable] private sealed class Build {public int client_build;}
        [Serializable] private sealed class ReadRequest {public int version,client_build;}
        [Serializable] private sealed class ReadReply {public ReadData data;}
        [Serializable] private sealed class ReadData {public string announcement_id;public int version;public bool read;}
        private readonly MonoBehaviour host;
        private readonly PolicyReader reader;
        private readonly Func<bool> current;
        private readonly string back;
        private string token,account,cursor="";
        private int build,generation,index;
        private bool busy,failed;
        private UnityWebRequest active;
        private LobbyView.Announcements page;
        public bool IsOpen {get;private set;}
        public EntryAnnouncements(MonoBehaviour host,PolicyReader reader,Func<bool> current,string back)
        {this.host=host;this.reader=reader;this.current=current;this.back=back;}
        public void Open(string session)
        {
            Close();IsOpen=true;token=session;account=DevelopmentIdentity.AccountId;cursor="";page=null;index=0;
            try{build=JsonUtility.FromJson<Build>(CivilizationReset.Content.ContentAssets.Load<TextAsset>("BootstrapConfig").text).client_build;}catch{build=0;}
            host.StartCoroutine(Request(false));
        }
        public void Close(){IsOpen=false;generation++;if(active!=null){active.Abort();active=null;}busy=false;}
        private bool Valid(int stamp)=>IsOpen&&stamp==generation&&host&&host.isActiveAndEnabled&&current()&&account==DevelopmentIdentity.AccountId;
        public void Action()
        {
            if(!IsOpen||busy||!current()||account!=DevelopmentIdentity.AccountId)return;
            if(failed||page==null||page.items.Length==0){host.StartCoroutine(Request(false));return;}
            if(!page.items[index].read){host.StartCoroutine(Request(true));return;}
            if(index+1<page.items.Length){index++;Show();}
            else {cursor=page.next_cursor??"";host.StartCoroutine(Request(false));}
        }
        private void Display(string title,string body,string status,bool action,string label)
        {reader.Open(title,body,"announcements",false);reader.ConfigureStatus(status,action,back,label,true);}
        private void Show()
        {
            var items=page.items;
            if(items.Length==0){Display("公告",page.configured?"暂无有效公告。":"公告尚未配置。","不影响角色恢复或进入游戏",true,"刷新公告");return;}
            var item=items[index];
            // The contract permits 80-character titles: keep the complete title in the scrollable document.
            Display("公告",item.title+"\n\n"+item.body,(index+1)+" / "+items.Length+" · "+(item.read?"已读":"未读"),true,!item.read?"确认已读":index+1<items.Length?"下一条":!string.IsNullOrEmpty(page.next_cursor)?"下一页":"刷新公告");
        }
        private IEnumerator Request(bool markRead)
        {
            if(busy||!IsOpen)yield break;int stamp=++generation;busy=true;failed=false;
            Display("公告",markRead?"正在保存阅读状态…":"正在加载公告…","可随时返回",false,"重试");
            string url;var item=markRead?page.items[index]:null;
            string path=markRead?"/v1/announcements/"+Uri.EscapeDataString(item.announcement_id)+"/read":"/v1/announcements?client_build="+build+(string.IsNullOrEmpty(cursor)?"":"&cursor="+Uri.EscapeDataString(cursor));
            if(build<1||string.IsNullOrEmpty(token)||!ServiceEndpoint.TryUrl(path,out url)){busy=false;failed=true;Display("公告","无法读取公告，请检查登录与服务配置。","加载失败",true,"重试");yield break;}
            using(var request=new UnityWebRequest(url,markRead?"POST":"GET")){
                active=request;request.timeout=8;request.redirectLimit=0;request.downloadHandler=new DownloadHandlerBuffer();
                if(markRead){request.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(new ReadRequest{version=item.version,client_build=build})));request.SetRequestHeader("Content-Type","application/json");}
                yield return DevelopmentSession.Ready(token);if(!Valid(stamp))yield break;
                DevelopmentSession.Authorize(request,token);yield return DesktopTransport.Send(request);DevelopmentSession.Observe(request,token);
                if(!Valid(stamp))yield break;active=null;busy=false;
                if(request.result!=UnityWebRequest.Result.Success){failed=true;cursor="";Display("公告",request.responseCode==401?"登录已过期，请返回登录。":"公告加载或保存失败，请重试。","返回不影响当前角色资料",true,"重新加载");yield break;}
                if(markRead){
                    ReadData saved=null;try{saved=JsonUtility.FromJson<ReadReply>(request.downloadHandler.text)?.data;}catch{}
                    if(saved==null||!saved.read||saved.announcement_id!=item.announcement_id||saved.version!=item.version){failed=true;Display("公告","阅读状态尚未确认，请重新加载。","未在本地标为已读",true,"重新加载");yield break;}
                    item.read=true;Show();yield break;
                }
                LobbyView.Announcements value=null;try{value=JsonUtility.FromJson<Envelope>(request.downloadHandler.text)?.data;}catch{}
                if(value==null||!value.Valid()){failed=true;cursor="";Display("公告","公告数据无效，请重试。","加载失败",true,"重新加载");yield break;}
                page=value;index=0;Show();
            }
        }
    }
}
