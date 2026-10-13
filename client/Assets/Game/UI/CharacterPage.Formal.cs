using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace CivilizationReset {
    public sealed partial class CharacterPage {
        private bool formal;
        private string formalWorld;
        [Serializable] private sealed class FormalData {public string world_id,kind;public Profile profile;public Role[] roles;public Role role;}
        [Serializable] private sealed class FormalReply {public FormalData data;public string code;}
        [Serializable] private sealed class FormalCreate {public string world_id,display_name,base_avatar_id;}

        private Context FormalContext(FormalData data){
            if(data==null||string.IsNullOrWhiteSpace(formalWorld)||data.world_id!=formalWorld||data.roles==null||data.roles.Length>1)return null;
            var result=new Context{world_id=formalWorld,profile=data.profile,roles=data.roles,profile_version=1,recovery_version=1,can_create=data.roles.Length==0};
            if(!ValidWorldProfile(result))return null;
            foreach(var role in data.roles){
                if(string.IsNullOrWhiteSpace(role.role_id)||string.IsNullOrWhiteSpace(role.player_id)||string.IsNullOrWhiteSpace(role.display_name)||(role.base_avatar_id!="appearance_female_01"&&role.base_avatar_id!="appearance_male_01"))return null;
                role.appearance_id=role.base_avatar_id;
            }
            return result;
        }
        private IEnumerator FormalRequest(string method,string path,string body,Action<long,FormalReply> done){
            string url;if(!ServiceEndpoint.TryUrl(path,out url)){done(0,null);yield break;}
            int epoch=generation;
            using(var request=new UnityWebRequest(url,method)){
                active=request;request.downloadHandler=new DownloadHandlerBuffer();request.timeout=8;request.redirectLimit=0;
                if(body!=null){request.uploadHandler=new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(body));request.SetRequestHeader("Content-Type","application/json");}
                yield return DevelopmentSession.Ready(token);
                if(epoch!=generation||!foreground||!isActiveAndEnabled)yield break;
                DevelopmentSession.Authorize(request,token);yield return DesktopTransport.Send(request);DevelopmentSession.Observe(request,token);
                if(active==request)active=null;if(epoch!=generation||!foreground||!isActiveAndEnabled)yield break;
                if(request.responseCode==401)authExpired=true;
                FormalReply reply=null;try{var text=request.downloadHandler.text;if(text!=null&&text.Length<=262144)reply=JsonUtility.FromJson<FormalReply>(text);}catch{}
                done(request.responseCode,reply);
            }
        }
        private static string FormalError(string code){
            switch(code){
                case "NAME_REJECTED":return "昵称未通过审核，请修改后重试。";
                case "NAME_REVIEW_UNAVAILABLE":return "昵称审核服务暂不可用，请稍后重试。";
                case "SERVER_UNAVAILABLE":return "服务器状态已变化，请返回选服刷新列表。";
                case "APPEARANCE_UNAVAILABLE":return "该基础外观不可用，请重新选择。";
                case "FORMAL_WORLD_UNAVAILABLE":return "正式世界尚未配置，请返回选服。";
                default:return "正式角色服务暂不可用，请重试；已有档案不会被替换。";
            }
        }
        private IEnumerator FetchFormalContext(){
            context=null;
            if(string.IsNullOrWhiteSpace(formalWorld)){Message("缺少已确认的世界信息，请返回选服。");yield break;}
            yield return FormalRequest("GET","/v1/profile/roles?world_id="+UnityWebRequest.EscapeURL(formalWorld),null,(status,reply)=>{
                if(status==200)context=FormalContext(reply?.data);
                if(context==null)Message(authExpired?"登录已失效，请重新登录。":FormalError(reply?.code));
                else {selected=context.roles.Length==1?context.roles[0]:null;Message(selected==null?"请选择外观并创建角色。":"已恢复当前世界角色。");}
            });
        }
        private IEnumerator CreateFormalRole(string name){
            busy=true;Message("正在创建角色…");Render();long status=0;FormalReply response=null;
            yield return FormalRequest("POST","/v1/profile/roles",JsonUtility.ToJson(new FormalCreate{world_id=formalWorld,display_name=name,base_avatar_id=appearance}),(code,reply)=>{status=code;response=reply;});
            // A timeout may follow a committed transaction. Read the unique world profile before allowing another create.
            if(!authExpired&&(status==200||status==0||status>=500)){
                yield return FetchFormalContext();
                if(context!=null&&selected!=null){CharacterRecovery.ClearDraft(account,serverId);Message("角色已确认，请进入游戏。");}
                else if(context!=null)Message(FormalError(response?.code));
            }else Message(authExpired?"登录已失效，请重新登录。":FormalError(response?.code));
            busy=false;Render();
        }
    }
}
