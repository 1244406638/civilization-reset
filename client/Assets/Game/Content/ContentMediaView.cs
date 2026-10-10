using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
namespace CivilizationReset.Content {
    // Presentation only: media success/failure never changes entitlements or rewards.
    public sealed class ContentMediaView:MonoBehaviour {
        ContentRuntime.Binding binding;Text status;RawImage image;VideoPlayer video;RenderTexture target;IDisposable lease;bool failed;
        public static void Open(string kind,string key){
            if(FindObjectOfType<ContentMediaView>())return;var binding=ContentRuntime.Instance.FindBinding(kind,key);if(binding==null)return;
            var go=new GameObject("On demand media",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));var canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=35000;
            var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1280,720);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            var view=go.AddComponent<ContentMediaView>();view.binding=binding;view.Build();view.StartCoroutine(view.GuardLoad());
        }
        RectTransform Rect(string name,float x,float y,float w,float h){var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(transform,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;}
        Text Label(string text,float x,float y,float w,float h){var label=Rect("Text",x,y,w,h).gameObject.AddComponent<Text>();label.font=Resources.Load<Font>("GameUI/PrototypeChinese");label.text=text;label.fontSize=24;label.supportRichText=false;label.raycastTarget=false;label.color=new Color(.07f,.23f,.39f);label.alignment=TextAnchor.MiddleCenter;return label;}
        void Button(string text,float x,Action click){var r=Rect(text,x,610,220,60);r.gameObject.AddComponent<Image>().color=new Color(.1f,.3f,.55f);r.gameObject.AddComponent<Button>().onClick.AddListener(()=>click());Label(text,x,610,220,60).color=Color.white;}
        void Build(){Rect("Scrim",0,0,1280,720).gameObject.AddComponent<Image>().color=new Color(0,0,0,.85f);Rect("Panel",100,40,1080,640).gameObject.AddComponent<Image>().color=new Color(.92f,.96f,1);status=Label("正在按需加载…",150,60,980,100);image=Rect("Media",240,170,800,420).gameObject.AddComponent<RawImage>();image.color=Color.white;image.enabled=false;Button("关闭",400,()=>Destroy(gameObject));Button("重试",660,()=>{if(failed){failed=false;StartCoroutine(GuardLoad());}});}
        IEnumerator GuardLoad(){var operation=Load();while(true){bool next;try{next=operation.MoveNext();}catch{failed=true;status.text="资源读取失败，可重试或关闭。";yield break;}if(!next)yield break;yield return operation.Current;}}
        IEnumerator Load(){
            lease?.Dispose();lease=ContentRuntime.Instance.HoldResourceUse();status.text="正在下载并校验…";
            yield return ContentRuntime.Instance.PrepareResource(binding.resource_id,binding.format!="video");
            if(!ContentRuntime.Instance.Success){failed=true;status.text=ContentRuntime.Instance.Error;yield break;}
            if(binding.format=="video"){
                if(!video){video=gameObject.AddComponent<VideoPlayer>();video.playOnAwake=false;video.errorReceived+=(_,error)=>{failed=true;status.text="视频播放失败，可重试或关闭。";};target=new RenderTexture(1280,720,0);video.targetTexture=target;video.renderMode=VideoRenderMode.RenderTexture;image.texture=target;}
                video.Stop();video.url=new Uri(ContentRuntime.Instance.ResourcePath(binding.resource_id)).AbsoluteUri;video.Prepare();float until=Time.realtimeSinceStartup+15;while(!video.isPrepared&&!failed&&Time.realtimeSinceStartup<until)yield return null;
                if(!video.isPrepared||failed){failed=true;status.text="视频暂时不可用，可重试或关闭。";yield break;}image.enabled=true;video.Play();status.text="";
            }else if(binding.format=="image"){
                var texture=ContentRuntime.Instance.Load<Texture2D>(binding.asset_key);if(!texture){failed=true;status.text="图片资源不可用。";yield break;}image.texture=texture;image.enabled=true;status.text="";
            }else if(binding.format=="text"){
                var text=ContentRuntime.Instance.Load<TextAsset>(binding.asset_key);if(!text){failed=true;status.text="故事卡资源不可用。";yield break;}status.rectTransform.sizeDelta=new Vector2(980,500);status.text=text.text;
            }else{failed=true;status.text="此资源格式尚不受支持。";}
        }
        void OnDestroy(){StopAllCoroutines();if(video)video.Stop();if(target){target.Release();Destroy(target);}lease?.Dispose();}
    }
}
