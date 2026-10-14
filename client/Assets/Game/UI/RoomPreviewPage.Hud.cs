using UnityEngine;
namespace CivilizationReset {
 public sealed partial class RoomPreviewPage {
  GUIStyle RoomHudButton(int size){var style=new GUIStyle(GUI.skin.button){font=Content.ContentAssets.Load<Font>("GameUI/PrototypeChineseBold")??font,fontSize=size,wordWrap=true,alignment=TextAnchor.MiddleCenter,padding=new RectOffset(14,14,5,5)};var art=CivilizationReset.Content.ContentAssets.Load<Texture2D>("UI05/btn_secondary_normal");var pressed=CivilizationReset.Content.ContentAssets.Load<Texture2D>("UI05/btn_secondary_pressed");style.normal.background=style.hover.background=art;style.active.background=pressed;style.normal.textColor=style.hover.textColor=style.active.textColor=new Color(.06f,.2f,.34f);return style;}
  void HudArt(Rect rect,string key){var art=mapView.Art(key);if(art)GUI.DrawTexture(rect,art,ScaleMode.StretchToFill);}
  GUIStyle HudText(int size,TextAnchor anchor=TextAnchor.MiddleLeft){return new GUIStyle(GUI.skin.label){font=font,fontSize=size,wordWrap=true,alignment=anchor,normal={textColor=Color.white},padding=new RectOffset(0,0,0,0)};}
  static Rect HudActionRect(float width,float height,bool attack){float diameter=height<500?72:104;return ActionRect(new Rect(width-16-diameter-(attack?diameter+16:0),height-diameter-24,diameter,diameter),width);}
  bool HudAction(Rect rect,string icon,string text,bool enabled){bool prior=GUI.enabled;GUI.enabled=enabled;var style=new GUIStyle(GUI.skin.button){normal={background=mapView.Art("action_ring_normal")},hover={background=mapView.Art("action_ring_normal")},active={background=mapView.Art("action_ring_pressed")},border=new RectOffset(0,0,0,0)};bool clicked=GUI.Button(rect,GUIContent.none,style);HudArt(new Rect(rect.x+rect.width*.29f,rect.y+rect.height*.23f,rect.width*.42f,rect.height*.42f),icon);GUI.enabled=prior;var label=HudText(18,TextAnchor.UpperCenter);label.normal.textColor=enabled?Color.white:new Color(.68f,.76f,.84f);HudShadow(new Rect(rect.x-15,rect.yMax-4,rect.width+30,38),text,label);return clicked;}
  static void HudShadow(Rect rect,string text,GUIStyle style){var color=style.normal.textColor;style.normal.textColor=new Color(.015f,.04f,.09f);GUI.Label(new Rect(rect.x+1,rect.y+1,rect.width,rect.height),text,style);style.normal.textColor=color;GUI.Label(rect,text,style);}
  static string HudTarget(string kind){switch(kind){case "submit":return "提交目标";case "survey":return "调查房间";case "public":return "公共任务";case "hide":return "进入藏匿";case "health":return "拾取生命";case "memory":return "拾取记忆";case "story":return "拾取收藏";default:return "拾取物品";}}
  bool HudCanInteract(){return !details&&!mapView.FullMap&&CanQueueInteraction();}
  bool HudCanAttack(){return !details&&!mapView.FullMap&&CanQueueAttack();}
  static Rect HudMiniMapArea(Rect rect){
   var available=new Rect(rect.x+10,rect.y+10,Mathf.Max(1,rect.width-20),Mathf.Max(1,rect.height-36));
   float scale=Mathf.Min(available.width/18000,available.height/10000);
   return new Rect(available.center.x-9000*scale,available.center.y-5000*scale,18000*scale,10000*scale);
  }
  void HudMiniMap(Rect rect){if(mapView.Map==null||mapView.State?.self==null)return;HudArt(rect,"minimap_frame");var own=mapView.State.self;var inner=HudMiniMapArea(rect);GUI.BeginGroup(inner);float sx=inner.width/18000,sy=inner.height/10000;float left=own.x-9000,bottom=own.y-5000;var color=GUI.color;
   foreach(var room in mapView.Map.rooms){GUI.color=new Color(.22f,.43f,.55f,.85f);GUI.DrawTexture(new Rect((room.x-left)*sx,inner.height-(room.y+room.h-bottom)*sy,room.w*sx,room.h*sy),Texture2D.whiteTexture);}
   foreach(var wall in mapView.Map.walls){GUI.color=new Color(.85f,.73f,.42f,.9f);GUI.DrawTexture(new Rect((wall.x-left)*sx,inner.height-(wall.y+wall.h-bottom)*sy,Mathf.Max(1,wall.w*sx),Mathf.Max(1,wall.h*sy)),Texture2D.whiteTexture);}
   foreach(var obstacle in mapView.Map.obstacles??new RoomMapView.Box[0]){GUI.color=new Color(.65f,.54f,.34f,1);GUI.DrawTexture(new Rect((obstacle.x-left)*sx,inner.height-(obstacle.y+obstacle.h-bottom)*sy,Mathf.Max(1,obstacle.w*sx),Mathf.Max(1,obstacle.h*sy)),Texture2D.whiteTexture);}
   foreach(var item in mapView.Gameplay?.items??new RoomGameplay.Point[0]){float x=(item.x-left)*sx,y=inner.height-(item.y-bottom)*sy;if(x<3||y<3||x>inner.width-3||y>inner.height-3)continue;GUI.color=item.kind=="memory"?Color.cyan:Color.white;GUI.DrawTexture(new Rect(x-2,y-2,4,4),Texture2D.whiteTexture);}
   foreach(var goal in mapView.Gameplay?.submit_points??new RoomGameplay.GoalPoint[0]){float x=(goal.x-left)*sx,y=inner.height-(goal.y-bottom)*sy;if(x<5||y<5||x>inner.width-5||y>inner.height-5)continue;GUI.color=new Color(.1f,.2f,.3f);GUI.DrawTexture(new Rect(x-5,y-5,10,10),Texture2D.whiteTexture);GUI.color=Color.white;GUI.DrawTexture(new Rect(x-3,y-3,6,6),Texture2D.whiteTexture);}
   foreach(var goal in mapView.Gameplay?.survey_points??new RoomGameplay.GoalPoint[0]){if(goal.completed)continue;float x=(goal.x-left)*sx,y=inner.height-(goal.y-bottom)*sy;if(x<3||y<3||x>inner.width-3||y>inner.height-3)continue;GUI.color=Color.yellow;GUI.DrawTexture(new Rect(x-3,y-3,6,6),Texture2D.whiteTexture);}
   GUI.color=new Color(1,.85f,.32f);GUI.DrawTexture(new Rect(inner.width/2-3,inner.height/2-3,6,6),Texture2D.whiteTexture);GUI.color=color;GUI.EndGroup();GUI.Label(new Rect(rect.x,rect.yMax-22,rect.width,20),"局部地图",HudText(16,TextAnchor.MiddleCenter));
  }
  private string heldTarget;private int heldSource;private bool releaseInteraction;
  private static bool NeedsHold(string kind){return kind=="public"||kind=="survey"||kind=="submit"||kind=="memory";}
  private void BeginHeldInteraction(int source){
   if(heldTarget!=null||releaseInteraction||!CanAct())return;
   var self=mapView.Gameplay.self;bool timed=self.hide_state=="none"&&self.interaction_remaining_ms<=0&&NeedsHold(self.context?.kind);
   string target=timed?self.context.id:null;QueueInteract();
   if(timed&&queuedAction!=null){heldTarget=target;heldSource=source;}
  }
  private void ReleaseHeldInteraction(){if(heldTarget!=null){releaseInteraction=true;heldSource=0;}}
  private void FlushInteractionRelease(){
   if(!releaseInteraction||!CanAct())return;
   queuedAction=JsonUtility.ToJson(new InteractAction{seq=++actionSeq,payload=new InteractPayload{target_id=heldTarget,phase="cancel"}});awaitingAction=true;
   heldTarget=null;releaseInteraction=false;
  }
  private void DrawHud(float width,float viewHeight,GUIStyle label,GUIStyle button,bool observing){
   if(width<180||mapView.Gameplay==null||mapView.Gameplay.self==null)return;
   var game=mapView.Gameplay;var self=game.self;bool compact=viewHeight<500;int textSize=compact?16:20;
   float playerWidth=Mathf.Min(300,width*.35f);var player=new Rect(12,6,playerWidth,74);HudArt(player,"hud_player");HudArt(new Rect(26,18,24,24),observing?"icon_skull":self.role=="pursuer"?"icon_attack":"icon_shield");
   GUI.Label(new Rect(58,13,playerWidth-58,32),observing?"已淘汰 · 观战":self.role=="pursuer"?"追击者":"求生者",HudText(textSize));
   for(int i=0;i<3;i++)HudArt(new Rect(30+i*26,49,16,20),i<self.health?"health_full":"health_empty");GUI.Label(new Rect(114,44,playerWidth-115,28),self.health+" / 3",HudText(16));
   float timerWidth=Mathf.Min(260,width*.3f);var timer=new Rect(Mathf.Max(playerWidth+24,(width-timerWidth)/2),6,timerWidth,74);HudArt(timer,"hud_step");
   int seconds=snapshot!=null&&snapshot.timeline!=null?Mathf.Max(0,Mathf.CeilToInt(snapshot.timeline.remaining_ms/1000)):0;
   GUI.Label(new Rect(timer.x+12,timer.y+6,timer.width-24,34),(seconds/60).ToString("00")+":"+(seconds%60).ToString("00"),HudText(compact?24:28,TextAnchor.MiddleCenter));
   string phase=game.frozen?"对局已冻结":seconds<=60?"终局追猎":seconds>280?"安全准备":"身份轮换 · 生存对局";
   GUI.Label(new Rect(timer.x+10,timer.y+42,timer.width-20,25),phase,HudText(16,TextAnchor.MiddleCenter));
   if(GUI.Button(new Rect(width-96,18,84,44),details?"收起":"详情",button))details=!details;
   var boss=game.boss_phase;string danger=boss==null?"":boss.scan_warning_ms>0?"Boss扫描预警 · "+Mathf.CeilToInt(boss.scan_warning_ms/1000)+"秒":boss.state=="enter"?"终局Boss正在入场":boss.state=="waiting"&&!string.IsNullOrEmpty(boss.candidate_id)?"终局Boss即将入场":"";
   if(danger.Length>0){var banner=new Rect(12,84,Mathf.Max(160,width-180),40);var previous=GUI.color;GUI.color=new Color(.3f,.05f,.03f,1);GUI.DrawTexture(banner,Texture2D.whiteTexture);GUI.color=previous;HudShadow(new Rect(banner.x+8,banner.y,banner.width-16,banner.height),danger,HudText(18,TextAnchor.MiddleCenter));}
   if(observing||mapView.FullMap)return;
   HudMiniMap(new Rect(width-(compact?114:168),132,compact?100:154,compact?100:138));
   float cardWidth=Mathf.Min(compact?258:340,width-24),cardHeight=compact?124:150;var card=new Rect(12,compact?130:142,cardWidth,cardHeight);HudArt(card,"hud_task");HudArt(new Rect(card.x+14,card.y+12,22,22),"icon_target");
   GUI.Label(new Rect(card.x+44,card.y+8,cardWidth-60,28),"个人目标 · 保持存活",HudText(textSize));
   GUI.Label(new Rect(card.x+16,card.y+36,cardWidth-32,cardHeight-65),RoomGameplay.ObjectiveText(self.objective,game.submit_points,seconds),HudText(compact?15:18));
   GUI.Label(new Rect(card.x+16,card.yMax-25,cardWidth-32,22),"随身记忆 "+self.memory+" · 公共进度 "+game.public_progress+" / 100",HudText(16));
   string status=!connected?"连接中断，操作已暂停":game.frozen?"对局结束，等待结算":self.stone_remaining_ms>0?"石化 "+(self.stone_remaining_ms/1000).ToString("0.0")+" 秒":self.hide_state=="hidden"?"正在藏匿":self.pending_attack?"攻击准备中":self.interaction_remaining_ms>0?"交互中 "+(self.interaction_remaining_ms/1000).ToString("0.0")+" 秒":actionMessage;
   int nearbyMemory=0;foreach(var item in game.items??new RoomGameplay.Point[0])if(item.kind=="memory")nearbyMemory++;
   if(connected&&!game.frozen&&self.stone_remaining_ms<=0&&self.hide_state=="none"&&!self.pending_attack&&self.interaction_remaining_ms<=0&&nearbyMemory>0&&actionMessage=="靠近藏匿柜、任务台或掉落物后交互。")status="附近记忆碎片 "+nearbyMemory+" 份 · 靠近后交互";
   var guidance=mapView.SubmissionGuide();
   if(guidance!=null&&connected&&!game.frozen&&self.alive&&self.stone_remaining_ms<=0&&self.hide_state=="none"&&!self.pending_attack&&self.interaction_remaining_ms<=0)status=guidance;
   if(game.warning!=null&&game.warning.effective_tick>0)status="身份即将轮换 · "+status;
   float statusWidth=Mathf.Max(80,width-(compact?400:560));var statusRect=new Rect((width-statusWidth)/2,viewHeight-(compact?116:94),statusWidth,compact?54:70);HudArt(statusRect,"tutorial_callout");GUI.Label(new Rect(statusRect.x+12,statusRect.y+7,statusRect.width-24,statusRect.height-14),status,HudText(compact?16:17));
   bool interact=HudCanInteract();
   string target=self.hide_state!="none"?"离开藏匿":self.interaction_remaining_ms>0?"取消交互":self.context==null||string.IsNullOrEmpty(self.context.id)?"靠近后交互":HudTarget(self.context.kind);
   var interactionRect=HudActionRect(width,viewHeight,false);
   bool timed=heldTarget!=null||NeedsHold(self.context?.kind)&&self.hide_state=="none"&&self.interaction_remaining_ms<=0;
   if(timed&&interact&&Event.current.type==EventType.MouseDown&&Event.current.button==0&&interactionRect.Contains(Event.current.mousePosition)){BeginHeldInteraction(2);Event.current.Use();}
   if(HudAction(interactionRect,"icon_hand",heldTarget!=null?"松开取消":timed?"长按"+(self.context?.kind=="public"?"任务":self.context?.kind=="survey"?"调查":self.context?.kind=="submit"?"提交":"拾取"):target,interact)&&!timed)QueueInteract();
   bool attack=HudCanAttack();
   if(self.role=="pursuer"&&HudAction(HudActionRect(width,viewHeight,true),"icon_attack",self.role!="pursuer"?"不可攻击":self.cooldown_remaining_ms>0?"冷却 "+(self.cooldown_remaining_ms/1000).ToString("0.0")+"s":"攻击",attack))QueueAttack();
  }
 }
}
