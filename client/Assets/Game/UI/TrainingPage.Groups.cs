using UnityEngine;
using UnityEngine.UI;

namespace CivilizationReset
{
    public sealed partial class TrainingPage
    {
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
            mapCaption=Label(mapOverlay,"训练地图 · 黄色为你，蓝色为目标",12,8,1,40,28);
            mapGeometry=Rect("Map geometry",mapOverlay,0,0,1,1);mapGeometry.gameObject.AddComponent<Image>().color=new Color(.25f,.4f,.5f);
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
            mapObstacleA.anchoredPosition=new Vector2(900f/2400*mw,-300f/1600*mh);mapObstacleA.sizeDelta=new Vector2(220f/2400*mw,300f/1600*mh);
            mapObstacleB.anchoredPosition=new Vector2(1400f/2400*mw,-900f/1600*mh);mapObstacleB.sizeDelta=new Vector2(240f/2400*mw,240f/1600*mh);
            mapPlayer.anchoredPosition=new Vector2(state.x/2400*mw-5,-state.y/1600*mh+5);
            mapTarget.anchoredPosition=new Vector2(state.target_x/2400*mw-6,-state.target_y/1600*mh+6);
            mapTarget.gameObject.SetActive(!state.complete&&!(state.step==6&&state.submitted));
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
            if(state.step==5)callout.text="避开红色危险范围，抵达光圈。";
            if(state.step==6){
                bool target=!state.submitted;goal.gameObject.SetActive(target);item.gameObject.SetActive(state.phase=="collect");
                callout.text=state.complete?"本组练习已完成，请确认保存结果。":state.submitted?"已经提交；仍须避开追猎者，存活到演练结束。":state.phase=="collect"?"靠近训练物品，点击采集（E）。":state.phase=="submit"?"采集还不算完成：前往光圈，点击提交（E）。":"目标尚未提交，请按目标光圈提示完成操作。";
                warning.gameObject.SetActive(state.submitted&&!state.complete);
            }
            taskText.text=state.step==6?(state.complete?"② 本组练习已完成":state.submitted?"② 目标已提交 · 继续存活":state.task_count>0?"② 已采集 · 尚未提交":"② 采集并提交目标"):"② 完成本组练习";
            bool interact=state.step==2||state.phase=="heal"||state.step==6&&!state.submitted;
            if(interact){actionLabel.text=state.phase=="heal"?"回血":state.step==6?(state.task_count>0?"提交":"采集"):"交互";actionIcon.sprite=handIcon;}
        }
    }
}
