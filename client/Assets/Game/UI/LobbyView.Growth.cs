using System;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
namespace CivilizationReset {
 public sealed partial class LobbyView {
  const string ContributionExplanation="正式世界按服务器结算累计，同世界服务器共享进度。\n\n有效真人须开局前认证并加载，至少30秒有效活动，并到达两个房间或完成一个公共任务。每日前10次正式开局获得本局贡献资格，按北京时间统计；用完仍可正常游戏。\n\n有资格的有效真人中至少一人胜利，本局才产生贡献：1＋公共节点分数每25点计1＋胜利带出故事实例数（最多2），每局最高7。机器人和训练不贡献。\n\n个人按参与权重分配，可能为0；个人分配总和等于本局贡献。世界积分不清零；达到门槛且内容已审核发布才开放。内容筹备期间保留积分。";
  static string GrowthStamp(string value){DateTimeOffset date;return DateTimeOffset.TryParse(value,out date)?date.ToOffset(TimeSpan.FromHours(8)).ToString("MM-dd HH:mm（北京时间）"):"暂无更新时间";}
  static string GrowthIcon(string state)=>state=="published"?"icon_check":state=="preparing"?"icon_warning":state=="configuration_required"?"icon_settings":"icon_lock";
  string GrowthInformation(out string title){
   if(growthInfo=="rules"){title="文明长卷 · 贡献说明";return (campaign?.data_scope=="development"?"当前为内测展示，不产生正式全服贡献。\n\n":"")+ContributionExplanation;}
   if(growthInfo=="records"){
    title="文明长卷 · 我的贡献";
    if(campaign==null)return campaignError??"贡献资料暂不可用，请刷新。";
    if(campaign.data_scope=="development")return "当前为内测世界。\n内测和训练不累计正式全服贡献，也不消耗正式每日资格。\n\n正式贡献记录将在正式世界产生并由服务器返回。";
    var items=campaign.recent_contributions;if(items==null)return "贡献明细暂未提供。\n最近贡献合计："+campaign.recent_contribution;
    if(items.Length==0)return "最近暂无已结算的正式贡献记录。";
    var result=new StringBuilder("最近"+items.Length+"场结算 · 合计 "+campaign.recent_contribution+" 点\n");foreach(var item in items)result.Append("\n对局 ").Append(item.match_id).Append("\n个人贡献：").Append(item.points).Append(" 点\n");return result.ToString();
   }
   title="时代详情";if(campaign==null)return "时代资料暂不可用，请刷新。";
   var stage=Array.Find(campaign.stages,s=>s.zone_id==growthInfo);if(stage==null)return "时代资料已更新，请返回总览。";
   title=stage.title+" · "+LobbyCampaign.StateName(stage.state);
   string maps=stage.map_ids!=null&&stage.map_ids.Length>0?string.Join("、",stage.map_ids):campaign.data_scope=="development"&&stage.zone_id=="E000"?string.Join("、",campaign.opened_maps??new string[0]):"地图内容待配置";
   return "时代主题："+(stage.category=="myth"?"神话叙事主题":"历史文明主题")+"\n具体藏品以各图鉴条目的文化类别与来源说明为准。\n\n开放条件："+(stage.threshold_known?"世界累计贡献达到 "+stage.threshold+" 点":"累计贡献门槛待配置")+"，且内容审核发布。\n当前状态："+(stage.state=="preparing"?"已达成，内容筹备中":LobbyCampaign.StateName(stage.state))+"\n关联地图："+maps+"\n\n故事预告："+(string.IsNullOrEmpty(stage.story_preview)?"待公布":stage.story_preview)+"\n\n此处为内容说明；进入地图仍需资源准备与匹配准入检查。";
  }
  void GrowthButton(string name,string caption,float x,float y,float width,Action action,bool enabled=true){
   var r=RectNode(name,modal.transform,new[]{x,y,width,52});var image=r.gameObject.AddComponent<Image>();image.sprite=Art("btn_secondary_normal");image.preserveAspect=true;r.pivot=new Vector2(.5f,.5f);r.anchoredPosition+=new Vector2(width/2,-26);
   var button=r.gameObject.AddComponent<Button>();button.interactable=enabled;button.onClick.AddListener(()=>action());
   var text=RectNode(name+"Label",r,new[]{0f,0f,width,52f}).gameObject.AddComponent<Text>();text.font=font;text.fontSize=SettingsRuntime.LargeText?28:24;text.text=caption;text.color=new Color(.07f,.23f,.39f);text.alignment=TextAnchor.MiddleCenter;text.raycastTarget=false;
  }
  void ShowGrowthInformation(){
   string title;string text=GrowthInformation(out title);
   Show("growth",new System.Collections.Generic.Dictionary<string,string>{{"GrowthTitle",title},{"GrowthSubtitle",(campaignStale?"旧数据 · ":"")+"更新："+GrowthStamp(campaign?.as_of)},{"ContributionRule","内容以服务器发布状态为准"}});
   for(int i=0;i<4;i++)foreach(var prefix in new[]{"EraPlaque","EraNumber","EraTitle","EraState","EraSubtitle"}){var child=modal.transform.Find(prefix+i);if(child)child.gameObject.SetActive(false);}
   var viewport=RectNode("Growth information",modal.transform,new float[]{550,350,820,410});viewport.gameObject.AddComponent<Image>().color=Color.clear;viewport.gameObject.AddComponent<RectMask2D>();var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.viewport=viewport;scroll.movementType=ScrollRect.MovementType.Clamped;
   var body=RectNode("Information",viewport,new float[]{0,0,820,410});var label=body.gameObject.AddComponent<Text>();label.font=font;label.fontSize=SettingsRuntime.LargeText?32:26;label.color=new Color(.07f,.23f,.39f);label.supportRichText=false;label.text=text;label.horizontalOverflow=HorizontalWrapMode.Wrap;label.verticalOverflow=VerticalWrapMode.Overflow;label.raycastTarget=false;body.sizeDelta=new Vector2(820,Mathf.Max(410,label.preferredHeight+20));scroll.content=body;
   GrowthButton("Growth back","返回总览",510,844,240,()=>{growthInfo=null;ShowGrowth();});
   GrowthButton("Growth refresh","刷新进度",1160,844,240,()=>dispatch("CampaignRetryRequested"));
  }
  Text GrowthCompactText(Transform root,string name,string text,float x,float y,float w,float h,int size){var label=CompactText(name,root,text,x,y,w,h,SettingsRuntime.LargeText?Mathf.Max(22,size+4):size);label.font=size>=20?boldFont:font;label.color=new Color(.07f,.23f,.39f);label.verticalOverflow=VerticalWrapMode.Truncate;return label;}
  void BuildGrowthCompact(float w,float h){
   var shade=CompactBox("Compact modal scrim",compactRoot,0,0,w,h,new Color(0,0,0,.6f));shade.raycastTarget=true;
   var panel=CompactBox("Compact growth",compactRoot,8,8,w-16,h-16,Color.white);panel.sprite=Art("panel_celestial");panel.type=Image.Type.Sliced;panel.pixelsPerUnitMultiplier=6;
   bool large=SettingsRuntime.LargeText;float shift=large?12:0;float width=w-64;string title="文明长卷";string info=growthInfo!=null?GrowthInformation(out title):null;if(growthInfo==null)title="文明长卷"+(campaign?.data_scope=="development"?" · 内测展示":"");
   GrowthCompactText(panel.transform,"Title",title,24,large?8:14,width,large?42:36,22).alignment=TextAnchor.MiddleCenter;
   string summary=(campaignStale?"旧数据 · ":"")+(campaign==null?campaignError:"当前 "+campaign.current_era_name+" · 累计 "+ShortNumber(campaign.current)+" / "+(campaign.target>0?ShortNumber(campaign.target):campaign.release_state=="complete"?"全部已开放":"门槛待配置"));
   GrowthCompactText(panel.transform,"Summary",summary,24,50,width,large?48:36,16).alignment=TextAnchor.MiddleCenter;
   float bw=(width-16)/3;
   CompactAction("Growth rules",panel.transform,"贡献说明",24,86+shift,bw,44,()=>{growthInfo="rules";ShowGrowth();},true);
   CompactAction("Growth records",panel.transform,"我的贡献",32+bw,86+shift,bw,44,()=>{growthInfo="records";ShowGrowth();},true);
   CompactAction("Growth refresh",panel.transform,"刷新",40+2*bw,86+shift,bw,44,()=>dispatch("CampaignRetryRequested"),true);
   if(campaign!=null&&campaign.target>0&&info==null){var track=CompactBox("Progress track",panel.transform,40,130+shift,width-32,4,new Color(.12f,.25f,.37f));CompactBox("Progress fill",track.transform,0,0,(width-32)*Mathf.Clamp01((float)((double)campaign.current/campaign.target)),4,new Color(.25f,.7f,.95f));}
   var viewport=RectNode("Growth viewport",panel.transform,new[]{24f,134f+shift,width,Mathf.Max(50,h-222-shift)});viewport.gameObject.AddComponent<Image>().color=Color.clear;viewport.gameObject.AddComponent<RectMask2D>();var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.viewport=viewport;scroll.movementType=ScrollRect.MovementType.Clamped;
   var body=RectNode("Growth body",viewport,new[]{0f,0f,width,240f});scroll.content=body;
   if(info!=null){var label=GrowthCompactText(body,"Info",info,8,0,width-16,1000,16);label.alignment=TextAnchor.UpperLeft;label.verticalOverflow=VerticalWrapMode.Overflow;label.rectTransform.sizeDelta=new Vector2(width-16,label.preferredHeight+20);body.sizeDelta=new Vector2(width,Mathf.Max(viewport.rect.height,label.preferredHeight+20));}
   else if(campaign==null){GrowthCompactText(body,"Error",campaignError??"进度暂不可用",8,0,width-16,60,18);}
   else {int count=Math.Min(4,campaign.stages.Length-growthPage*4);float stride=large?92:76;body.sizeDelta=new Vector2(width,count*stride);for(int i=0;i<count;i++){var stage=campaign.stages[growthPage*4+i];var row=CompactBox("Era "+stage.zone_id,body,0,i*stride,width,stride-6,Color.white);row.sprite=Art("era_row");row.type=Image.Type.Sliced;row.raycastTarget=true;var stateIcon=CompactBox("State icon",row.transform,width-162,12,24,24,Color.white);stateIcon.sprite=Art(GrowthIcon(stage.state));stateIcon.preserveAspect=true;stateIcon.color=new Color(.12f,.3f,.48f);row.gameObject.AddComponent<Button>().onClick.AddListener(()=>{growthInfo=stage.zone_id;ShowGrowth();});GrowthCompactText(row.transform,"Name",stage.title,24,8,width-202,large?38:30,20);GrowthCompactText(row.transform,"State",LobbyCampaign.StateName(stage.state),width-136,8,112,large?38:30,16);GrowthCompactText(row.transform,"Hint","查看时代详情",24,large?46:38,width-48,large?32:24,16);}}
   int pages=campaign==null?1:(campaign.stages.Length+3)/4;
   GrowthCompactText(panel.transform,"Stamp",(campaignStale?"旧数据 · ":"")+"更新："+GrowthStamp(campaign?.as_of),24,h-(large?94:92),width,large?32:28,16);
   CompactAction("Growth previous",panel.transform,growthInfo!=null?"返回总览":"上一页",24,h-62,bw,44,()=>{growthInfo=null;growthPage=Math.Max(0,growthPage-(info==null?1:0));ShowGrowth();},info!=null||growthPage>0);
   CompactAction("Growth close",panel.transform,"返回大厅",32+bw,h-62,bw,44,CloseModal,true);
   CompactAction("Growth next",panel.transform,(growthPage+1)+"/"+pages+" 下一页",40+2*bw,h-62,bw,44,()=>{growthPage=(growthPage+1)%pages;ShowGrowth();},info==null&&pages>1);
   if(large)foreach(var button in panel.GetComponentsInChildren<Button>()){var label=button.transform.Find("Label")?.GetComponent<Text>();if(label)label.fontSize=22;}
  }
 }
}
