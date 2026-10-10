using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CivilizationReset
{
    public sealed partial class TrainingPage
    {
        private sealed class LayoutRecord {public RectTransform rect;public Vector3 scale;public Vector2 position;}
        private readonly List<LayoutRecord> desktopLayout=new List<LayoutRecord>();
        private RectTransform compactRoot;
        private Image compactActionIcon;
        private Text compactStatus,compactTask,compactGuide,compactAction;
        private float compactScale=1;
        private bool compactMode;
        private void ApplyCompact(float scale)
        {
            if(desktopLayout.Count==0)foreach(RectTransform child in canvas)desktopLayout.Add(new LayoutRecord{rect=child,scale=child.localScale,position=child.anchoredPosition});
            foreach(var saved in desktopLayout)if(saved.rect){saved.rect.localScale=saved.scale;saved.rect.anchoredPosition=saved.position;}
            bool previous=compactMode;compactMode=scale<.64f;compactScale=Mathf.Max(.1f,scale);
            if(compactRoot){compactRoot.gameObject.SetActive(false);Destroy(compactRoot.gameObject);compactRoot=null;}
            joystick.ResetInput();
            if(!compactMode){MirrorTrainingControls();if(previous){modalKey="";Refresh();}return;}
            foreach(var saved in desktopLayout)if(saved.rect&&saved.rect.name!="Viewport")saved.rect.localScale=Vector3.zero;
            float w=1920*compactScale,h=1080*compactScale;
            compactRoot=Rect("Compact HUD",canvas,0,0,w,h);compactRoot.localScale=Vector3.one/compactScale;
            Box(compactRoot,8,8,w-124,56,new Color(.025f,.12f,.23f,.92f));
            compactStatus=LeftLabel(compactRoot,"",18,9,w-148,26,18);
            compactTask=LeftLabel(compactRoot,"",18,35,w-148,24,16);
            CompactButton("暂停",w-108,8,100,Pause);
            CompactButton("地图",w-108,108,100,ToggleMap);
            if(canSkip)CompactButton("跳过",w-108,58,100,()=>{Pause();skipConfirm=true;Refresh();});
            Box(compactRoot,137,h-96,w-274,88,new Color(.025f,.12f,.23f,.92f));
            compactGuide=Label(compactRoot,"",147,h-92,w-294,80,16);
            compactAction=Label(compactRoot,"",w-137,h-151,130,26,18);compactActionIcon=Picture("UI05/icon_hand",compactRoot,w-94,h-90,44,44);
            // Reuse the actual controls and pointer capture, not a second input path.
            var stick=joystick.Center;stick.localScale=Vector3.one*(100f/256/compactScale);stick.anchoredPosition=new Vector2(70,-h+66)/compactScale;
            var capture=(RectTransform)joystick.transform;capture.localScale=stick.localScale;capture.anchoredPosition=new Vector2(11.4f,-h+124.6f)/compactScale;
            var touch=(RectTransform)action.transform;touch.localScale=Vector3.one*(112f/250/compactScale);touch.anchoredPosition=new Vector2(w-128,-h+122)/compactScale;
            MirrorTrainingControls();if(SettingsRuntime.LeftHanded){ControlLayout.Mirror(compactAction.rectTransform,w);ControlLayout.Mirror(compactActionIcon.rectTransform,w);}
            UpdateCompactText();
            modalKey="";Refresh();
        }
        private void MirrorTrainingControls(){if(!SettingsRuntime.LeftHanded)return;foreach(var rect in new[]{joystick.Center,(RectTransform)joystick.transform,(RectTransform)action.transform,actionIcon.rectTransform,actionLabel.rectTransform,identityText.rectTransform,actionHint.rectTransform,movementLabel.rectTransform})ControlLayout.Mirror(rect,1920);}
        private void CompactButton(string text,float x,float y,float width,System.Action click)
        {
            var image=Picture("UI05/btn_secondary_normal",compactRoot,x,y,width,44);image.raycastTarget=true;
            var button=image.gameObject.AddComponent<Button>();button.onClick.AddListener(()=>click());
            var label=Label(compactRoot,text,x,y,width,44,18);label.color=new Color(.06f,.2f,.33f);
        }
        private void UpdateCompactText()
        {
            if(!compactMode||!compactStatus)return;
            compactStatus.text=state==null?"连接训练…":(state.rules_version=="fd07-v1"?state.stage_id+" / 3":"引导 "+state.step+"/6")+"  生命 "+state.health+"/3  "+(state.identity=="attacker"?"进攻":"防守");
            compactTask.text=state==null?"":"保持存活 · 记忆碎片 "+state.task_count+"/1";
            compactGuide.text=state==null?"正在连接…":state.phase=="stone"?"石化中 "+state.timer.ToString("F1")+" 秒":state.timer>0?warningText.text:Time.unscaledTime<recoveryUntil?"进入下一练习\n生命已恢复":stepTitle.text+"\n"+(state.step==2||state.step==4?actionHint.text:state.step==1?(SettingsRuntime.LeftHanded?"拖动右下摇杆":"拖动左下摇杆"):"避开危险范围");
            if(state!=null&&state.rules_version=="fd07-v1"){compactTask.text=taskText.text;compactGuide.text=state.phase=="stone"?"石化中 "+state.timer.ToString("F1")+" 秒":state.step==3||state.phase=="reverse_warning"?warningText.text:callout.text;}
            compactAction.text=actionLabel.text;compactActionIcon.sprite=actionIcon.sprite;compactActionIcon.color=actionIcon.color;
        }
        private void LayoutCompactModal()
        {
            if(!compactMode||!modal)return;
            float w=1920*compactScale,h=1080*compactScale;
            var root=(RectTransform)modal.transform;root.localScale=Vector3.one/compactScale;root.SetAsLastSibling();
            int buttonIndex=0;bool extraButtons=false;foreach(RectTransform child in root)if(child.GetComponent<Button>()&&!child.name.StartsWith("Modal"))extraButtons=true;
            foreach(RectTransform child in root){
                var text=child.GetComponent<Text>();var button=child.GetComponent<Button>();if(extraButtons&&(child.name.StartsWith("ModalPrimary")||child.name.StartsWith("ModalSecondary"))){child.localScale=Vector3.zero;continue;}
                if(child.name=="ModalScrim"){child.anchoredPosition=Vector2.zero;child.sizeDelta=new Vector2(w,h);}
                else if(child.name=="ModalPanel"){child.anchoredPosition=new Vector2(12,-12);child.sizeDelta=new Vector2(w-24,h-24);}
                else if(text){var baseline=text.GetComponent<BootTextSpacing>();if(baseline)baseline.AlignBaseline=false;if(child.name.Contains("Label"))text.color=new Color(.07f,.23f,.39f);text.fontSize=child.name=="ModalTitle"?22:child.name.Contains("Label")?18:16;float y=child.name=="ModalTitle"?64:child.name=="ModalBody1"?108:child.name=="ModalBody2"?156:child.name.Contains("Primary")?h-100:child.name.Contains("Secondary")?h-100:190;float width=w-80;float x=40;if(child.name.Contains("Label")){width=(w-100)/2;x=child.name.Contains("Primary")?w/2+10:40;}child.anchoredPosition=new Vector2(x,-y);child.sizeDelta=new Vector2(width,child.name.Contains("Body")?60:44);}
                else if(button){button.image.sprite=Cached("UI05/btn_secondary_normal");float width=(w-100)/2;bool primary=child.name.Contains("Primary");if(!child.name.StartsWith("Modal"))primary=buttonIndex++==0;child.anchoredPosition=new Vector2(primary?w/2+10:40,-h+100);child.sizeDelta=new Vector2(width,48);foreach(var label in child.GetComponentsInChildren<Text>()){label.fontSize=18;label.rectTransform.anchoredPosition=Vector2.zero;label.rectTransform.sizeDelta=new Vector2(width,48);}}
                else child.localScale=Vector3.zero;
            }
        }
    }
}
