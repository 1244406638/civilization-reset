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
  MonoBehaviour owner;string token,week,error;int cursor;bool busy,rules,options;WeeklyRanking data;UnityWebRequest request;Font font;Sprite plate,buttonArt;Vector2 screen;
  public static WeeklyRankingPanel Open(MonoBehaviour owner,string token){var existing=FindObjectOfType<WeeklyRankingPanel>();if(existing)return existing;var go=new GameObject("Weekly ranking",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));var p=go.AddComponent<WeeklyRankingPanel>();p.owner=owner;p.token=token;p.Initialize();p.StartCoroutine(p.Load());return p;}
  void Initialize(){var c=GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=110;font=Content.ContentAssets.Load<Font>("GameUI/PrototypeChinese");plate=Art("panel_celestial",new Vector4(300,240,320,220));buttonArt=Art("btn_secondary_normal",Vector4.zero);Draw();}
  Sprite Art(string id,Vector4 border){var t=Content.ContentAssets.Load<Texture2D>("UI06/"+id);return Sprite.Create(t,new Rect(0,0,t.width,t.height),new Vector2(.5f,.5f),400,0,SpriteMeshType.FullRect,border);}
  RectTransform Box(string name,Transform parent,float x,float y,float w,float h){var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;}
  Text Label(Transform parent,string name,string value,float x,float y,float w,float h,int size=19){var t=Box(name,parent,x,y,w,h).gameObject.AddComponent<Text>();t.font=font;t.fontSize=size;t.text=value;t.supportRichText=false;t.raycastTarget=false;t.color=new Color(.06f,.2f,.34f);t.alignment=TextAnchor.MiddleLeft;return t;}
  Button Action(Transform parent,string name,float x,float y,float w,System.Action pressed,bool allowed=true){float bw=Mathf.Min(w,240);var r=Box(name,parent,x+(w-bw)/2,y,bw,44);var art=r.gameObject.AddComponent<Image>();art.sprite=buttonArt;art.preserveAspect=true;var b=r.gameObject.AddComponent<Button>();b.interactable=allowed&&!busy;b.onClick.AddListener(()=>pressed());Label(r,"Caption",name,12,0,bw-24,44,17).alignment=TextAnchor.MiddleCenter;return b;}
  void Draw(){
   foreach(Transform child in transform){child.gameObject.SetActive(false);Destroy(child.gameObject);}screen=new Vector2(Screen.width,Screen.height);
   var safe=Screen.safeArea;float w=Mathf.Min(1000,safe.width-24),h=Mathf.Min(720,safe.height-32);var shade=Box("Shade",transform,0,0,Screen.width,Screen.height).gameObject.AddComponent<Image>();shade.color=new Color(0,0,0,.7f);
   var panel=Box("Panel",transform,safe.x+(safe.width-w)/2,Screen.height-safe.yMax+(safe.height-h)/2,w,h);var bg=panel.gameObject.AddComponent<Image>();bg.sprite=plate;bg.type=Image.Type.Sliced;
   Label(panel,"Title",data?.scope=="development"?"内测周综合排行榜":"同世界周综合排行榜",65,20,w-130,35,23).alignment=TextAnchor.MiddleCenter;
   var viewport=Box("Viewport",panel,30,60,w-60,Mathf.Max(55,h-156));viewport.gameObject.AddComponent<RectMask2D>();viewport.gameObject.AddComponent<Image>().color=Color.clear;var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.viewport=viewport;
   bool compact=h<500;float width=w-60;int count=data?.entries?.Length??0;var body=Box("Rows",viewport,0,0,width,rules?620:220+count*68);scroll.content=body;
   Label(body,"Week",data!=null?data.Range():"由服务器读取当前周…",0,0,width,30,18);
   Label(body,"Updated",data!=null?(data.scope=="development"?"内测成绩 · 实时读取":"成绩更新："+WeeklyRanking.Stamp(data.updated_at))+" · 查询："+WeeklyRanking.Stamp(data.generated_at):"",0,30,width,30,15);
   float pw=(width-16)/3;float rowStart;
   if(rules){
    Action(body,"返回榜单",0,65,width,()=>{rules=false;options=false;Draw();});rowStart=114;
   }else if(compact&&!options){
    Action(body,"上一页",0,65,pw,()=>Select(week,Math.Max(0,cursor-20)),cursor>0);
    Action(body,"下一页",pw+8,65,pw,()=>Select(week,data.next_cursor),data!=null&&data.next_cursor>0);
    Action(body,"查询选项",2*(pw+8),65,pw,()=>{options=true;Draw();});rowStart=112;
   }else{
    float bw=(width-24)/4;Action(body,"上一周",0,65,bw,()=>ChangeWeek(-7),data!=null);Action(body,"下一周",bw+8,65,bw,()=>ChangeWeek(7),data!=null&&string.CompareOrdinal(data.week_key,data.current_week_key)<0);Action(body,"本周",2*(bw+8),65,bw,()=>Select(null,0));Action(body,"刷新",3*(bw+8),65,bw,()=>Select(week,cursor));
    Action(body,compact?"返回榜单":"上一页",0,115,pw,()=>{if(compact){options=false;rules=false;Draw();}else Select(week,Math.Max(0,cursor-20));},compact||cursor>0);
    Action(body,"下一页",pw+8,115,pw,()=>Select(week,data.next_cursor),data!=null&&data.next_cursor>0);Action(body,rules?"返回榜单":"计分规则",2*(pw+8),115,pw,()=>{rules=!rules;Draw();});rowStart=210;
   }
   string state=busy?"正在读取…":error??(data!=null&&count==0?(data.scope=="development"?"本周还没有内测成绩":"本周还没有正式成绩"):data!=null?"前100名 · 当前 "+(cursor+1)+"—"+(cursor+count):"");
   if(!rules&&(!compact||options))Label(body,"Status",state,0,162,width,44,16);
   else if(!rules&&(busy||error!=null||count==0))Label(body,"Status",state,0,rowStart,width,44,16);
   if(rules){var ruleText=Label(body,"Rules",data?.scope=="development"?Rules.Replace("正式对局","内测对局")+"\n内测成绩独立保存，不进入正式排行榜。":Rules,0,rowStart,width,390,19);ruleText.alignment=TextAnchor.UpperLeft;ruleText.horizontalOverflow=HorizontalWrapMode.Wrap;float length=ruleText.preferredHeight+20;ruleText.rectTransform.sizeDelta=new Vector2(width,length);body.sizeDelta=new Vector2(width,rowStart+length);}
   else if(data!=null)for(int i=0;i<count;i++)Row(body,data.entries[i],rowStart+i*68,width);
   string mine=data==null?"本人名次：待查询":data.self==null?"本人：本周暂无成绩":"本人 第"+data.self.rank+"名 · "+data.self.total_score+"分 · "+data.self.victory_count+"胜";Label(panel,"Self",mine,40,h-94,w-80,32,17);
   // Closing never depends on a successful network request.
   var close=Action(panel,"返回大厅",32,h-58,w-64,()=>Destroy(gameObject));close.interactable=true;
  }
  void Row(Transform parent,WeeklyRanking.Entry e,float y,float width){var row=Box("Rank "+e.rank,parent,0,y,width,62);row.gameObject.AddComponent<Image>().color=new Color(.86f,.92f,.98f,.75f);Label(row,"Rank",e.rank.ToString(),6,0,44,62,20);
   string avatar=e.avatar_summary?.base_avatar_id;var texture=avatar=="appearance_female_01"?Content.ContentAssets.Load<Texture2D>("UI06/portrait_thumb_female"):avatar=="appearance_male_01"?Content.ContentAssets.Load<Texture2D>("UI06/portrait_thumb_male"):null;
   if(texture){var image=Box("Avatar",row,48,5,46,52).gameObject.AddComponent<RawImage>();image.texture=texture;}else Label(row,"Avatar unavailable","—",48,0,46,62);
   Label(row,"Name",e.display_name,104,0,Mathf.Max(60,width-254),62,20);Label(row,"Score",e.total_score+"分 · "+e.victory_count+"胜",width-144,0,138,62,18);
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
  void OnDestroy(){if(request!=null)request.Abort();if(plate)Destroy(plate);if(buttonArt)Destroy(buttonArt);}
 }
}
