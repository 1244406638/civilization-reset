using System;
using System.Collections.Generic;

namespace CivilizationReset
{
    [Serializable] public sealed class LobbyRanking
    {
        [Serializable] public sealed class Row {public string role_id,name;public long rank,score;public bool Valid(){return !string.IsNullOrEmpty(role_id)&&role_id.Length<=64&&!string.IsNullOrEmpty(name)&&name.Length<=64&&rank>0&&rank<=9007199254740991L&&score>=0&&score<=9007199254740991L;}}
        public string rank_board_id,season_id,scope,as_of;
        public long revision;public Row[] rows;public Row self;
        public bool Valid(string roleId)
        {
            if(self!=null&&self.rank==0&&string.IsNullOrEmpty(self.role_id)&&self.score==0&&string.IsNullOrEmpty(self.name))self=null;
            if(string.IsNullOrEmpty(rank_board_id)||string.IsNullOrEmpty(season_id)||string.IsNullOrEmpty(as_of)||scope!="global"||revision<0||revision>9007199254740991L||rows==null||rows.Length>3)return false;
            var ids=new HashSet<string>();long previous=0;
            foreach(var row in rows){if(row==null||!row.Valid()||row.rank<previous||!ids.Add(row.role_id))return false;previous=row.rank;
                if(row.role_id==roleId&&(self==null||self.rank!=row.rank||self.score!=row.score||self.name!=row.name))return false;
            }
            return self==null||self.Valid()&&self.role_id==roleId&&rows.Length>0;
        }
    }
    public sealed class LobbyRankingStore
    {
        public LobbyRanking Current {get;private set;}
        public bool Apply(LobbyRanking value,string roleId)
        {
            if(value==null||!value.Valid(roleId))return false;
            if(Current!=null&&value.rank_board_id==Current.rank_board_id&&value.season_id==Current.season_id&&value.revision<Current.revision)return false;
            if(Current!=null&&value.rank_board_id==Current.rank_board_id&&value.season_id==Current.season_id&&value.revision==Current.revision)return true;
            Current=value;return true;
        }
    }
}
