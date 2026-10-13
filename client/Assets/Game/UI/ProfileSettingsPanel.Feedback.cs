using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
namespace CivilizationReset {
 public sealed partial class ProfileSettingsPanel {
  [Serializable] sealed class FeedbackDevice {public string platform,os;}
  [Serializable] sealed class FeedbackPayload {public string category,text,match_id,error_id;public int client_build=1;public FeedbackDevice device_summary;}
  [Serializable] sealed class FeedbackReceipt {public FeedbackData data;}
  [Serializable] sealed class FeedbackData {public string feedback_id,status,scope;}
  static readonly string[] FeedbackCategories={"login","performance","match","non_payment","content","other"};
  static readonly string[] FeedbackNames={"登录","卡顿","对局异常","支付外问题","内容","其他"};
  bool feedbackOpen,feedbackBusy,feedbackSent,feedbackPending;int feedbackCategory=5,feedbackGeneration;string feedbackDraft="",feedbackStatus="请描述问题，不要填写密码或令牌。",feedbackKey,feedbackBody;InputField feedbackInput;Text feedbackCount,feedbackNotice;Button feedbackSubmit;UnityWebRequest feedbackRequest;Coroutine feedbackJob;
  public static int FeedbackLength(string text){int n=0;text=text??"";for(int i=0;i<text.Length;i++){if(char.IsHighSurrogate(text[i])&&i+1<text.Length&&char.IsLowSurrogate(text[i+1]))i++;n++;}return n;}
  public static bool ValidFeedback(string value,int category){if(category<0||category>=FeedbackCategories.Length||string.IsNullOrWhiteSpace(value)||FeedbackLength(value)>500)return false;for(int i=0;i<value.Length;i++){char c=value[i];if(c<32&&c!='\n'&&c!='\t')return false;if(char.IsHighSurrogate(c)){if(i+1>=value.Length||!char.IsLowSurrogate(value[i+1]))return false;i++;}else if(char.IsLowSurrogate(c))return false;}return true;}
  void OpenFeedback(){feedbackOpen=true;DrawFeedback();}
  void CloseFeedback(){CancelFeedback();feedbackOpen=false;Build();}
  void CancelFeedback(){feedbackGeneration++;if(feedbackRequest!=null){feedbackRequest.Abort();feedbackRequest.Dispose();feedbackRequest=null;}if(feedbackJob!=null){StopCoroutine(feedbackJob);feedbackJob=null;}if(feedbackBusy)feedbackStatus="提交结果尚未确认，可重试查询同一次提交。";feedbackBusy=false;}
  void DrawFeedback(){
   foreach(Transform child in panel){child.gameObject.SetActive(false);Destroy(child.gameObject);}training=null;float w=panel.rect.width,h=panel.rect.height;
   Label("Feedback title",panel,"问题反馈",64,24,w-128,42,26);feedbackNotice=Label("Feedback status",panel,feedbackStatus,32,70,w-64,65,16);
   var view=Rect("Feedback viewport",panel,32,140,w-64,Mathf.Max(50,h-205));view.gameObject.AddComponent<RectMask2D>();view.gameObject.AddComponent<Image>().color=Color.clear;var scroll=view.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.viewport=view;var rows=Rect("Feedback rows",view,0,0,w-64,375);scroll.content=rows;float width=w-64,bw=(width-16)/3;
   for(int i=0;i<6;i++){int selected=i;var b=Button(rows,FeedbackNames[i],(i%3)*(bw+8),(i/3)*52,bw,()=>{feedbackCategory=selected;DrawFeedback();});b.interactable=!feedbackBusy&&!feedbackSent&&!feedbackPending;if(i==feedbackCategory)b.GetComponentInChildren<Text>().color=new Color(.65f,.3f,0);}
   Label("Feedback hint",rows,"正文（最多500字） · 可上下滚动",0,108,width,32,17);
   var input=Rect("Feedback input",rows,0,146,width,150);input.gameObject.AddComponent<Image>().color=new Color(.93f,.96f,1);
   var text=Label("Text",input,"",10,8,width-20,134,18);text.alignment=TextAnchor.UpperLeft;text.verticalOverflow=VerticalWrapMode.Truncate;text.supportRichText=false;
   feedbackInput=input.gameObject.AddComponent<InputField>();feedbackInput.textComponent=text;feedbackInput.lineType=InputField.LineType.MultiLineNewline;feedbackInput.characterLimit=1000;feedbackInput.SetTextWithoutNotify(feedbackDraft);feedbackInput.interactable=!feedbackBusy&&!feedbackSent&&!feedbackPending;
   feedbackCount=Label("Feedback count",rows,FeedbackLength(feedbackDraft)+" / 500",0,302,width,32,16);feedbackInput.onValueChanged.AddListener(v=>{feedbackDraft=v;feedbackStatus="请描述问题，不要填写密码或令牌。";if(feedbackNotice)feedbackNotice.text=feedbackStatus;feedbackCount.text=FeedbackLength(v)+" / 500";});
   Label("Feedback scope",rows,"仅提交平台和系统信息，不自动上传日志或截图。",0,338,width,36,15);
   Button(panel,"返回设置",32,h-56,(w-76)/2,CloseFeedback);feedbackSubmit=Button(panel,feedbackSent?"已接收":"提交反馈",(w+12)/2,h-56,(w-76)/2,SubmitFeedback);feedbackSubmit.interactable=!feedbackBusy&&!feedbackSent;
  }
  void SubmitFeedback(){
   if(feedbackBusy||feedbackSent)return;
   if(feedbackPending){feedbackBusy=true;feedbackStatus="正在重试原提交…";DrawFeedback();feedbackJob=StartCoroutine(SendFeedback());return;}
   if(!ValidFeedback(feedbackDraft,feedbackCategory)){feedbackStatus="请填写1至500字；不能包含非法控制字符。";DrawFeedback();return;}
   if(!string.IsNullOrEmpty(client.SessionToken)&&feedbackDraft.Contains(client.SessionToken)||System.Text.RegularExpressions.Regex.IsMatch(feedbackDraft,@"(?i)(bearer\s+|(?:access_token|refresh_token|authorization)\s*[""']?\s*[:=])")){feedbackStatus="请移除正文中的登录凭证后再提交。";DrawFeedback();return;}
   var data=new FeedbackPayload{category=FeedbackCategories[feedbackCategory],text=feedbackDraft,device_summary=new FeedbackDevice{platform=Application.platform.ToString(),os=SystemInfo.operatingSystem}};
   string body=JsonUtility.ToJson(data).Replace("\"match_id\":\"\"","\"match_id\":null").Replace("\"error_id\":\"\"","\"error_id\":null");if(body!=feedbackBody){feedbackBody=body;feedbackKey=Guid.NewGuid().ToString("N");}
   feedbackPending=true;feedbackBusy=true;feedbackStatus="正在提交，请稍候…";DrawFeedback();feedbackJob=StartCoroutine(SendFeedback());
  }
  IEnumerator SendFeedback(){int stamp=feedbackGeneration;string url,account=DevelopmentIdentity.AccountId;
   if(!ServiceEndpoint.TryUrl("/v1/feedback",out url)){feedbackBusy=false;feedbackStatus="服务地址不可用，草稿已保留。";DrawFeedback();yield break;}
   var r=new UnityWebRequest(url,"POST");feedbackRequest=r;r.timeout=8;r.redirectLimit=0;r.downloadHandler=new DownloadHandlerBuffer();r.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(feedbackBody));r.SetRequestHeader("Content-Type","application/json");r.SetRequestHeader("Idempotency-Key",feedbackKey);
   yield return DevelopmentSession.Ready(client.SessionToken);if(stamp!=feedbackGeneration||account!=DevelopmentIdentity.AccountId)yield break;DevelopmentSession.Authorize(r,client.SessionToken);yield return DesktopTransport.Send(r);if(stamp!=feedbackGeneration||account!=DevelopmentIdentity.AccountId)yield break;DevelopmentSession.Observe(r,client.SessionToken);
   FeedbackReceipt receipt=null;if(r.responseCode==200){try{receipt=JsonUtility.FromJson<FeedbackReceipt>(r.downloadHandler.text);}catch(ArgumentException){}}
   long code=r.responseCode;r.Dispose();feedbackRequest=null;feedbackJob=null;feedbackBusy=false;
   if(receipt!=null&&receipt.data!=null&&receipt.data.status=="received"&&receipt.data.scope=="development"&&System.Text.RegularExpressions.Regex.IsMatch(receipt.data.feedback_id??"",@"\A[a-f0-9]{32}\z")){feedbackSent=true;feedbackPending=false;feedbackDraft="";feedbackStatus="开发服务已接收\n编号："+receipt.data.feedback_id;}
   else feedbackStatus=code==400?"内容或设备信息不符合要求，请检查后重试。":code==409?"原提交编号冲突，已停止编辑；请保留当前窗口并联系支持。":"提交未确认，正文已锁定；再次提交只重试原请求。";
   if(code==400){feedbackPending=false;feedbackKey=null;feedbackBody=null;}
   if(feedbackOpen)DrawFeedback();
  }
 }
}
