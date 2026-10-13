using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace CivilizationReset
{
    // FD07 progress transport. Existing six-step gameplay does not report completion here.
    public static class TutorialProgressClient
    {
        public const string Version="fd07-v1";
        [Serializable] public sealed class Progress {public string player_id,tutorial_version,stage_id,status,updated_at;public int revision;public Config training_config;}
        [Serializable] public sealed class Config {public string rules_version;public string[] stage_ids;public int motion_version,move_speed,identity_warning_seconds,stone_seconds,survival_seconds;}
        public static bool ValidConfig(Config c)=>c!=null&&c.rules_version==Version&&c.motion_version==2&&c.move_speed==260&&c.identity_warning_seconds==15&&c.stone_seconds==2&&c.survival_seconds==60&&c.stage_ids!=null&&c.stage_ids.Length==3&&c.stage_ids[0]=="G01"&&c.stage_ids[1]=="G02"&&c.stage_ids[2]=="G03";
        [Serializable] private sealed class Envelope {public Progress data;public string code;}
        [Serializable] private sealed class VersionRequest {public string tutorial_version=Version;}
        [Serializable] private sealed class ProgressRequest {public string tutorial_version=Version,stage_id,status="completed";public int expected_revision;}
        public sealed class Result {public Progress Progress;public string Error;public bool Success=>Progress!=null;}
        public static bool Valid(Progress value,string player)
        {
            if(value==null||!ValidConfig(value.training_config)||string.IsNullOrEmpty(player)||value.player_id!=player||value.tutorial_version!=Version||value.revision<0)return false;
            if(value.stage_id!="G01"&&value.stage_id!="G02"&&value.stage_id!="G03")return false;
            if(value.status=="not_started")return value.stage_id=="G01"&&value.revision==0&&string.IsNullOrEmpty(value.updated_at);
            return value.revision>0&&!string.IsNullOrEmpty(value.updated_at)&&(value.status=="in_progress"||value.status=="skipped"||value.status=="completed"&&value.stage_id=="G03");
        }
        public static IEnumerator Read(string token,string player,Action<Result> done)=>Send(token,player,"/v1/tutorial",null,done);
        public static IEnumerator Start(string token,string player,Action<Result> done)=>Send(token,player,"/v1/tutorial/start",JsonUtility.ToJson(new VersionRequest()),done);
        public static IEnumerator Skip(string token,string player,Action<Result> done)=>Send(token,player,"/v1/tutorial/skip",JsonUtility.ToJson(new VersionRequest()),done);
        public static IEnumerator Complete(string token,Progress current,Action<Result> done)
        {
            if(current==null||!Valid(current,current.player_id)||current.status!="in_progress"){done(new Result{Error="INVALID_PROGRESS"});yield break;}
            yield return Send(token,current.player_id,"/v1/tutorial/progress",JsonUtility.ToJson(new ProgressRequest{stage_id=current.stage_id,expected_revision=current.revision}),done);
        }
        private static IEnumerator Send(string token,string player,string path,string body,Action<Result> done)
        {
            string url;if(string.IsNullOrEmpty(player)||!ServiceEndpoint.TryUrl(path,out url)){done(new Result{Error="INVALID_SCOPE"});yield break;}
            using(var request=new UnityWebRequest(url,body==null?"GET":"POST")){
                request.downloadHandler=new DownloadHandlerBuffer();request.timeout=8;request.redirectLimit=0;
                if(body!=null){request.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));request.SetRequestHeader("Content-Type","application/json");}
                yield return DevelopmentSession.Ready(token);DevelopmentSession.Authorize(request,token);
                yield return DesktopTransport.Send(request);DevelopmentSession.Observe(request,token);
                Envelope reply=null;try{reply=JsonUtility.FromJson<Envelope>(request.downloadHandler.text);}catch{}
                if(request.responseCode==200&&reply!=null&&Valid(reply.data,player))done(new Result{Progress=reply.data});
                else done(new Result{Error=reply!=null&&!string.IsNullOrEmpty(reply.code)?reply.code:"TUTORIAL_STATE_UNAVAILABLE"});
            }
        }
    }
}
