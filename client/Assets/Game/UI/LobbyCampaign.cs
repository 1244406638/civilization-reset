using System;
using System.Collections.Generic;

namespace CivilizationReset
{
    [Serializable] public sealed class LobbyCampaign
    {
        [Serializable] public sealed class Stage { public string zone_id,title,state,category,story_preview; public long threshold;public bool threshold_known;public string[] map_ids; }
        public string data_scope,campaign_id,scope,next_zone_id,next_zone_name,as_of,release_state;
        public string world_id,current_era_name,next_story_preview;public string[] opened_maps;public long recent_contribution;
        public long revision,current,target,published_revision;
        public Stage[] stages;public WorldProgress.Contribution[] recent_contributions;
        public bool Valid()
        {
            if(string.IsNullOrEmpty(campaign_id)||scope!="global"||string.IsNullOrEmpty(next_zone_name)||string.IsNullOrEmpty(as_of)||revision<0||current<0||(target<=0&&release_state!="configuration_required"&&release_state!="complete")||target<0||revision>9007199254740991L||current>9007199254740991L||target>9007199254740991L)return false;
            if(!StateValid(release_state)||(release_state=="preparing"||release_state=="published")&&current<target||release_state=="published"&&(published_revision<=0||published_revision>9007199254740991L))return false;
            if(stages==null||stages.Length<1||stages.Length>9)return false;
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
        private static bool StateValid(string state){return state=="configuration_required"||state=="complete"||state=="locked"||state=="collecting"||state=="preparing"||state=="published";}
        public static string StateName(string state){return state=="configuration_required"?"门槛待配置":state=="complete"?"全部已开放":state=="published"?"已开放":state=="preparing"?"筹备中":state=="collecting"?"积累中":"未解锁";}
    }
    [Serializable] public sealed class WorldProgressReply { public WorldProgress data; }
    [Serializable] public sealed class WorldProgress {
        [Serializable] public sealed class Era {public string era_id,title,state,story_preview;public long threshold;public bool released;public string[] map_ids;}
        [Serializable] public sealed class Contribution {public string match_id;public long points;}
        public string world_id,current_era_id,content_state,updated_at,next_story_preview;
        public long total_points,next_threshold,revision;public Era[] eras;public string[] opened_maps;public Contribution[] recent_contributions;
        public LobbyCampaign Campaign(string expectedWorld){
            if(world_id!=expectedWorld||string.IsNullOrEmpty(world_id)||eras==null||eras.Length!=9||opened_maps==null||recent_contributions==null||total_points<0||revision<0)return null;
            var stages=new LobbyCampaign.Stage[eras.Length];string current=null,next=null;long recent=0;
            for(int i=0;i<eras.Length;i++){
                var e=eras[i];if(e==null||e.era_id!="E"+i.ToString("000")||string.IsNullOrEmpty(e.title)||e.map_ids==null||e.threshold<0||e.threshold>9007199254740991L)return null;
                stages[i]=new LobbyCampaign.Stage{zone_id=e.era_id,title=e.title,state=e.state,category=i<2?"myth":"history",story_preview=e.story_preview,threshold=e.threshold,threshold_known=e.threshold>0||i==0,map_ids=e.map_ids};
                if(e.era_id==current_era_id&&e.state=="published")current=e.title;
                if(next==null&&e.state!="published")next=e.title;
            }
            if(current==null)return null;
            foreach(var c in recent_contributions){if(c==null||string.IsNullOrEmpty(c.match_id)||c.points<0||c.points>7)return null;recent+=c.points;}
            var value=new LobbyCampaign{campaign_id="world:"+world_id,scope="global",world_id=world_id,current_era_name=current,next_zone_name=next??"全部阶段已开放",as_of=updated_at,release_state=content_state,revision=revision,current=total_points,target=next_threshold,stages=stages,opened_maps=opened_maps,next_story_preview=next_story_preview,recent_contribution=recent,recent_contributions=recent_contributions};
            return value.Valid()?value:null;
        }
    }
    public sealed class LobbyCampaignStore
    {
        public LobbyCampaign Current {get;private set;}
        public bool Apply(LobbyCampaign next){if(next==null||!next.Valid()||Current!=null&&Current.campaign_id==next.campaign_id&&next.revision<=Current.revision)return false;Current=next;return true;}
    }
}
