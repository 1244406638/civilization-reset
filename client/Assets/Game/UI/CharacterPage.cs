using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace CivilizationReset
{
    // UI04 development adapter. The server decides capacity, ownership and entry destination.
    public sealed partial class CharacterPage : MonoBehaviour
    {
        [Serializable] private sealed class Role { public string role_id,player_id,world_id,display_name,base_avatar_id,appearance_id,onboarding_state,onboarding_checkpoint,onboarding_completion_kind; public int level; }
        [Serializable] private sealed class Profile { public string player_id,world_id,role_id; public int revision; }
        [Serializable] private sealed class Context { public string context_version,session_handle,account_scope,world_id; public Profile profile; public int recovery_version,profile_version; public bool can_create; public Role[] roles; }
        [Serializable] private sealed class Entry { public string destination,checkpoint_id,navigation_id,server_id,role_id; }
        [Serializable] private sealed class Result {public string kind;public Role role;public Entry entry;public Error error;}
        [Serializable] private sealed class OperationStatus {public string kind,server_id,operation,mutation_id;public Result result;}
        [Serializable] private sealed class StatusRequest {public string server_id,operation,mutation_id;}
        [Serializable] private sealed class Error { public string code; }
        [Serializable] private sealed class ContextRequest { public string server_id; }
        [Serializable] private sealed class CreateRequest { public int recovery_version=1;public string server_id,session_handle,context_version,mutation_id,appearance_id,normalized_name; }
        [Serializable] private sealed class EnterRequest { public int recovery_version=1;public string server_id,session_handle,mutation_id,role_id; }
        private string token,serverId,appearance="appearance_female_01";
        private Context context; private Role selected; private bool prepared,busy; private InputField input;
        private EntryAnnouncements announcements;private PolicyReader information;private bool informationOpen,nameError,portraitReady=true;
        private string message="";private int candidate=-1;private float lastRandom=-1;private bool leaveConfirm;
        private string account,journalPath;private CharacterRecovery.Operation pending;private bool recoveryBlocked,foreground=true,retryBegun,waitShown,authExpired;
        private readonly TrainingSaveRetry recoveryRetry=new TrainingSaveRetry();private UnityWebRequest active;private int generation;
        private readonly System.Collections.Generic.Dictionary<string,Sprite> sprites=new System.Collections.Generic.Dictionary<string,Sprite>();
        private Sprite Art(string key){Sprite s;if(sprites.TryGetValue(key,out s))return s;var t=CivilizationReset.Content.ContentAssets.Load<Texture2D>("UI04/"+key);if(!t)return null;s=Sprite.Create(t,new Rect(0,0,t.width,t.height),new Vector2(.5f,.5f),200);sprites[key]=s;return s;}
        private static int Count(string s){int n=0;for(int i=0;i<s.Length;i++,n++)if(char.IsHighSurrogate(s[i])&&i+1<s.Length&&char.IsLowSurrogate(s[i+1]))i++;return n;}
        private static int NicknameCount(string value)
        {
            try{return Count((value??"").Normalize(NormalizationForm.FormKC).Trim());}
            catch(ArgumentException){return Count(value??"");}
        }
        private static bool TryNickname(string value,out string name,out string error)
        {
            name="";error="昵称仅允许汉字、字母或数字。";
            try{name=(value??"").Normalize(NormalizationForm.FormKC).Trim();}catch(ArgumentException){return false;}
            if(Count(name)<2||Count(name)>10){error="昵称需为2—10个字。";return false;}
            for(int i=0;i<name.Length;i++){
                var category=System.Globalization.CharUnicodeInfo.GetUnicodeCategory(name,i);
                if(category!=System.Globalization.UnicodeCategory.UppercaseLetter&&category!=System.Globalization.UnicodeCategory.LowercaseLetter&&category!=System.Globalization.UnicodeCategory.TitlecaseLetter&&category!=System.Globalization.UnicodeCategory.ModifierLetter&&category!=System.Globalization.UnicodeCategory.OtherLetter&&category!=System.Globalization.UnicodeCategory.DecimalDigitNumber)return false;
                if(char.IsHighSurrogate(name[i]))i++;
            }
            error="";return true;
        }
        private void InputChanged(){nameError=false;message="";Text("NameHint","允许 2—10 个汉字、字母或数字");Text("NameCount",NicknameCount(input.text)+" / 10");SaveDraft();RefreshInputVisual();}
        private void SaveDraft(){if(selected==null&&input&&!string.IsNullOrEmpty(account))CharacterRecovery.SaveDraft(account,serverId,input.text,appearance);}
        public static void Open(BootPage previous,string session,string server,string world=null)
        {
            var page=new GameObject("UI04 Character",typeof(RectTransform),typeof(BootPage),typeof(CharacterPage));
            page.transform.SetParent(previous.transform.parent,false);var r=page.GetComponent<RectTransform>();r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;
            var boot=page.GetComponent<BootPage>();boot.ResourceFolder="UI04";boot.Initialize(CivilizationReset.Content.ContentAssets.Load<Font>("GameUI/PrototypeChinese"),null);
            var character=page.GetComponent<CharacterPage>();character.token=session;character.serverId=server;character.formalWorld=world;character.formal=DevelopmentSession.Mode=="wechat-mini";character.account=DevelopmentIdentity.AccountId;character.Prepare();
            if(!string.IsNullOrEmpty(character.account)){var draft=CharacterRecovery.GetDraft(character.account,server);if(draft!=null){character.appearance=draft.Appearance;character.input.text=draft.Name;}}
            character.StartCoroutine(character.LoadContext());
            previous.gameObject.SetActive(false);Destroy(previous.gameObject);
        }
        private Transform Node(string id){return transform.Find(id);}
        private void Show(string id,bool visible){var n=Node(id);if(n)n.gameObject.SetActive(visible);}
        private void Text(string id,string value){var n=Node(id);if(n){var t=n.GetComponentInChildren<Text>(true);if(t)t.text=value;}}
        public void Prepare()
        {
            if(prepared)return;prepared=true;
            EnsureDetailRow("OutfitRow","当前装扮","icon_hanger",657);EnsureDetailRow("OnboardingRow","新手引导","icon_book",717);
            ApplyTypography();
            var scrim=Node("ModalScrim");if(scrim)scrim.GetComponentInChildren<Image>(true).raycastTarget=true;
            foreach(var id in new[]{"ModalScrim","ModalPanel","ModalBadge","ModalIcon","ModalTitle","ModalBody1","ModalBody2","EnteringSpinner","SessionReturn","create_failed_left","create_failed_right","enter_failed_left","enter_failed_right","leave_confirm_left","leave_confirm_right"})Show(id,false);
            var n=Node("NameInput");if(n){var value=Node("NameText").GetComponentInChildren<Text>(true);var field=new GameObject("NicknameField",typeof(RectTransform),typeof(Image),typeof(InputField));var r=field.GetComponent<RectTransform>();r.SetParent(n,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(1107,-659);r.sizeDelta=new Vector2(397,68);var hit=field.GetComponent<Image>();hit.color=Color.clear;value.transform.SetParent(r,false);value.rectTransform.anchorMin=Vector2.zero;value.rectTransform.anchorMax=Vector2.one;value.rectTransform.offsetMin=value.rectTransform.offsetMax=Vector2.zero;value.alignment=TextAnchor.MiddleLeft;value.font=CivilizationReset.Content.ContentAssets.Load<Font>("GameUI/LobbyChineseRegular");value.fontStyle=FontStyle.Normal;value.supportRichText=false;input=field.GetComponent<InputField>();input.targetGraphic=hit;input.textComponent=value;input.lineType=InputField.LineType.SingleLine;input.onValueChanged.AddListener(_=>InputChanged());input.onEndEdit.AddListener(_=>{if(string.IsNullOrEmpty(Input.compositionString)){CompleteInput();}});var placeholder=Instantiate(value,r);placeholder.text="请输入昵称";placeholder.fontSize=28;placeholder.color=new Color(.35f,.45f,.55f);placeholder.fontStyle=FontStyle.Normal;input.placeholder=placeholder;}
            information=new PolicyReader(transform,CloseInformation,InformationAction);information.Close();announcements=new EntryAnnouncements(this,information,()=>foreground,"返回角色页");
            Render();
        }
        private void CompleteInput(){
            string normalized,error;bool valid=TryNickname(input.text,out normalized,out error);
            if(valid)input.text=normalized;else {try{input.text=input.text.Normalize(NormalizationForm.FormKC).Trim();}catch(ArgumentException){}}
            InputChanged();nameError=!valid;if(nameError)Message(error);RefreshInputVisual();
        }
        private void RefreshInputVisual(){
            if(!input)return;var node=Node("NameInput");var plate=node?node.GetComponentInChildren<Image>(true):null;
            SetColor("NameHint",nameError?new Color(166/255f,68/255f,45/255f):new Color(88/255f,117/255f,143/255f));
            if(plate)plate.sprite=Art(nameError?"plaque_error":input.isFocused?"plaque_focus":"plaque_normal");
            if(inputParent){var image=input.GetComponent<Image>();image.sprite=Art(nameError?"plaque_error":input.isFocused?"plaque_focus":"plaque_normal");image.color=Color.white;}
        }
        private void InformationAction(){if(announcements!=null&&announcements.IsOpen)announcements.Action();else CloseInformation();}
        private void CloseInformation(){announcements?.Close();informationOpen=false;information.Close();Render();}
        private void OpenInformation(string id){
            if(input)input.DeactivateInputField();informationOpen=true;
            string title=id=="Help"?"角色帮助":id=="Notice"?"公告":"角色页设置";
            string body=id=="Help"?"选择初始外观并填写2—10个汉字、字母或数字。外观不影响初始能力。完成输入不会创建角色。创建结果未知时请查询原操作，已有角色进入失败无需重新创建。返回选服后可恢复本次应用中的同账号同服草稿。":id=="Notice"?"正在加载公告…":"本页暂无可调整设置。外观在创建表单选择；音量等全局设置尚未在此接入。";
            information.Open(title,body,id,false);information.ConfigureStatus("角色资料保持不变",false,"返回角色页",dialog:true);if(id=="Notice")announcements.Open(token);Render();
        }
        private bool RefreshPortrait(){
            string key=appearance=="appearance_female_01"?"portrait_female":appearance=="appearance_male_01"?"portrait_male":null;
            var sprite=key==null?null:Art(key);portraitReady=sprite;
            Show("Portrait_female",portraitReady&&key=="portrait_female");Show("Portrait_male",portraitReady&&key=="portrait_male");
            if(sprite){var image=Node(key=="portrait_female"?"Portrait_female":"Portrait_male").GetComponentInChildren<Image>(true);image.sprite=sprite;}
            Show("PortraitPlaceholder",!portraitReady);Show("PortraitFailedText",!portraitReady);Show("PortraitRetry",!portraitReady);return portraitReady;
        }
        private void EnsureDetailRow(string id,string caption,string icon,float baseline){
            var root=Node(id);if(!root||root.Find("Detail value"))return;
            var badge=ServerListView.Rect("Detail icon",root,1078,baseline-27,32,32).gameObject.AddComponent<Image>();badge.sprite=Art(icon);badge.color=new Color(.07f,.23f,.39f);badge.raycastTarget=false;
            foreach(var value in new[]{false,true}){var label=ServerListView.Rect(value?"Detail value":"Detail caption",root,value?1438:1130,baseline-31,value?200:300,43).gameObject.AddComponent<Text>();label.font=CivilizationReset.Content.ContentAssets.Load<Font>("GameUI/LobbyChineseRegular");label.fontSize=value?25:23;label.color=new Color(.07f,.23f,.39f);label.raycastTarget=false;label.supportRichText=false;label.alignment=value?TextAnchor.MiddleRight:TextAnchor.MiddleLeft;label.text=value?"":caption;ServerTypography.Baseline(label,baseline);}
        }
        private void DetailValue(string id,string value){var node=Node(id);if(node){var label=node.Find("Detail value");if(label)label.GetComponent<Text>().text=value;}}
        private void ApplyTypography()
        {
            var ink=new Color(18/255f,58/255f,99/255f);var hint=new Color(88/255f,117/255f,143/255f);
            foreach(var id in new[]{"Title","AppearanceHeading","NameHeading","RoleName","RoleLevel","RoleOutfit","OutfitRow","OnboardingRow"})SetColor(id,ink);
            foreach(var id in new[]{"Subtitle","AppearanceHint","NameHint","NameCount","SelectHint"})SetColor(id,hint);
            foreach(var id in new[]{"ServerLabel","GameCaption"}){SetColor(id,Color.white);var t=Node(id).GetComponentInChildren<Text>(true);t.alignment=TextAnchor.MiddleLeft;var shadow=t.gameObject.AddComponent<Shadow>();shadow.effectColor=new Color(0,.08f,.16f,.85f);shadow.effectDistance=new Vector2(1,-1);}
            foreach(var id in new[]{"AppearanceHeading","NameHeading","NameHint","RoleName","RoleOutfit"}){var node=Node(id);if(node)node.GetComponentInChildren<Text>(true).alignment=TextAnchor.MiddleLeft;}
            foreach(var id in new[]{"NameCount","RoleLevel"}){var node=Node(id);if(node)node.GetComponentInChildren<Text>(true).alignment=TextAnchor.MiddleRight;}
            foreach(var id in new[]{"PrimaryLabel","PortraitRetry","leave_confirm_right","create_failed_right","enter_failed_right"})SetColor(id,Color.white);
            SetColor("NameText",ink);
        }
        private void SetColor(string id,Color color){var n=Node(id);if(n){var text=n.GetComponentInChildren<Text>(true);if(text)text.color=color;}}
        private IEnumerator Request(string path,string body,Action<long,string> done)
        {
            string url;if(!ServiceEndpoint.TryUrl(path,out url)){done(0,null);yield break;}
            int expected=generation;
            using(var r=new UnityWebRequest(url,"POST")){active=r;var bytes=System.Text.Encoding.UTF8.GetBytes(body);r.uploadHandler=new UploadHandlerRaw(bytes);r.downloadHandler=new DownloadHandlerBuffer();r.SetRequestHeader("Content-Type","application/json");yield return DevelopmentSession.Ready(token);DevelopmentSession.Authorize(r,token);r.timeout=8;r.redirectLimit=0;yield return r.SendWebRequest();DevelopmentSession.Observe(r,token);if(active==r)active=null;if(expected!=generation||!foreground||!isActiveAndEnabled)yield break;if(r.responseCode==401)authExpired=true;done(r.responseCode,r.result==UnityWebRequest.Result.Success?r.downloadHandler.text:null);}
        }
        private static bool ValidWorldProfile(Context value)
        {
            if(value.profile_version==0)return true; // Older fixtures/servers keep the existing recovery path.
            if(value.profile_version!=1||string.IsNullOrEmpty(value.world_id)||value.roles==null||value.roles.Length>1)return false;
            // JsonUtility may materialize a JSON null nested object as a default instance in a player.
            // Accept only an entirely empty profile for an empty role list; never discard populated identifiers.
            if(value.roles.Length==0)return value.profile==null||(string.IsNullOrEmpty(value.profile.player_id)&&string.IsNullOrEmpty(value.profile.world_id)&&string.IsNullOrEmpty(value.profile.role_id)&&value.profile.revision==0);
            var p=value.profile;var r=value.roles[0];
            return p!=null&&r!=null&&!string.IsNullOrEmpty(p.player_id)&&p.revision>0&&p.world_id==value.world_id&&r.world_id==value.world_id&&r.player_id==p.player_id&&r.role_id==p.role_id;
        }
        private IEnumerator FetchContext()
        {
            if(formal){yield return FetchFormalContext();yield break;}
            context=null;
            yield return Request("/character/context",JsonUtility.ToJson(new ContextRequest{server_id=serverId}),(code,body)=>{
                try{if(body!=null)context=JsonUtility.FromJson<Context>(body);}catch{context=null;}
                if(context!=null&&(string.IsNullOrEmpty(account)||context.account_scope!=account||string.IsNullOrEmpty(context.session_handle))){context=null;Message("角色服务缺少账号恢复信息，请更新开发服务。");}
                else if(context!=null&&!ValidWorldProfile(context)){context=null;Message("世界角色档案不一致，已停止创建，请重试或联系开发者。");}
                else if(context==null)Message(code==401?"登录已失效，请返回选服重新登录。":"角色服务暂不可用，请重试。");
                else if(context.recovery_version!=1)Message("开发服务需更新，当前不能创建或进入角色。");
            });
        }
        private IEnumerator LoadContext()
        {
            if(!isActiveAndEnabled||!foreground||busy)yield break;busy=true;Render();yield return FetchContext();
            if(!formal&&!string.IsNullOrEmpty(account))try{
                journalPath=CharacterRecovery.PathFor(Application.persistentDataPath,account,serverId);
                pending=CharacterRecovery.Read(journalPath,account,serverId);recoveryBlocked=false;
                if(pending!=null)BeginRecovery();
            }catch{recoveryBlocked=true;Message("操作日志无法读取，已停止提交，请保留日志以便恢复。");}
            busy=false;Render();if(pending!=null&&!recoveryBlocked&&!authExpired)yield return ResolveOperation();
        }
        private void Render()
        {
            bool existing=context!=null&&context.roles!=null&&context.roles.Length>0;if(existing&&selected==null)selected=context.roles[0];
            bool create=selected==null;
            if(selected!=null)appearance=selected.appearance_id;
            foreach(var sex in new[]{"male","female"}){bool chosen=appearance=="appearance_"+sex+"_01";var n=Node("Appearance_"+sex);var image=n.GetComponentInChildren<Image>(true);image.sprite=Art(chosen?"btn_compact_normal":"btn_secondary_normal");var size=image.rectTransform.sizeDelta;size.y=chosen?73:63;image.rectTransform.sizeDelta=size;var b=n.GetComponentInChildren<Button>(true);var state=b.spriteState;state.pressedSprite=Art(chosen?"btn_compact_pressed":"btn_secondary_pressed");b.spriteState=state;SetColor("Appearance_"+sex,chosen?Color.white:new Color(.07f,.23f,.39f));var label=n.GetComponentInChildren<Text>(true);label.fontStyle=FontStyle.Normal;label.font=CivilizationReset.Content.ContentAssets.Load<Font>("GameUI/LobbyChineseRegular");ServerTypography.Baseline(label,chosen?517:511);}
            // The reference layout contains every visual state. Only the current state may remain visible.
            foreach(var id in new[]{"PortraitPlaceholder","PortraitLoadingSpinner","PortraitLoadingText","PortraitFailedText","PortraitRetry","CreatingSpinner","CreateAnother","OutfitCaption"})Show(id,false);
            foreach(var id in new[]{"AppearanceHeading","Appearance_male","Appearance_female","AppearanceHint","NameHeading","NameInput","NameText","RandomName","NameHint","NameCount"})Show(id,create);
            foreach(var id in new[]{"RoleCard","RoleThumb","RoleName","RoleLevel","RoleOutfit","RoleSelectedMarker","OutfitRow","OnboardingRow","SelectHint"})Show(id,!create);
            RefreshPortrait();
            Text("ServerLabel","当前服务器："+serverId);Text("Title",create?"创建角色":"选择角色");Text("Subtitle",create?"选择外观并填写昵称":"选择角色，进入属于你的世界。");
            Text("NameHint",string.IsNullOrEmpty(message)?"允许 2—10 个汉字、字母或数字":message);Text("NameCount",create?(input==null?"0 / 10":NicknameCount(input.text)+" / 10"):"");
            foreach(var button in GetComponentsInChildren<Button>(true)){if(information!=null&&button.transform.IsChildOf(information.Root))continue;button.interactable=!busy&&!informationOpen;}
            bool recoverable=context!=null&&context.recovery_version==1&&!recoveryBlocked&&!authExpired;
            if(input)input.interactable=!busy&&!leaveConfirm&&!informationOpen&&pending==null&&recoverable&&context.can_create;
            foreach(var id in new[]{"Appearance_female","Appearance_male","RandomName"}){var item=Node(id);if(item)item.GetComponentInChildren<Button>(true).interactable=!busy&&!informationOpen&&pending==null&&recoverable&&context.can_create&&create;}
            Text("PrimaryLabel",busy?"处理中…":pending!=null?"查询原操作":context==null?"重试加载":create?"创建角色":"进入游戏");var primary=Node("PrimaryAction");if(primary)primary.GetComponentInChildren<Button>().interactable=!busy&&!informationOpen&&!recoveryBlocked&&!authExpired&&(pending!=null||context==null||recoverable&&(!create||context.can_create));
            Text("SelectHint",!string.IsNullOrEmpty(message)?message:selected!=null&&!string.IsNullOrEmpty(selected.player_id)?"UID："+selected.player_id:"");
            if(selected!=null){var thumb=Node("RoleThumb").GetComponentInChildren<Image>(true);thumb.sprite=Art(appearance=="appearance_male_01"?"portrait_thumb_male":"portrait_thumb_female");Text("RoleName",selected.display_name);Text("RoleLevel",formal?"":"Lv. "+selected.level);Text("RoleOutfit","初始装扮");DetailValue("OutfitRow","初始装扮");DetailValue("OnboardingRow",(selected.onboarding_completion_kind=="finished"?"已完成":selected.onboarding_completion_kind=="skipped"?"已跳过":"待完成"));}
            if(create&&!portraitReady&&pending==null&&context!=null){Text("PrimaryLabel","重试立绘");}
            RefreshInputVisual();RefreshCompact();if(informationOpen)information.Root.SetAsLastSibling();
        }
        private void Message(string text){message=text;Text("NameHint",text);Text("SelectHint",text);}
        private IEnumerator CreateRole()
        {
            if(!isActiveAndEnabled||!foreground||context==null||!context.can_create||selected!=null||context.recovery_version!=1||busy||pending!=null||recoveryBlocked||authExpired)yield break;
            if(!portraitReady){Message("当前立绘不可用，请先重试加载。");yield break;}
            if(!string.IsNullOrEmpty(Input.compositionString)){Message("请先完成昵称输入。");yield break;}
            string name,error;if(!TryNickname(input?input.text:"",out name,out error)){nameError=true;Message(error);RefreshInputVisual();yield break;}
            if(formal){yield return CreateFormalRole(name);yield break;}
            if(!SaveOperation(new CharacterRecovery.Operation{account=account,server=serverId,kind="create",id=Guid.NewGuid().ToString("N"),contextVersion=context.context_version,appearance=appearance,name=name,started=DateTime.UtcNow.Ticks}))yield break;
            yield return SubmitOperation();
        }
        [Serializable] private sealed class RestoreRequest {public string server_id,role_id,manifest_version,protocol_version;public int client_build;}
        [Serializable] private sealed class RestoreServer {public string server_id,world_id;}
        [Serializable] private sealed class RestoreTutorial {public string state,checkpoint_id;public int revision;}
        [Serializable] private sealed class RestoreMatch {public string ticket_id,match_id,actor_id,world_id,status;public bool alive;}
        [Serializable] private sealed class RestoreData {public RestoreMatch active_match;public string recovery_match_id;public string entry_state;public Role player_snapshot;public RestoreServer selected_server;public RestoreTutorial tutorial_state;public int profile_revision;public bool matching_available,match_status_available,previous_match_absent;}
        [Serializable] private sealed class RestoreReply {public RestoreData data;public string code;}
        private bool ValidRestore(RestoreData value)
        {
            if(value==null||selected==null||context==null||value.profile_revision<1||value.player_snapshot==null||value.selected_server==null||value.tutorial_state==null||value.matching_available)return false;
            var player=value.player_snapshot;var target=value.selected_server;var tutorial=value.tutorial_state;
            bool route=(value.entry_state=="lobby"&&tutorial.state=="completed")||(value.entry_state=="tutorial"&&(tutorial.state=="not_started"||tutorial.state=="in_progress"));
            if(value.entry_state=="reconnect")route=value.match_status_available&&value.active_match!=null&&value.active_match.actor_id==selected.player_id&&value.active_match.world_id==context.world_id&&!string.IsNullOrEmpty(value.active_match.ticket_id)&&(value.active_match.status=="waiting"||value.active_match.status=="assigned"||value.active_match.status=="loading"||value.active_match.status=="ready"||value.active_match.status=="started"&&value.active_match.alive);
            if(value.entry_state=="result")route=value.match_status_available&&Guid.TryParse(value.recovery_match_id,out _);
            return player.role_id==selected.role_id&&player.player_id==selected.player_id&&player.world_id==context.world_id&&target.server_id==serverId&&target.world_id==context.world_id&&!string.IsNullOrEmpty(player.display_name)&&!string.IsNullOrEmpty(tutorial.checkpoint_id)&&tutorial.revision>=0&&route;
        }
        private IEnumerator RestoreEntry()
        {
            if(busy||selected==null||context==null||authExpired||!foreground)yield break;
            BootstrapClient.Config config=null;try{var asset=CivilizationReset.Content.ContentAssets.Load<TextAsset>("BootstrapConfig");if(asset)config=JsonUtility.FromJson<BootstrapClient.Config>(asset.text);}catch{}
            if(config==null||config.client_build<1||string.IsNullOrEmpty(config.bundled_manifest)||string.IsNullOrEmpty(config.protocol_version)){Message("进入配置缺失，请更新客户端。");Render();yield break;}
            busy=true;Message("正在恢复角色档案…");Render();RestoreReply reply=null;long status=0;
            string payload=JsonUtility.ToJson(new RestoreRequest{server_id=serverId,role_id=selected.role_id,client_build=config.client_build,manifest_version=CivilizationReset.Content.ContentRuntime.Instance.Enabled?CivilizationReset.Content.ContentRuntime.Instance.ManifestVersion:config.bundled_manifest,protocol_version=config.protocol_version});
            string endpoint;string recovery=ServiceEndpoint.TryUrl("/v1/match/current",out endpoint)?RoomPreviewPage.RecoveryHint(endpoint+"|"+serverId+"|"+selected.role_id):null;
            if(Guid.TryParse(recovery,out _))payload=payload.Substring(0,payload.Length-1)+",\"recovery_match_id\":\""+recovery+"\"}";
            yield return Request("/v1/sessions/enter",payload,(code,body)=>{status=code;try{if(body!=null)reply=JsonUtility.FromJson<RestoreReply>(body);}catch{}});
            busy=false;
            if(status==200&&reply!=null&&reply.data!=null&&reply.data.entry_state=="update_required"){
                if(reply.data.previous_match_absent){if(ServiceEndpoint.TryUrl("/v1/match/current",out endpoint)&&!CivilizationReset.Content.ContentRuntime.Instance.ReleaseMatch(endpoint+"|"+serverId+"|"+selected.role_id)){Message("原对局已结束，但资源引用清理失败，请重试。");Render();yield break;}}
                Message("客户端或资源版本已更新，请重新打开游戏完成更新后再进入。");Render();yield break;}
            if(status!=200||reply==null||!ValidRestore(reply.data)){Message(authExpired?"登录已失效，请重新登录。":"档案恢复失败，原角色已保留，请重试。");Render();yield break;}
            selected.display_name=reply.data.player_snapshot.display_name;
            if(formal){Message("正式档案已恢复，下一步为"+(reply.data.entry_state=="tutorial"?"新手引导":reply.data.entry_state=="lobby"?"大厅":"对局恢复")+"；该页面的正式接入尚未完成。");Render();yield break;}
            TutorialEntryPage.Open(this,token,serverId,selected.role_id,reply.data.entry_state,reply.data.entry_state=="reconnect"?reply.data.active_match.ticket_id:null,reply.data.entry_state=="result"?reply.data.recovery_match_id:null);
        }
        private IEnumerator EnterRole()
        {
            if(!isActiveAndEnabled||!foreground||context==null||context.recovery_version!=1||selected==null||busy||pending!=null||recoveryBlocked||authExpired)yield break;
            if(context.profile_version==1){yield return RestoreEntry();yield break;}
            if(!SaveOperation(new CharacterRecovery.Operation{account=account,server=serverId,kind="enter",id=Guid.NewGuid().ToString("N"),role=selected.role_id,started=DateTime.UtcNow.Ticks}))yield break;
            yield return SubmitOperation();
        }
        private void BeginRecovery(){if(retryBegun)return;retryBegun=true;waitShown=false;recoveryRetry.Begin(Time.realtimeSinceStartup,Math.Max(0,(DateTime.UtcNow.Ticks-pending.started)/(double)TimeSpan.TicksPerSecond));}
        private bool SaveOperation(CharacterRecovery.Operation value)
        {
            try{journalPath=CharacterRecovery.PathFor(Application.persistentDataPath,account,serverId);CharacterRecovery.Write(journalPath,value);pending=value;retryBegun=false;BeginRecovery();return true;}
            catch{recoveryBlocked=true;Message("无法保存操作日志，未发送请求。请检查存储后重新进入。");Render();return false;}
        }
        private static Result ParseResult(string body){try{return string.IsNullOrEmpty(body)?null:JsonUtility.FromJson<Result>(body);}catch{return null;}}
        private bool ApplyResult(Result result)
        {
            if(result==null||pending==null)return false;
            bool created=pending.kind=="create"&&result.kind=="created"&&result.role!=null&&!string.IsNullOrEmpty(result.role.role_id)&&result.role.display_name==pending.name&&result.role.appearance_id==pending.appearance;
            bool entered=pending.kind=="enter"&&result.kind=="entered"&&result.entry!=null&&result.entry.server_id==serverId&&result.entry.role_id==pending.role&&!string.IsNullOrEmpty(result.entry.navigation_id)&&(result.entry.destination=="tutorial"||result.entry.destination=="lobby");
            bool rejected=result.kind=="rejected"&&result.error!=null&&!string.IsNullOrEmpty(result.error.code);
            if(!created&&!entered&&!rejected)return false;
            try{File.Delete(journalPath);}catch{Message("结果已返回，但日志清理失败，请继续查询原操作。");return false;}
            string role=pending.role;pending=null;retryBegun=false;
            if(created){selected=result.role;if(context!=null)context.roles=new[]{selected};CharacterRecovery.ClearDraft(account,serverId);Message("角色已创建，请进入游戏。");}
            if(rejected){Message(result.error.code=="NAME_REJECTED"?"昵称未通过项目审核规则，请修改后重试。":result.error.code=="NAME_TAKEN"?"昵称已被使用，请换一个。":result.error.code=="CONTEXT_CHANGED"?"角色资料已变化，请重新进入角色页。":"操作未完成："+result.error.code);if(result.error.code=="CONTEXT_CHANGED")context=null;}
            Render();
            if(entered&&CharacterRecovery.ConsumeNavigation(account,serverId,result.entry.navigation_id)){if(context!=null&&context.profile_version==1)StartCoroutine(RestoreEntry());else TutorialEntryPage.Open(this,token,serverId,role,result.entry.destination);}
            return true;
        }
        private IEnumerator SubmitOperation()
        {
            if(pending==null||context==null||context.recovery_version!=1||authExpired||!foreground)yield break;
            busy=true;Message("正在提交，请稍候。");Render();string body=null;
            string payload=pending.kind=="create"?JsonUtility.ToJson(new CreateRequest{server_id=serverId,session_handle=context.session_handle,context_version=pending.contextVersion,mutation_id=pending.id,appearance_id=pending.appearance,normalized_name=pending.name}):JsonUtility.ToJson(new EnterRequest{server_id=serverId,session_handle=context.session_handle,mutation_id=pending.id,role_id=pending.role});
            yield return Request(pending.kind=="create"?"/characters":"/character/enter",payload,(code,response)=>body=response);
            busy=false;recoveryRetry.QueryFinished(Time.realtimeSinceStartup);
            if(!ApplyResult(ParseResult(body))){Message(authExpired?"登录失效，请重新登录后恢复原操作。":"结果尚未确认，将查询原操作。请勿重新创建。");Render();}
        }
        private IEnumerator ResolveOperation(bool automatic=false)
        {
            if(pending==null||busy||recoveryBlocked||authExpired||!foreground)yield break;
            busy=true;Render();OperationStatus status=null;
            yield return Request("/character/operation-status",JsonUtility.ToJson(new StatusRequest{server_id=serverId,operation=pending.kind,mutation_id=pending.id}),(code,body)=>{try{if(body!=null)status=JsonUtility.FromJson<OperationStatus>(body);}catch{status=null;}});
            busy=false;recoveryRetry.QueryFinished(Time.realtimeSinceStartup);
            if(status!=null&&status.server_id==serverId&&status.operation==pending.kind&&status.mutation_id==pending.id){
                if(status.kind=="committed"&&ApplyResult(status.result))yield break;
                if(status.kind=="not_received"){
                    if(automatic&&recoveryRetry.Expired(Time.realtimeSinceStartup)){Message("超过30秒仍未确认，请点击查询原操作。");Render();yield break;}
                    busy=true;yield return FetchContext();busy=false;
                    if(context!=null&&context.recovery_version==1){yield return SubmitOperation();yield break;}
                }
            }
            Message(authExpired?"登录失效，请重新登录后恢复原操作。":"原操作结果待确认，请恢复连接后继续查询。");Render();
        }
        private void Update()
        {
            if(pending==null||recoveryBlocked)return;
            if(recoveryRetry.Expired(Time.realtimeSinceStartup)&&!waitShown){waitShown=true;Message("超过30秒仍未确认，日志已保留，请点击查询原操作。");Render();}
            if(recoveryRetry.ShouldQuery(Time.realtimeSinceStartup,busy,foreground,authExpired))StartCoroutine(ResolveOperation(true));
        }
        public void RefreshAfterEntry(){selected=null;message="";StartCoroutine(LoadContext());}
        public bool Handle(string id)
        {
            if(!isActiveAndEnabled||!foreground||busy||string.IsNullOrEmpty(id))return true;
            if(informationOpen){if(id=="SystemBack")CloseInformation();return true;}
            if(!leaveConfirm&&(id=="Settings"||id=="Notice"||id=="Help")){OpenInformation(id);return true;}
            if(leaveConfirm){if(id=="leave_confirm_left")ServerSelectPage.Open(GetComponent<BootPage>(),token);if(id=="leave_confirm_right"){leaveConfirm=false;foreach(var key in new[]{"ModalScrim","ModalPanel","ModalTitle","ModalBody1","leave_confirm_left","leave_confirm_right"})Show(key,false);Render();}return true;}
            if(id=="BackToServers"){SaveDraft();if(pending!=null||selected==null&&input&&!string.IsNullOrEmpty(input.text)){leaveConfirm=true;if(input){input.DeactivateInputField();input.interactable=false;}foreach(var key in new[]{"ModalScrim","ModalPanel","ModalTitle","ModalBody1","leave_confirm_left","leave_confirm_right"})Show(key,true);SetColor("ModalTitle",new Color(.07f,.23f,.39f));SetColor("ModalBody1",new Color(.07f,.23f,.39f));Text("ModalTitle","返回选服？");Text("ModalBody1",pending!=null?"操作结果仍待确认，返回后将保留日志。":"草稿会保留在当前应用，返回此服可继续编辑。");}else ServerSelectPage.Open(GetComponent<BootPage>(),token);return true;}
            if(id=="FinishInput"){if(input&&string.IsNullOrEmpty(Input.compositionString))input.DeactivateInputField();return true;}
            if(id=="PortraitRetry"||id=="PrimaryAction"&&!portraitReady&&selected==null&&pending==null&&context!=null){RefreshPortrait();if(!portraitReady)Message("当前立绘不可用，请检查资源后重试。");Render();return true;}
            if(id=="PrimaryAction"&&pending!=null){StartCoroutine(ResolveOperation());return true;}
            if(pending!=null||recoveryBlocked||authExpired)return true;
            if((id=="Appearance_female"||id=="Appearance_male"||id=="RandomName")&&(context==null||context.recovery_version!=1||!context.can_create||selected!=null))return true;
            if(id=="Appearance_female"){appearance="appearance_female_01";SaveDraft();Render();return true;}if(id=="Appearance_male"){appearance="appearance_male_01";SaveDraft();Render();return true;}
            if(id=="RandomName"&&input){if(Time.unscaledTime-lastRandom<.3f)return true;lastRandom=Time.unscaledTime;var names=new[]{"星禾","晴川","行舟","追光者","向阳","逐风"};candidate=(candidate+1)%names.Length;input.text=names[candidate];return true;}
            if(id=="PrimaryAction"){if(context==null)StartCoroutine(LoadContext());else if(selected==null)StartCoroutine(CreateRole());else StartCoroutine(EnterRole());return true;}return true;
        }
        private void SuspendRequests(){announcements?.Close();if(informationOpen){informationOpen=false;information.Close();}generation++;if(active!=null){active.Abort();active=null;}StopAllCoroutines();busy=false;}
        private void OnApplicationPause(bool paused){foreground=!paused;if(paused){SaveDraft();SuspendRequests();}else if(prepared)StartCoroutine(LoadContext());}
        private void OnDisable(){SaveDraft();SuspendRequests();}
        private void OnDestroy(){foreach(var s in sprites.Values)if(s)Destroy(s);}
    }
}
