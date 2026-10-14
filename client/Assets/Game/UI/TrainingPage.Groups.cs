using UnityEngine;
using UnityEngine.UI;

namespace CivilizationReset
{
    public sealed partial class TrainingPage
    {
        private RectTransform minimapGeometry,minimapBackground,minimapObstacleA,minimapObstacleB,mapBackground;
        private static UnityEngine.Rect LocalMapRegion(Vector2 position){
            const float width=960,height=960f*179/174;
            return new UnityEngine.Rect(Mathf.Clamp(position.x-width/2,0,TrainingGeometry.Width-width),Mathf.Clamp(position.y-height/2,0,TrainingGeometry.Height-height),width,height);
        }
        private static void ProjectMapRect(RectTransform rect,UnityEngine.Rect bounds,UnityEngine.Rect region,Vector2 size){
            rect.anchoredPosition=new Vector2((bounds.x-region.x)/region.width*size.x,-(bounds.y-region.y)/region.height*size.y);
            rect.sizeDelta=new Vector2(bounds.width/region.width*size.x,bounds.height/region.height*size.y);
        }
        private void UpdateLocalMap(){
            if(state==null||!minimapGeometry)return;
            var region=LocalMapRegion(displayedPlayer);var size=minimapGeometry.sizeDelta;
            ProjectMapRect(minimapBackground,TrainingGeometry.Background,region,size);
            ProjectMapRect(minimapObstacleA,TrainingGeometry.Obstacles[0],region,size);
            ProjectMapRect(minimapObstacleB,TrainingGeometry.Obstacles[1],region,size);
            mapDot.anchoredPosition=new Vector2((displayedPlayer.x-region.x)/region.width*size.x-3.5f,-(displayedPlayer.y-region.y)/region.height*size.y+3.5f);
            Vector2 target;string caption;bool visible=GuidedTarget(out target,out caption)&&region.Contains(target);
            minimapTarget.gameObject.SetActive(visible);
            minimapTarget.anchoredPosition=new Vector2((target.x-region.x)/region.width*size.x-4,-(target.y-region.y)/region.height*size.y+4);
        }
        private RectTransform minimapTarget;
        private bool GuidedTarget(out Vector2 point,out string caption){
            point=state==null?Vector2.zero:new Vector2(state.target_x,state.target_y);caption="";
            if(state==null||!state.alive||state.complete)return false;
            if(state.step==4&&state.phase=="attack"){point=new Vector2(state.enemy_x,state.enemy_y);caption="教学机器人";return true;}
            if(state.phase=="heal"){caption="回血点";return true;}
            if(state.step==1){caption="移动目标";return state.rules_version!="fd07-v1"||state.map_opened;}
            if(state.step==2){caption="公共节点";return true;}
            if(state.step==5){caption="避险目标";return true;}
            if(state.step==6&&!state.submitted){caption=state.phase=="collect"?"采集目标":"提交点";return state.phase=="collect"||state.phase=="submit";}
            return false;
        }
        private void RefreshTargetGuidance(){
            if(state==null){goal.gameObject.SetActive(false);objectName.gameObject.SetActive(false);arrow.gameObject.SetActive(false);if(minimapTarget)minimapTarget.gameObject.SetActive(false);return;}
            Vector2 point;string caption;bool visible=GuidedTarget(out point,out caption);
            goal.gameObject.SetActive(visible);objectName.gameObject.SetActive(visible);arrow.gameObject.SetActive(visible&&Vector2.Distance(displayedPlayer,point)>110);
            if(visible){Place(goal,point.x,point.y+48,180,96);objectName.anchoredPosition=new Vector2(point.x-100,-point.y+105);objectName.GetComponent<Text>().text=caption;}
            float unit=compactMode?Mathf.Max(.1f,compactScale):1;
            var targetText=objectName.GetComponent<Text>();targetText.fontSize=compactMode?Mathf.CeilToInt(16/unit):25;
            objectName.sizeDelta=new Vector2(compactMode?180/unit:200,compactMode?26/unit:38);
            objectName.anchoredPosition=new Vector2(point.x-objectName.sizeDelta.x/2,-point.y+(Vector2.Distance(displayedPlayer,point)<150?-55:105));
            if(state.step==4&&state.phase=="attack")objectName.gameObject.SetActive(false);
            playerName.gameObject.SetActive(!compactMode);
            enemyName.fontSize=compactMode?Mathf.CeilToInt(16/unit):24;
            enemyName.rectTransform.sizeDelta=new Vector2(compactMode?190/unit:300,compactMode?26/unit:36);
            enemyName.text=compactMode?(state.step==5?"巡逻者":state.step==6?"追猎者":"教学机器人"):(state.step>=5?(state.step==5?"巡逻者 · 教学投影":"追猎者 · 教学投影"):"教学机器人");
            stoneTimer.gameObject.SetActive(!compactMode&&state.phase=="stone");
            UpdateLocalMap();
        }
        private RectTransform mapOverlay,mapGeometry,mapPlayer,mapTarget,mapObstacleA,mapObstacleB,mapClose;
        private Text mapCaption;
        private bool mapAwaiting, mapResume;
        private void ToggleMap()
        {
            if(mapOverlay){mapOverlay.gameObject.SetActive(false);Destroy(mapOverlay.gameObject);mapOverlay=null;if(mapAwaiting)mapResume=true;else queued="resume";modalKey="";Refresh();return;}
            if(!CanPlay())return;
            joystick.ResetInput();mapAwaiting=true;mapResume=false;queued="map";
            mapOverlay=Rect("Expanded training map",canvas,0,0,1920,1080);
            var background=mapOverlay.gameObject.AddComponent<Image>();background.color=new Color(.025f,.09f,.16f,.98f);background.raycastTarget=true;
            mapCaption=Label(mapOverlay,"训练地图 · 黄点为你，蓝点为目标，深色为障碍",12,8,1,40,28);
            mapGeometry=Rect("Map geometry",mapOverlay,0,0,1,1);mapGeometry.gameObject.AddComponent<Image>().color=new Color(.25f,.4f,.5f);mapGeometry.gameObject.AddComponent<RectMask2D>();
            mapBackground=Picture("UI05/bg_tutorial_museum",mapGeometry,0,0,1,1).rectTransform;
            mapObstacleA=Box(mapGeometry,0,0,1,1,new Color(.07f,.14f,.2f)).rectTransform;
            mapObstacleB=Box(mapGeometry,0,0,1,1,new Color(.07f,.14f,.2f)).rectTransform;
            mapPlayer=Box(mapGeometry,0,0,10,10,Color.yellow).rectTransform;mapPlayer.name="Player marker";
            mapTarget=Box(mapGeometry,0,0,12,12,Color.cyan).rectTransform;mapTarget.name="Target marker";
            var close=Box(mapOverlay,0,8,100,44,new Color(.1f,.35f,.55f));close.raycastTarget=true;mapClose=close.rectTransform;
            close.gameObject.AddComponent<Button>().onClick.AddListener(ToggleMap);Label(close.transform,"关闭",0,0,100,44,20);
            LayoutTrainingMap();
            Refresh();
        }
        private void LayoutTrainingMap()
        {
            if(!mapOverlay||state==null)return;
            float unit=compactMode?compactScale:1,w=1920*unit,h=1080*unit;
            mapOverlay.localScale=Vector3.one/unit;mapOverlay.sizeDelta=new Vector2(w,h);mapOverlay.SetAsLastSibling();
            mapCaption.fontSize=compactMode?18:28;mapCaption.rectTransform.sizeDelta=new Vector2(w-136,48);
            mapClose.anchoredPosition=new Vector2(w-112,-8);
            float mw=Mathf.Min(w-48,(h-100)*1.5f),mh=mw/1.5f;
            mapGeometry.sizeDelta=new Vector2(mw,mh);mapGeometry.anchoredPosition=new Vector2((w-mw)/2,-64-(h-100-mh)/2);
            ProjectMapRect(mapBackground,TrainingGeometry.Background,new UnityEngine.Rect(0,0,TrainingGeometry.Width,TrainingGeometry.Height),new Vector2(mw,mh));
            var region=new UnityEngine.Rect(0,0,TrainingGeometry.Width,TrainingGeometry.Height);var size=new Vector2(mw,mh);
            ProjectMapRect(mapObstacleA,TrainingGeometry.Obstacles[0],region,size);ProjectMapRect(mapObstacleB,TrainingGeometry.Obstacles[1],region,size);
            mapPlayer.anchoredPosition=new Vector2(state.x/TrainingGeometry.Width*mw-5,-state.y/TrainingGeometry.Height*mh+5);
            Vector2 target;string caption;bool visible=GuidedTarget(out target,out caption);
            mapTarget.anchoredPosition=new Vector2(target.x/TrainingGeometry.Width*mw-6,-target.y/TrainingGeometry.Height*mh+6);
            mapTarget.gameObject.SetActive(visible);
        }
        private void RefreshGroups()
        {
            if(state==null||state.rules_version!="fd07-v1")return;
            hud.text=state.stage_id+" / 3";
            stepTitle.text=state.step<=2?"移动与探索":state.step<=5?"攻击与危险":"目标与胜利";
            guideTitle.text=stepTitle.text;
            if(state.step==1)callout.text=state.map_opened?"拖动摇杆或 WASD，走到目标光圈。":"点击右上地图（或 M），查看位置后关闭地图。";
            if(state.step==2){callout.text="靠近公共节点，点击交互（E）完成探索。";objectName.GetComponent<Text>().text="公共节点";}
            if(state.phase=="heal"){callout.text="靠近血包，点击回血（E），恢复生命后继续。";Place(pack,state.target_x,state.target_y,38,38);}
            if(state.step==5)callout.text="浅红扇形为攻击范围；亮红预警时立即离开，再抵达光圈。";
            if(state.step==6){
                bool target=!state.submitted;goal.gameObject.SetActive(target);item.gameObject.SetActive(state.phase=="collect");
                callout.text=state.complete?"本组练习已完成，请确认保存结果。":state.submitted?"已经提交；仍须避开追猎者，存活到演练结束。":state.phase=="collect"?"靠近训练物品，点击采集（E）。":state.phase=="submit"?"采集还不算完成：前往光圈，点击提交（E）。":"目标尚未提交，请按目标光圈提示完成操作。";
                warning.gameObject.SetActive(state.submitted&&!state.complete);
            }
            taskText.text=state.step==6?(state.complete?"② 本组练习已完成":state.submitted?"② 目标已提交 · 继续存活":state.task_count>0?"② 已采集 · 尚未提交":"② 采集并提交目标"):"② 完成本组练习";
            bool interact=state.step==2||state.phase=="heal"||state.step==6&&!state.submitted;
            if(interact){actionLabel.text=state.phase=="heal"?"回血":state.step==6?(state.task_count>0?"提交":"采集"):"交互";actionIcon.sprite=handIcon;}
            if(HasDangerLesson&&state.danger_version==1){
                if(state.danger_phase=="telegraph")callout.text="攻击方向已锁定：立即离开红色扇形！";
                else if(state.danger_phase=="recover"&&state.step==5)callout.text="巡逻者攻击恢复中；继续前往光圈，留意下一次红色预警。";
            }
        }
    }
}
