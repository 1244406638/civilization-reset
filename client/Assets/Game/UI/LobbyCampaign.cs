using System;
using System.Collections.Generic;

namespace CivilizationReset
{
    [Serializable] public sealed class LobbyCampaign
    {
        [Serializable] public sealed class Stage { public string zone_id,title,state,category; }
        public string campaign_id,scope,next_zone_id,next_zone_name,as_of,release_state;
        public long revision,current,target,published_revision;
        public Stage[] stages;
        public bool Valid()
        {
            if(string.IsNullOrEmpty(campaign_id)||scope!="global"||string.IsNullOrEmpty(next_zone_name)||string.IsNullOrEmpty(as_of)||revision<0||current<0||target<=0||revision>9007199254740991L||current>9007199254740991L||target>9007199254740991L)return false;
            if(!StateValid(release_state)||(release_state=="preparing"||release_state=="published")&&current<target||release_state=="published"&&(published_revision<=0||published_revision>9007199254740991L))return false;
            if(stages==null||stages.Length<1||stages.Length>4)return false;
            var ids=new HashSet<string>();foreach(var stage in stages)if(stage==null||string.IsNullOrEmpty(stage.zone_id)||!ids.Add(stage.zone_id)||string.IsNullOrEmpty(stage.title)||!StateValid(stage.state)||(stage.category!="fiction"&&stage.category!="myth"&&stage.category!="history"))return false;
            return true;
        }
        public string NoticeKey(string roleScope)
        {
            if(!Valid()||release_state!="published"||string.IsNullOrEmpty(next_zone_id)||string.IsNullOrEmpty(roleScope))return null;
            bool published=false;foreach(var stage in stages)if(stage.zone_id==next_zone_id&&stage.state=="published")published=true;
            if(!published)return null;
            string value=roleScope+"\n"+campaign_id+"\n"+next_zone_id+"\n"+published_revision;
            using(var hash=System.Security.Cryptography.SHA256.Create())return "UI06.release."+BitConverter.ToString(hash.ComputeHash(System.Text.Encoding.UTF8.GetBytes(value))).Replace("-","");
        }
        private static bool StateValid(string state){return state=="locked"||state=="collecting"||state=="preparing"||state=="published";}
        public static string StateName(string state){return state=="published"?"已开放":state=="preparing"?"筹备中":state=="collecting"?"积累中":"未解锁";}
    }
    public sealed class LobbyCampaignStore
    {
        public LobbyCampaign Current {get;private set;}
        public bool Apply(LobbyCampaign next){if(next==null||!next.Valid()||Current!=null&&Current.campaign_id==next.campaign_id&&next.revision<=Current.revision)return false;Current=next;return true;}
    }
}
