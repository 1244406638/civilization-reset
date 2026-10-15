using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
namespace CivilizationReset {
 [Serializable] public sealed class WeeklyRanking {
  [Serializable] public sealed class Avatar {public string base_avatar_id,outfit_id,head,back;}
  [Serializable] public sealed class Entry {public int rank,total_score,victory_count,public_task_score;public string player_id,display_name;public Avatar avatar_summary;public bool Valid(){return rank>0&&!string.IsNullOrEmpty(player_id)&&!string.IsNullOrEmpty(display_name)&&total_score>=0&&total_score<=1000&&victory_count>=0&&victory_count<=10&&public_task_score>=0&&public_task_score<=200;}}
  public string scope,week_key,current_week_key,score_rule_version;public long updated_at,generated_at,week_start_at,week_end_at;public Entry[] entries;public Entry self;public int next_cursor;
  public bool Valid(string requestedWeek,int cursor){
   DateTime day,current;if(!Monday(week_key,out day)||!Monday(current_week_key,out current)||!string.IsNullOrEmpty(requestedWeek)&&week_key!=requestedWeek||string.IsNullOrEmpty(score_rule_version)||entries==null||entries.Length>20||generated_at<=0||week_end_at-week_start_at!=604800000L)return false;
   var ids=new HashSet<string>();for(int i=0;i<entries.Length;i++)if(entries[i]==null||!entries[i].Valid()||entries[i].rank!=cursor+i+1||entries[i].rank>100||!ids.Add(entries[i].player_id))return false;
   if(next_cursor!=0&&(next_cursor!=cursor+entries.Length||next_cursor<=cursor||next_cursor>=100))return false;
   if(self!=null&&self.rank==0&&string.IsNullOrEmpty(self.player_id)&&self.total_score==0&&self.victory_count==0&&self.public_task_score==0)self=null;
   return self==null||self.Valid();
  }
  public static bool Monday(string value,out DateTime date){return DateTime.TryParseExact(value,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out date)&&date.DayOfWeek==DayOfWeek.Monday;}
  public string Range(){DateTime d;if(!Monday(week_key,out d))return "周范围不可用";return d.ToString("yyyy.MM.dd")+" — "+d.AddDays(6).ToString("yyyy.MM.dd")+"（北京时间）";}
  public static string Stamp(long value){try{return value<=0?"暂无成绩":DateTimeOffset.FromUnixTimeMilliseconds(value).ToOffset(TimeSpan.FromHours(8)).ToString("MM-dd HH:mm:ss");}catch{return "时间不可用";}}
 }
 public sealed class WeeklyRankingPanel:MonoBehaviour {
  [Serializable] sealed class Envelope {public WeeklyRanking data;public string code;}
  public const string Rules="本周最佳10场正式对局，总分最高1000。训练、机器人、作废局不计；贡献资格用完仍可上榜。\n\n选局顺序：单局分数、胜利、公共任务分降序；开始时间、对局ID升序。\n\n排名顺序：总分、胜局数、公共任务分降序；达成时间、玩家ID升序。三项排序值没变，达成时间不刷新。\n\n北京时间每周一00:00换周，以开局时间归属。不同计分规则版本分开统计。分数仅由服务器结算。";
  MonoBehaviour owner;string token,week,error;int cursor;bool busy,rules,options;WeeklyRanking data;UnityWebRequest request;Font font,boldFont;Sprite plate,buttonArt,rowArt,primaryArt;Vector2 screen;
  public static WeeklyRankingPanel Open(MonoBehaviour owner,string token){var existing=FindObjectOfType<WeeklyRankingPanel>();if(existing)return existing;var go=new GameObject("Weekly ranking",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));var p=go.AddComponent<WeeklyRankingPanel>();p.owner=owner;p.token=token;p.Initialize();p.StartCoroutine(p.Load());return p;}
  void Initialize(){var c=GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=110;font=Content.ContentAssets.Load<Font>("GameUI/LobbyChineseRegular")??Content.ContentAssets.Load<Font>("GameUI/PrototypeChinese");boldFont=Content.ContentAssets.Load<Font>("GameUI/PrototypeChineseBold")??font;plate=Art("panel_celestial",new Vector4(300,240,320,220));buttonArt=Art("btn_secondary_normal",Vector4.zero);rowArt=Art("era_row",new Vector4(80,20,80,20));primaryArt=Art("btn_compact_normal",Vector4.zero);Draw();}
  Sprite Art(string id,Vector4 border){var t=Content.ContentAssets.Load<Texture2D>("UI06/"+id);return Sprite.Create(t,new Rect(0,0,t.width,t.height),new Vector2(.5f,.5f),400,0,SpriteMeshType.FullRect,border);}
  RectTransform Box(string name,Transform parent,float x,float y,float w,float h){var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;}
  Text Label(Transform parent,string name,string value,float x,float y,float w,float h,int size=19){var t=Box(name,parent,x,y,w,h).gameObject.AddComponent<Text>();t.font=font;t.fontSize=size;t.text=value;t.supportRichText=false;t.raycastTarget=false;t.color=new Color(.06f,.2f,.34f);t.alignment=TextAnchor.MiddleLeft;return t;}
  Button Action(Transform parent,string name,float x,float y,float w,System.Action pressed,bool allowed=true){float bw=Mathf.Min(w,240);var r=Box(name,parent,x+(w-bw)/2,y,bw,44);r.pivot=new Vector2(.5f,.5f);r.anchoredPosition+=new Vector2(bw/2,-22);var art=r.gameObject.AddComponent<Image>();art.sprite=buttonArt;art.preserveAspect=true;var b=r.gameObject.AddComponent<Button>();b.interactable=allowed&&!busy;b.onClick.AddListener(()=>pressed());Label(r,"Caption",name,12,0,bw-24,44,18).alignment=TextAnchor.MiddleCenter;return b;}
  void Draw(){
   foreach(Transform child in transform){child.gameObject.SetActive(false);Destroy(child.gameObject);}screen=new Vector2(Screen.width,Screen.height);
   var safe=Screen.safeArea;bool compact=safe.width<900||safe.height<600;
   float w=compact?safe.width-24:Mathf.Min(1040,safe.width*.64f),h=compact?safe.height-24:Mathf.Min(820,safe.height*.86f);
   var shade=Box("Shade",transform,0,0,Screen.width,Screen.height).gameObject.AddComponent<Image>();shade.color=new Color(.02f,.07f,.12f,.55f);
   var panel=Box("Panel",transform,safe.x+(safe.width-w)/2,Screen.height-safe.yMax+(safe.height-h)/2,w,h);var bg=panel.gameObject.AddComponent<Image>();bg.sprite=plate;bg.type=Image.Type.Sliced;
   float inset=compact?30:64,width=w-2*inset,top=compact?28:64;
   var title=Label(panel,"Title",data?.scope=="development"?"综合排行榜 · 内测周榜":"综合排行榜 · 同世界周榜",inset,top-6,width,48,compact?23:30);title.alignment=TextAnchor.MiddleCenter;title.font=boldFont;
   Label(panel,"Week",data!=null?data.Range():"正在读取服务器当前周…",inset,top+38,width,28,compact?16:18).alignment=TextAnchor.MiddleCenter;
   float nav=top+68,bw=(width-16)/3;
   if(rules){Action(panel,"返回榜单",inset,nav,width,()=>{rules=false;options=false;Draw();});}
   else if(options){Action(panel,"上一周",inset,nav,bw,()=>ChangeWeek(-7),data!=null);Action(panel,"下一周",inset+bw+8,nav,bw,()=>ChangeWeek(7),data!=null&&string.CompareOrdinal(data.week_key,data.current_week_key)<0);Action(panel,"返回榜单",inset+2*(bw+8),nav,bw,()=>{options=false;Draw();});}
   else {Action(panel,"上一页",inset,nav,bw,()=>Select(week,Math.Max(0,cursor-20)),cursor>0);Action(panel,"下一页",inset+bw+8,nav,bw,()=>Select(week,data.next_cursor),data!=null&&data.next_cursor>0);Action(panel,"查询选项",inset+2*(bw+8),nav,bw,()=>{options=true;Draw();});}
   float y=nav+48,bottom=compact?88:126;
   var viewport=Box("Viewport",panel,inset,y,width,Mathf.Max(45,h-y-bottom));viewport.gameObject.AddComponent<RectMask2D>();viewport.gameObject.AddComponent<Image>().color=Color.clear;var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.viewport=viewport;
   int count=data?.entries?.Length??0;float stride=compact?64:84;var body=Box("Rows",viewport,0,0,width,Mathf.Max(viewport.rect.height,count*stride));scroll.content=body;
   if(rules){var text=Label(body,"Rules",data?.scope=="development"?Rules.Replace("正式对局","内测对局")+"\n内测成绩独立保存，不进入正式排行榜。":Rules,0,0,width,400,compact?16:19);text.alignment=TextAnchor.UpperLeft;text.horizontalOverflow=HorizontalWrapMode.Wrap;text.rectTransform.sizeDelta=new Vector2(width,text.preferredHeight+16);body.sizeDelta=text.rectTransform.sizeDelta;}
   else if(options){Action(body,"本周",0,0,bw,()=>Select(null,0));Action(body,"刷新",bw+8,0,bw,()=>Select(week,cursor));Action(body,"计分规则",2*(bw+8),0,bw,()=>{rules=true;Draw();});Label(body,"Updated",data==null?"查询当前周、历史周及计分规则":(data.scope=="development"?"内测成绩独立统计":"成绩更新："+WeeklyRanking.Stamp(data.updated_at))+"\n查询时间："+WeeklyRanking.Stamp(data.generated_at),0,50,width,56,16).alignment=TextAnchor.MiddleCenter;body.sizeDelta=new Vector2(width,116);}
   else if(busy||error!=null||count==0){Label(body,"Status",busy?"正在读取排行榜…":error??"本周还没有排行记录",12,8,width-24,64,18).alignment=TextAnchor.MiddleCenter;if(error!=null)Action(body,"重新加载",0,78,width,()=>Select(week,cursor));body.sizeDelta=new Vector2(width,132);}
   else for(int i=0;i<count;i++)Row(body,data.entries[i],i*stride,width,stride-6,compact);
   string mine=data==null?"我的排名：待查询":data.self==null?"我的排名：本周暂无成绩":"我的排名  "+data.self.rank+"     综合分 "+data.self.total_score+"     胜局 "+data.self.victory_count;
   var self=Label(panel,"Self",mine,inset,h-bottom+4,width,30,compact?16:18);self.alignment=TextAnchor.MiddleCenter;
   if(!compact)Label(panel,"UpdatedSummary",data==null?"成绩由服务器确认":data.scope=="development"?"内测成绩 · 与正式排行榜独立统计":"每周最佳10场 · 服务器结算成绩",inset,h-88,width,24,16).alignment=TextAnchor.MiddleCenter;
   var close=Action(panel,"返回大厅",(w-260)/2,h-58,260,()=>Destroy(gameObject));close.interactable=true;close.GetComponent<Image>().sprite=primaryArt;var caption=close.GetComponentInChildren<Text>();caption.color=Color.white;caption.font=boldFont;caption.fontSize=18;
  }
  void Row(Transform parent,WeeklyRanking.Entry e,float y,float width,float height,bool compact){
   var row=Box("Rank "+e.rank,parent,0,y,width,height);var plateImage=row.gameObject.AddComponent<Image>();plateImage.sprite=rowArt;plateImage.type=Image.Type.Sliced;plateImage.pixelsPerUnitMultiplier=.4f;
   float rankWidth=compact?36:48,portrait=compact?34:44,left=compact?28:36;
   var rank=Label(row,"Rank",e.rank.ToString("00"),left,0,rankWidth,height,compact?19:24);rank.font=boldFont;
   string avatar=e.avatar_summary?.base_avatar_id;var texture=avatar=="appearance_female_01"?Content.ContentAssets.Load<Texture2D>("UI06/portrait_thumb_female"):avatar=="appearance_male_01"?Content.ContentAssets.Load<Texture2D>("UI06/portrait_thumb_male"):null;
   if(texture){var image=Box("Avatar",row,left+rankWidth,(height-portrait)/2,portrait,portrait).gameObject.AddComponent<RawImage>();image.texture=texture;}
   float nameX=left+rankWidth+portrait+12,scoreWidth=compact?136:164;
   var name=Label(row,"Name",e.display_name,nameX,0,Mathf.Max(40,width-nameX-scoreWidth-48),height,compact?18:22);name.fontStyle=FontStyle.Normal;name.horizontalOverflow=HorizontalWrapMode.Wrap;name.resizeTextForBestFit=true;name.resizeTextMinSize=16;name.resizeTextMaxSize=compact?18:22;
   var score=Label(row,"Score",e.total_score+"分 · "+e.victory_count+"胜",width-scoreWidth-36,0,scoreWidth,height,compact?17:20);score.alignment=TextAnchor.MiddleRight;score.horizontalOverflow=HorizontalWrapMode.Overflow;
  }
  void ChangeWeek(int days){DateTime d;if(data!=null&&WeeklyRanking.Monday(data.week_key,out d)){try{Select(d.AddDays(days).ToString("yyyy-MM-dd"),0);}catch{}}}
  void Select(string selected,int offset){if(busy)return;week=selected;cursor=offset;data=null;rules=false;options=false;StartCoroutine(Load());}
  IEnumerator Load(){if(busy)yield break;busy=true;error=null;Draw();string path="/v1/leaderboards/overall?cursor="+cursor+"&limit=20"+(string.IsNullOrEmpty(week)?"":"&week_key="+week),url;
   if(!ServiceEndpoint.TryUrl(path,out url)){busy=false;error=ServiceEndpoint.ConfigurationError;Draw();yield break;}
   using(var r=UnityWebRequest.Get(url)){request=r;r.timeout=8;yield return DevelopmentSession.Ready(token);DevelopmentSession.Authorize(r,token);yield return DesktopTransport.Send(r);DevelopmentSession.Observe(r,token);request=null;
    WeeklyRanking next=null;try{if(r.responseCode==200)next=JsonUtility.FromJson<Envelope>(r.downloadHandler.text)?.data;}catch{}
    if(next!=null&&next.Valid(week,cursor)){data=next;week=next.week_key;}else {error=r.responseCode==401?"登录已过期，请重新登录。":r.responseCode==200?"排行数据格式异常，请刷新重试。":r.responseCode==0?"连接中断，请检查网络后刷新。":"排行服务暂不可用（HTTP "+r.responseCode+"），请刷新重试。";Debug.LogWarning("Weekly ranking failed: HTTP "+r.responseCode+", valid payload="+(next!=null&&next.Valid(week,cursor)));}
   }busy=false;Draw();
  }
  void Update(){if(!owner||!owner.isActiveAndEnabled){Destroy(gameObject);return;}if(screen!=new Vector2(Screen.width,Screen.height))Draw();if(Input.GetKeyDown(KeyCode.Escape))Destroy(gameObject);}
  void OnDestroy(){if(request!=null)request.Abort();if(plate)Destroy(plate);if(buttonArt)Destroy(buttonArt);if(rowArt)Destroy(rowArt);if(primaryArt)Destroy(primaryArt);}
 }
}
