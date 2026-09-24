#if UNITY_EDITOR
using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
namespace CivilizationReset
{
    public sealed class LocalApiTest : MonoBehaviour
    {
        [Serializable] private class Session { public string token,mode; }
        [Serializable] private class Entry { public string id,name,status; }
        [Serializable] private class Servers { public Entry[] servers; }
        private Text status;
        private Button button;
        private UnityWebRequest active;
        private const string BaseUrl="http://127.0.0.1:8787";
        private void Start(){
            var go=new GameObject("本地服务器测试（仅编辑器）",typeof(RectTransform),typeof(Image),typeof(Button));go.transform.SetParent(transform,false);
            var r=go.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(40,-160);r.sizeDelta=new Vector2(670,140);
            go.GetComponent<Image>().color=new Color(.03f,.08f,.15f,.94f);
            button=go.GetComponent<Button>();button.onClick.AddListener(()=>StartCoroutine(Test()));
            var label=new GameObject("Status",typeof(RectTransform),typeof(Text));label.transform.SetParent(go.transform,false);
            var lr=label.GetComponent<RectTransform>();lr.anchorMin=Vector2.zero;lr.anchorMax=Vector2.one;lr.offsetMin=new Vector2(15,10);lr.offsetMax=new Vector2(-15,-10);
            status=label.GetComponent<Text>();status.font=Resources.Load<Font>("GameUI/PrototypeChinese");status.fontSize=25;status.color=Color.white;status.alignment=TextAnchor.MiddleCenter;status.raycastTarget=false;status.supportRichText=false;
            status.text="点击测试本地服务器\n仅开发测试，不代表正式登录或协议同意";
        }
        private IEnumerator Test(){
            button.interactable=false;status.text="正在连接本地测试服务器…";
            using(var request=new UnityWebRequest(BaseUrl+"/dev/login","POST")){
                active=request;request.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes("{\"acknowledge_test_mode\":true}"));request.downloadHandler=new DownloadHandlerBuffer();request.SetRequestHeader("Content-Type","application/json");request.timeout=8;
                yield return request.SendWebRequest();
                if(request.result!=UnityWebRequest.Result.Success){Fail();yield break;}
                var session=JsonUtility.FromJson<Session>(request.downloadHandler.text);
                if(session==null||session.mode!="local-test"||string.IsNullOrEmpty(session.token)){Fail();yield break;}
                using(var list=UnityWebRequest.Get(BaseUrl+"/servers")){
                    active=list;list.SetRequestHeader("Authorization","Bearer "+session.token);list.timeout=8;yield return list.SendWebRequest();
                    if(list.result!=UnityWebRequest.Result.Success){Fail();yield break;}
                    var servers=JsonUtility.FromJson<Servers>(list.downloadHandler.text);
                    status.text=servers!=null&&servers.servers!=null&&servers.servers.Length>0?"本地连接成功 · 测试登录通过\n已取得服务器列表（尚未实现进入房间）":"本地连接成功，服务器列表为空";
                }
            }
            active=null;button.interactable=true;
        }
        private void Fail(){active=null;status.text="本地连接失败，请先启动本地服务\n点击重试";button.interactable=true;}
        private void OnDisable(){if(active!=null)active.Abort();StopAllCoroutines();active=null;}
    }
}
#endif
