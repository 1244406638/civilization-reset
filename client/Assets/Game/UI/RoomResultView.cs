using UnityEngine;

namespace CivilizationReset {
 // Presentation only: previews never grant or display committed rewards.
 public sealed class RoomResultView {
  public enum Action { None, Retry, Leave }
  public sealed class Model {
   public RoomGameplay.ResultPreview Result;
   public bool Committed, Development, Querying, Busy, Failed;
   public string Coins, Message;
   public int Contribution;
   public string Title=>!Committed?(Failed?"结算查询失败":"结算处理中"):Result?.outcome=="victory"?"胜利条件已达成":Result?.outcome=="survived_unqualified"?"未达成胜利条件":Result?.outcome=="aborted"?"对局已作废":"本局已淘汰";
   public string Explanation=>!Committed?(Failed?"暂时无法确认结果，请重试。奖励不会在本地补算。":"服务器正在处理结果。可返回大厅，稍后查看到账通知。"):Result?.outcome=="victory"?"存活到结束，并已提交个人目标。":Result?.outcome=="survived_unqualified"?"你存活到了结束，但个人目标尚未提交验收。":Result?.outcome=="aborted"?"本局不发放胜利奖励；资格补偿以服务器记录为准。":"本局未获胜；合法任务成绩仍计入综合分。";
   public string CoinText=>Committed?(Coins??"—"):"待确认";
   public string CodexText=>!Committed?"待确认":Result?.proposed_codex_unlocks==null||Result.proposed_codex_unlocks.Length==0?"无新增":string.Join("、",Result.proposed_codex_unlocks);
  }
  Texture2D background,panel,normal,pressed;
  Vector2 scroll;
  static readonly Color Ink=new Color(.06f,.2f,.34f);
  void Load(){if(panel)return;background=Content.ContentAssets.Load<Texture2D>("UI06/bg_lobby_museum");panel=Content.ContentAssets.Load<Texture2D>("UI06/panel_celestial");normal=Content.ContentAssets.Load<Texture2D>("UI06/btn_secondary_normal");pressed=Content.ContentAssets.Load<Texture2D>("UI06/btn_secondary_pressed");}
  public static Rect PanelRect(float w,float h)=>new Rect(Mathf.Max(8,(w-1060)/2),12,Mathf.Min(w-16,1060),h-24);
  public static Rect FooterRect(Rect p)=>new Rect(p.x+32,p.yMax-128,p.width-64,52);
  public Action Draw(float width,float height,Font font,Model m){
   Load();var color=GUI.color;bool enabled=GUI.enabled;Action action=Action.None;
   try{
    GUI.color=Color.white;if(background)GUI.DrawTexture(new Rect(0,0,width,height),background,ScaleMode.ScaleAndCrop);
    GUI.color=new Color(0,0,0,.55f);GUI.DrawTexture(new Rect(0,0,width,height),Texture2D.whiteTexture);GUI.color=Color.white;
    var p=PanelRect(width,height);Nine(p);bool compact=height<500;float inset=compact?36:60;
    var title=new GUIStyle(GUI.skin.label){font=Content.ContentAssets.Load<Font>("GameUI/PrototypeChineseBold")??font,fontSize=compact?25:34,alignment=TextAnchor.MiddleCenter,wordWrap=true,normal={textColor=Ink}};
    bool large=SettingsRuntime.LargeText;
    var text=new GUIStyle(GUI.skin.label){font=font,fontSize=large?24:compact?16:21,wordWrap=true,normal={textColor=Ink}};
    var small=new GUIStyle(text){fontSize=large?22:compact?16:18,alignment=TextAnchor.MiddleCenter};
    GUI.Label(new Rect(p.x+inset,p.y+32,p.width-2*inset,38),m.Title,title);
    float explanationHeight=Mathf.Max(compact?38:52,small.CalcHeight(new GUIContent(m.Explanation),p.width-2*inset));
    GUI.Label(new Rect(p.x+inset,p.y+70,p.width-2*inset,explanationHeight),m.Explanation,small);
    float bodyTop=p.y+Mathf.Max(compact?112:138,70+explanationHeight+4);
    var footer=FooterRect(p);var area=new Rect(p.x+inset,bodyTop,p.width-2*inset,footer.y-bodyTop-12);
    GUILayout.BeginArea(area);scroll=GUILayout.BeginScrollView(scroll,false,false);
    GUILayout.Label(m.Committed?(m.Development?"开发对局 · 测试账本已处理":"服务器结算已完成"):"奖励尚未到账",text);
    GUILayout.Space(8);
    var result=m.Result;var score=result?.score_breakdown;
    GUILayout.Label((m.Committed?"本局综合分":"预览综合分")+"  "+(score==null?"—":result.score+" / 100"),title);
    if(score!=null){
     GUILayout.Label("胜利  "+score.victory+"    目标验收  "+score.objective,text);
     GUILayout.Label("公共任务  "+score.public_task+"    带出记忆  "+score.memory+"    巧妙操作  "+score.trick,text);
    }
    GUILayout.Space(16);
    GUILayout.Label((m.Development?"测试收藏币":"收藏币")+"    "+m.CoinText,text);
    GUILayout.Label("新增图鉴    "+m.CodexText,text);
    GUILayout.Label("全服贡献    "+(m.Committed?m.Contribution.ToString():"待确认"),text);
    if(!string.IsNullOrEmpty(m.Message)){GUILayout.Space(12);GUILayout.Label(m.Message,text);}
    GUILayout.Space(8);GUILayout.EndScrollView();GUILayout.EndArea();
    var button=new GUIStyle(GUI.skin.button){font=Content.ContentAssets.Load<Font>("GameUI/PrototypeChineseBold")??font,fontSize=large?24:compact?18:22,wordWrap=true,alignment=TextAnchor.MiddleCenter,padding=new RectOffset(20,20,4,4)};
    button.normal.background=button.hover.background=normal;button.active.background=pressed;button.normal.textColor=button.hover.textColor=button.active.textColor=Ink;
    float bw=Mathf.Min(288,(footer.width-16)/2),bh=Mathf.Max(44,Mathf.Min(compact?48:54,bw/4.5f));float left=p.center.x-bw-8;
    GUI.enabled=!m.Busy&&!m.Querying;if(GUI.Button(new Rect(left,footer.y,bw,bh),m.Querying?"正在查询…":m.Failed?"重试查询":"刷新结果",button))action=Action.Retry;
    GUI.enabled=!m.Busy;if(GUI.Button(new Rect(p.center.x+8,footer.y,bw,bh),"返回大厅",button))action=Action.Leave;
    GUI.enabled=enabled;GUI.Label(new Rect(p.x+inset,p.yMax-73,p.width-2*inset,large?36:22),compact?"奖励自动入账 · 无需重复领取":"奖励由服务器自动处理，查看和刷新不会重复领取。",small);
   }finally{GUI.color=color;GUI.enabled=enabled;}
   return action;
  }
  void Nine(Rect r){
   if(!panel){GUI.color=new Color(.94f,.97f,1);GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;return;}
   float border=Mathf.Min(70,r.height/5);float[] x={r.x,r.x+border,r.xMax-border,r.xMax},y={r.y,r.y+border,r.yMax-border,r.yMax};
   float[] u={0,300f/panel.width,1-320f/panel.width,1},v={1,1-240f/panel.height,220f/panel.height,0};
   for(int a=0;a<3;a++)for(int b=0;b<3;b++)GUI.DrawTextureWithTexCoords(new Rect(x[a],y[b],x[a+1]-x[a],y[b+1]-y[b]),panel,new Rect(u[a],v[b+1],u[a+1]-u[a],v[b]-v[b+1]),true);
  }
 }
}
