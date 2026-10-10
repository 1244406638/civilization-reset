using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CivilizationReset
{
    public sealed class TrainingVisuals : IDisposable
    {
        [Serializable] public sealed class Node {public string id,type,asset,text,@event,svg;public float[] rect;public float size,baseline,center_x;public bool center;}
        [Serializable] public sealed class Template {public string name;public Node[] nodes;}
        [Serializable] private sealed class Catalog {public Template[] states;}
        private readonly Catalog catalog;private readonly Font font;
        private readonly Dictionary<string,Sprite> sprites=new Dictionary<string,Sprite>();
        public TrainingVisuals(Font font){this.font=font;catalog=JsonUtility.FromJson<Catalog>(CivilizationReset.Content.ContentAssets.Load<TextAsset>("UI05/states").text);}
        public Node Find(string state,string id){foreach(var t in catalog.states)if(t.name==state)foreach(var n in t.nodes)if(n.id==id)return n;return null;}
        private Sprite Sprite(string name){Sprite s;if(sprites.TryGetValue(name,out s))return s;var t=CivilizationReset.Content.ContentAssets.Load<Texture2D>("UI05/"+name);if(!t)throw new InvalidOperationException("Missing UI05 "+name);s=UnityEngine.Sprite.Create(t,new Rect(0,0,t.width,t.height),new Vector2(.5f,.5f),200,0,SpriteMeshType.FullRect,name=="panel_celestial"?new Vector4(300,240,320,220):Vector4.zero);sprites[name]=s;return s;}
        private static RectTransform Rect(string name,Transform parent,float x,float y,float w,float h){var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;}
        public GameObject Modal(Transform parent,string state,Action<string> action,Dictionary<string,string> overrides,bool enabled)
        {
            var root=Rect("UI05 "+state,parent,0,0,1920,1080);
            foreach(var t in catalog.states){if(t.name!=state)continue;foreach(var n in t.nodes){
                if(!n.id.StartsWith("Modal")&&n.id!="WelcomeLogo"&&n.id!="RestoreSpinner")continue;
                var r=Rect(n.id,root,n.rect[0],n.rect[1],n.rect[2],n.rect[3]);
                if(n.type=="text"){
                    var text=r.gameObject.AddComponent<Text>();text.font=CivilizationReset.Content.ContentAssets.Load<Font>("GameUI/LobbyChineseRegular")??font;text.fontSize=Mathf.RoundToInt(n.size);text.fontStyle=FontStyle.Normal;text.supportRichText=false;text.raycastTarget=false;
                    string value;text.text=overrides!=null&&overrides.TryGetValue(n.id,out value)?value:n.text;
                    // Metadata measures glyphs; Text needs extra ascent/descent and replacement-copy width.
                    float width=n.id.StartsWith("ModalBody")?850:n.id=="ModalTitle"?850:Mathf.Max(n.rect[2]+40,240);
                    r.anchoredPosition=new Vector2((n.center?n.center_x:n.rect[0]+n.rect[2]/2)-width/2,-n.rect[1]);r.sizeDelta=new Vector2(width,n.rect[3]+15);
                    if(n.baseline>0){var baseline=r.gameObject.AddComponent<BootTextSpacing>();baseline.AlignBaseline=true;baseline.BaselineFromTop=n.baseline-n.rect[1];}
                    text.alignment=TextAnchor.MiddleCenter;text.color=n.id=="ModalPrimaryLabel"?Color.white:n.id.StartsWith("ModalBody")?new Color(88/255f,117/255f,143/255f):new Color(.07f,.23f,.39f);
                }else if(!string.IsNullOrEmpty(n.asset)){
                    var image=r.gameObject.AddComponent<Image>();image.sprite=Sprite(n.asset);image.raycastTarget=n.type=="button"||n.id=="ModalScrim";if(n.asset=="panel_celestial")image.type=Image.Type.Sliced;
                    if(n.type=="button"){var b=r.gameObject.AddComponent<Button>();b.interactable=enabled;string evt=n.@event;b.onClick.AddListener(()=>action(evt));}
                }
            }}return root.gameObject;
        }
        public void Dispose(){foreach(var s in sprites.Values)if(s)UnityEngine.Object.Destroy(s);}
    }
}
