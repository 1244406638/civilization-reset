using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CivilizationReset
{
    // Presentation data only. Runtime adapters must authenticate scope before supplying it.
    public sealed class MatchSeats
    {
        public readonly string Ticket, Candidate, Phase;
        public readonly long Revision;
        public readonly int Capacity, Humans, Bots;
        public readonly bool CanCancel;
        public MatchSeats(string ticket, string candidate, long revision, string phase, int capacity, int humans, int bots, bool canCancel)
        { Ticket=ticket; Candidate=candidate; Revision=revision; Phase=phase; Capacity=capacity; Humans=humans; Bots=bots; CanCancel=canCancel; }
        public bool Valid => !string.IsNullOrWhiteSpace(Ticket) && !string.IsNullOrWhiteSpace(Candidate)
            && Revision>=0 && Revision<=9007199254740991L && Capacity==50 && Humans>=1 && Humans<=50 && Bots>=0 && Bots<=50-Humans
            && (Phase=="queued" || Phase=="filling" || (Phase=="allocated" && Humans+Bots==50 && !CanCancel));
    }

    public sealed partial class MatchView : IDisposable
    {
        [Serializable] private sealed class Catalog { public LobbyView.State[] states; }
        private readonly Catalog catalog;
        private readonly RectTransform root;
        private readonly Font regular, bold;
        private readonly Action<string> dispatch;
        private readonly Dictionary<string,Sprite> sprites=new Dictionary<string,Sprite>();
        private readonly string roleName, appearance;
        private MatchSeats seats;
        private string modal, rejection;
        private bool cancelPending, disposed;
        private string transportTitle,transportHint,transportAction,presentationStage;
        public void SetStage(string stage){if(stage!=null&&stage!="loading"&&stage!="syncing"&&stage!="locked")return;if(presentationStage==stage)return;presentationStage=stage;Redraw();}
        private bool MainEnabled => CanCancel||transportAction=="retry"||transportAction=="return";
        public bool CanCancel => !cancelPending&&(transportAction==null?seats!=null&&seats.CanCancel&&(seats.Phase=="queued"||seats.Phase=="filling"):transportAction=="cancel"&&(seats==null||seats.Phase!="allocated"));
        public void SetTransport(string title,string hint,string action){if(disposed||(transportTitle==title&&transportHint==hint&&transportAction==action))return;transportTitle=title;transportHint=hint;transportAction=action;if(action!="cancel"&&modal=="cancel_confirm")modal=null;if(action=="cancel")cancelPending=false;Redraw();}
        public bool HasModal => modal!=null;
        public MatchSeats Current => seats;

        public MatchView(Transform parent, string roleName, string appearance, Action<string> dispatch)
        {
            this.roleName=roleName??""; this.appearance=appearance; this.dispatch=dispatch??throw new ArgumentNullException(nameof(dispatch));
            regular=CivilizationReset.Content.ContentAssets.Load<Font>("GameUI/LobbyChineseRegular"); bold=CivilizationReset.Content.ContentAssets.Load<Font>("GameUI/LobbyChineseBold");
            var data=CivilizationReset.Content.ContentAssets.Load<TextAsset>("UI07/states");
            if(!regular || !bold || !data)throw new InvalidOperationException("UI07 resources are missing");
            catalog=JsonUtility.FromJson<Catalog>(data.text);
            root=RectNode("Match view",parent,new float[]{0,0,1920,1080});
            Redraw();
        }

        // Binding to a different ticket requires the owner to recover the active session and create a new view.
        public bool Apply(MatchSeats next)
        {
            if(disposed || rejection!=null || next==null || !next.Valid) return false;
            if(seats!=null && (next.Ticket!=seats.Ticket || next.Revision<=seats.Revision || (seats.Phase=="allocated" && next.Phase!="allocated")))return false;
            seats=next;
            if(!CanCancel && modal=="cancel_confirm")modal=null;
            Redraw(); return true;
        }

        // Only use for a confirmed rejection before any ticket is owned. Transport failures are not rejections.
        public bool ShowRejected(string reason)
        {
            if(disposed || seats!=null || string.IsNullOrWhiteSpace(reason))return false;
            rejection=reason; modal="unavailable"; Redraw(); return true;
        }

        public void Handle(string evt)
        {
            if(disposed)return;
            if(modal==null&&evt=="CancelRequested"&&(transportAction=="retry"||transportAction=="return")){dispatch(transportAction=="retry"?"RetryRequested":"LobbyRequested");return;}
            if(evt=="ModalClosed" && modal!="unavailable"){modal=null;Redraw();return;}
            if(modal!=null && evt!="CancelConfirmed" && evt!="LobbyRequested")return;
            if(evt=="HelpRequested"){modal="help";Redraw();return;}
            if((evt=="CancelRequested" || evt=="BackRequested") && CanCancel){modal="cancel_confirm";Redraw();return;}
            if(evt=="CancelConfirmed" && modal=="cancel_confirm" && CanCancel){cancelPending=true;modal=null;Redraw();dispatch("CancelConfirmed");return;}
            if(evt=="LobbyRequested" && rejection!=null)dispatch("LobbyRequested");
        }

        private void Redraw()
        {
            for(int i=root.childCount-1;i>=0;i--){var child=root.GetChild(i).gameObject;child.SetActive(false);child.name="Retired "+i;DestroyOwned(child);}
            string state=seats==null?(transportAction=="cancel"?"queued":"joining"):seats.Phase=="allocated"?"locked":seats.Phase=="filling"?"filling":"queued";
            if(presentationStage!=null)state=presentationStage;
            var copy=new Dictionary<string,string>{
                {"RoleCaption",roleName},{"MapTitle","等待地图信息"},{"ModeSubtitle","50 席位集结"},{"RuleCaption","私人任务与身份将在对局中揭晓"},
                {"PopulationLabel","本场已集结"},{"PopulationValue",seats==null?"— / 50":(seats.Humans+seats.Bots)+" / 50"},
                {"HumanCount",seats==null?"真人 —":"真人 "+seats.Humans},{"BotCount",seats==null?"机器人 —":"机器人 "+seats.Bots},
                {"WaitTimer",seats==null?"等待匹配确认":"等待计时信息"},
                {"StatusHint",seats==null?"入队结果尚未确认。":seats.Phase=="allocated"?"阵容已锁定，正在准备入场。":"人数以当前匹配结果为准。"},
                {"MainActionLabel",CanCancel?"取消匹配":cancelPending?"取消结果待确认":seats==null?"等待确认…":"暂不可取消"}
            };
            if(cancelPending){copy["StatusTitle"]="取消结果待确认";copy["StatusHint"]="正在确认取消结果，请稍候。";}
            if(seats!=null && seats.Phase=="allocated"){copy["StatusTitle"]="阵容已锁定";copy["StatusHint"]="等待原对局入场许可。";copy["MainActionLabel"]="准备入场…";}
            if(rejection!=null){copy["StatusTitle"]="暂时无法加入匹配";copy["PhaseLabel"]="匹配不可用";copy["WaitTimer"]="本次没有加入队列";copy["StatusHint"]="返回大厅后可重新检查。";copy["MainActionLabel"]="匹配暂不可用";copy["ModalBody1"]=rejection;}
            if(state=="loading"||state=="syncing"){copy["StatusTitle"]=state=="loading"?"加载副本":"等待场景同步";copy["WaitTimer"]="以服务器确认为准";copy["StatusHint"]="收到完整对局状态后进入。";copy["MainActionLabel"]=state=="loading"?"加载中…":"同步中…";}
            if(transportTitle!=null){copy["StatusTitle"]=transportTitle;copy["PhaseLabel"]=transportTitle;copy["StatusHint"]=transportHint;copy["WaitTimer"]="开发匹配 · 以服务器确认为准";copy["MainActionLabel"]=transportAction=="retry"?"重试查询":transportAction=="return"?"返回大厅":CanCancel?"取消匹配":"请稍候…";}
            copy["MapTitle"]="开天序厅 · 开发地图";
            copy["LockedPopulation"]=seats==null?"席位信息待确认":"真人 "+seats.Humans+"  ·  机器人 "+seats.Bots;
            copy["LoadStage"]=state=="syncing"?"本地场景已校验，等待权威快照":"正在校验本地场景与连接";
            if(state=="loading"||state=="syncing"){copy["PopulationLabel"]=state=="syncing"?"场景资源就绪":"本地场景校验";copy["PopulationValue"]=state=="syncing"?"已就绪":"校验中";}
            if(compact){DrawCompact(state,copy);return;}
            Draw(state,false,copy);
            if(modal!=null)Draw(modal,true,copy);
        }

        private void Draw(string state, bool overlay, Dictionary<string,string> copy)
        {
            foreach(var entry in catalog.states){
                if(entry.name!=state)continue;
                bool inModal=false;
                foreach(var n in entry.nodes){
                    if(n.id=="ModalScrim")inModal=true;
                    if(overlay!=inModal)continue;
                    var portrait=n.id=="HeroPortrait" && appearance=="appearance_male_01"?FindNode("queued_male","HeroPortrait"):null;
                    var rect=RectNode(n.id,root,portrait!=null?portrait.rect:n.rect);
                    if(n.type=="text"){
                        var text=rect.gameObject.AddComponent<LobbyBaselineText>();text.font=n.svg.Contains("700")?bold:regular;text.fontSize=Mathf.RoundToInt(n.size);
                        text.raycastTarget=false;text.supportRichText=false;
                        Color color;ColorUtility.TryParseHtmlString(n.color=="white"?"#FFFFFF":n.color,out color);text.color=color;
                        text.alignment=n.center?TextAnchor.UpperCenter:TextAnchor.UpperLeft;text.horizontalOverflow=HorizontalWrapMode.Overflow;text.verticalOverflow=VerticalWrapMode.Overflow;
                        float width=n.center?Mathf.Max(n.rect[2],900):n.rect[2];
                        rect.anchoredPosition=new Vector2(n.center?n.anchorX-width/2:n.anchorX,-n.baseline);rect.sizeDelta=new Vector2(width,100);
                        text.contentWidth=n.id=="RoleCaption"?700:n.id=="MapTitle"||n.id=="StatusHint"?620:n.id.StartsWith("ModalBody")?800:0;
                        string value;text.SetContent(copy.TryGetValue(n.id,out value)?value:n.text);
                        if(n.svg.Contains("stroke=")){var outline=rect.gameObject.AddComponent<Outline>();outline.effectColor=new Color32(36,69,102,255);outline.effectDistance=new Vector2(1.5f,-1.5f);}
                        continue;
                    }
                    if(n.id=="LoadFill"&&state=="loading")rect.sizeDelta=new Vector2(0,rect.sizeDelta.y);
                    string asset=n.asset;
                    if(portrait!=null)asset=portrait.asset;
                    int index;
                    if(n.id.StartsWith("Seat") && int.TryParse(n.id.Substring(4),out index)){
                        string id=seats==null || index>seats.Humans+seats.Bots?"seat_empty":index<=seats.Humans?"seat_human":"seat_bot";
                        asset="UI07/"+id;
                    }
                    var image=rect.gameObject.AddComponent<Image>();image.raycastTarget=n.id=="ModalScrim";
                    if(!string.IsNullOrEmpty(asset)){image.sprite=Art(asset);if(asset.EndsWith("panel_celestial"))image.type=Image.Type.Sliced;}else image.color=Color.clear;
                    if(n.type!="button")continue;
                    var hit=RectNode(n.id+" touch",root,n.hit);var touch=hit.gameObject.AddComponent<Image>();touch.color=Color.clear;
                    var button=hit.gameObject.AddComponent<Button>();button.targetGraphic=image;
                    string evt=n.@event;
                    button.interactable=evt=="HelpRequested" || evt=="ModalClosed" || (evt=="LobbyRequested" && rejection!=null)
                        || (evt=="CancelRequested"&&MainEnabled)
                        || ((evt=="BackRequested" || evt=="CancelRequested" || evt=="CancelConfirmed") && CanCancel);
                    if(!button.interactable)image.color=new Color(.55f,.55f,.55f,1);
                    button.onClick.AddListener(()=>Handle(evt));
                }
            }
        }

        private LobbyView.Node FindNode(string state,string id){foreach(var s in catalog.states)if(s.name==state)foreach(var n in s.nodes)if(n.id==id)return n;throw new InvalidOperationException("Missing UI07 node "+id);}
        private Sprite Art(string path)
        {
            Sprite sprite;if(sprites.TryGetValue(path,out sprite))return sprite;
            var texture=CivilizationReset.Content.ContentAssets.Load<Texture2D>(path);if(!texture)throw new InvalidOperationException("Missing match art: "+path);
            sprite=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),200,0,SpriteMeshType.FullRect,path.EndsWith("panel_celestial")?new Vector4(300,240,320,220):Vector4.zero);
            sprites[path]=sprite;return sprite;
        }
        private static RectTransform RectNode(string name,Transform parent,float[] rect){var value=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();value.SetParent(parent,false);value.anchorMin=value.anchorMax=value.pivot=new Vector2(0,1);value.anchoredPosition=new Vector2(rect[0],-rect[1]);value.sizeDelta=new Vector2(rect[2],rect[3]);return value;}
        private static void DestroyOwned(UnityEngine.Object value){if(Application.isPlaying)UnityEngine.Object.Destroy(value);else UnityEngine.Object.DestroyImmediate(value);}
        public void Dispose(){if(disposed)return;disposed=true;if(root){root.gameObject.SetActive(false);DestroyOwned(root.gameObject);}foreach(var sprite in sprites.Values)DestroyOwned(sprite);sprites.Clear();}
    }
}
