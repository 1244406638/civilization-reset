using System;
using UnityEngine;
using UnityEngine.UI;
namespace CivilizationReset {
    public sealed class TrainingAvatar {
        readonly Func<float> clock;readonly Texture2D texture;readonly BossAnimation.Atlas atlas;readonly bool male;
        RawImage raw;string runtime;int step,health;float received,release;bool initialized,active=true,left,stone;int held,stoneFrame;Vector2 previous;bool positioned;
        float lastMove,walkStarted;bool walking;
        public TrainingAvatar(string appearance,Func<float> time){clock=time;male=appearance=="appearance_male_01";var key=male?"M001":"F001";texture=CivilizationReset.Content.ContentAssets.Load<Texture2D>("PlayerAnimations/"+key);var data=CivilizationReset.Content.ContentAssets.Load<TextAsset>("PlayerAnimations/"+key);if(data)try{atlas=JsonUtility.FromJson<BossAnimation.Atlas>(data.text);}catch{atlas=null;}}
        public void Receive(TrainingPage.State state){if(state==null)return;float now=clock();bool same=initialized&&runtime==state.runtime_id&&step==state.step;
            if(same&&now-received<=.35f&&health>state.bot_health&&state.alive&&state.phase!="stone"&&!state.paused&&active){release=now+.18f;left=state.enemy_x<state.x;}
            if(!same){release=0;positioned=false;stone=false;left=false;held=0;walking=false;}
            runtime=state.runtime_id;step=state.step;health=state.bot_health;received=now;initialized=true;
        }
        public int Frame(TrainingPage.State state,Vector2 position,bool playing){
            if(state==null)return 0;if(!initialized)Receive(state);
            if(positioned&&Mathf.Abs(position.x-previous.x)>.01f&&playing&&!state.paused&&clock()>=release)left=position.x<previous.x;
            bool moving=positioned&&Vector2.Distance(position,previous)>.01f;previous=position;positioned=true;
            if(moving){if(!walking||clock()-lastMove>.1f)walkStarted=clock();lastMove=clock();walking=true;}else if(clock()-lastMove>.1f)walking=false;
            if(!state.alive){held=7;release=0;return 7;}
            bool enabled=playing&&!state.paused;
            if(!enabled){if(active)release=0;active=false;return held;}
            if(!active){active=true;release=0;}
            int frame=!state.alive?7:clock()<release?4:walking&&clock()-received<=.35f?PlayerAnimation.WalkFrame(clock()-walkStarted):0;
            if(state.phase=="stone"){if(!stone)stoneFrame=held;stone=true;frame=stoneFrame;release=0;}else stone=false;
            held=frame;return frame;
        }
        public bool FacesLeft{get{return left;}}
        public bool Draw(Image image,TrainingPage.State state,Vector2 position,bool playing,float height=124){
            if(!image||!texture||atlas?.frames==null||atlas.frames.Length!=8||atlas.reference_height<=0)return false;
            int index=Frame(state,position,playing);if(!state.alive){index=7;held=7;}
            if(!raw){var go=new GameObject("Animated training actor",typeof(RectTransform),typeof(RawImage));go.transform.SetParent(image.transform,false);raw=go.GetComponent<RawImage>();raw.raycastTarget=false;raw.texture=texture;raw.rectTransform.anchorMin=raw.rectTransform.anchorMax=raw.rectTransform.pivot=new Vector2(0,1);image.enabled=false;}
            var f=atlas.frames[index];float scale=height/atlas.reference_height;bool flip=left^f.faces_right;float pivot=flip?f.w-f.pivot_x:f.pivot_x;
            var offset=CosmeticArt.BodyOffset(male,index,left)*height;
            var rect=raw.rectTransform;rect.sizeDelta=new Vector2(f.w*scale,f.h*scale);rect.anchoredPosition=new Vector2(image.rectTransform.sizeDelta.x/2-pivot*scale+offset.x,-image.rectTransform.sizeDelta.y+f.pivot_y*scale-offset.y);
            var uv=new Rect(f.x/atlas.width,1-(f.y+f.h)/atlas.height,f.w/atlas.width,f.h/atlas.height);if(flip){uv.x+=uv.width;uv.width=-uv.width;}raw.uvRect=uv;raw.color=state.phase=="stone"?new Color(.5f,.6f,.7f):Color.white;return true;
        }
    }
}
