using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
namespace CivilizationReset {
 public sealed partial class ProfileSettingsPanel {
  [Serializable] sealed class PolicyDocument {public bool is_production_document,allow_publish;public string version,terms,privacy,privacy_version;}
  bool policyOpen,privacy,policyBusy;string policyText,policyVersion;UnityWebRequest policyRequest;Coroutine policyJob;int policyGeneration;
  void OpenPolicy(bool isPrivacy){CancelPolicy();policyOpen=true;privacy=isPrivacy;policyText="正在加载…";policyVersion="";policyBusy=true;DrawPolicy();policyJob=StartCoroutine(LoadPolicy());}
  void CancelPolicy(){policyGeneration++;if(policyRequest!=null){policyRequest.Abort();policyRequest.Dispose();policyRequest=null;}if(policyJob!=null){StopCoroutine(policyJob);policyJob=null;}policyBusy=false;}
  void ClosePolicy(){CancelPolicy();policyOpen=false;Build();}
  void DrawPolicy(){
   foreach(Transform child in panel){child.gameObject.SetActive(false);Destroy(child.gameObject);}training=null;
   float w=panel.rect.width,h=panel.rect.height;Label("Policy title",panel,privacy?"隐私说明":"用户协议",68,22,w-136,40,27);
   Label("Policy version",panel,ServiceEndpoint.LocalDevelopment?"仅开发测试 · 非正式协议"+(string.IsNullOrEmpty(policyVersion)?"":" · "+policyVersion):"正式协议待配置",32,66,w-64,52,16);
   var view=Rect("Policy viewport",panel,32,124,w-64,Mathf.Max(50,h-190));view.gameObject.AddComponent<RectMask2D>();view.gameObject.AddComponent<Image>().color=Color.clear;var scroll=view.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.viewport=view;
   var text=Label("Policy body",view,policyText??"",4,0,w-80,50,19);text.horizontalOverflow=HorizontalWrapMode.Wrap;text.rectTransform.sizeDelta=new Vector2(w-80,Mathf.Max(view.rect.height,text.preferredHeight+24));scroll.content=text.rectTransform;
   Button(panel,"返回设置",32,h-56,(w-76)/2,ClosePolicy);var retry=Button(panel,"重新加载",(w+12)/2,h-56,(w-76)/2,()=>OpenPolicy(privacy));retry.interactable=!policyBusy&&ServiceEndpoint.LocalDevelopment;
  }
  IEnumerator LoadPolicy(){
   int generation=policyGeneration;string url;
   if(!ServiceEndpoint.LocalDevelopment||!ServiceEndpoint.TryUrl("/policies",out url)){policyText="当前环境尚未配置正式协议，请稍后再试。";policyBusy=false;DrawPolicy();yield break;}
   var r=UnityWebRequest.Get(url);policyRequest=r;r.timeout=8;r.redirectLimit=0;yield return DesktopTransport.Send(r);
   if(generation!=policyGeneration||!policyOpen)yield break;
   PolicyDocument document=null;
   if(r.result==UnityWebRequest.Result.Success&&r.downloadHandler.data.Length<=262144){try{document=JsonUtility.FromJson<PolicyDocument>(r.downloadHandler.text);}catch(ArgumentException){}}
   r.Dispose();policyRequest=null;policyBusy=false;policyJob=null;
   if(document==null||document.is_production_document||document.allow_publish||string.IsNullOrWhiteSpace(document.version)||document.version.Length>128||string.IsNullOrWhiteSpace(document.terms)||string.IsNullOrWhiteSpace(document.privacy)){policyText="加载失败，请检查网络后重新加载。";policyVersion="";}
   else {policyText=privacy?document.privacy:document.terms;policyVersion=privacy&&!string.IsNullOrEmpty(document.privacy_version)?document.privacy_version:document.version;}
   DrawPolicy();
  }
 }
}
