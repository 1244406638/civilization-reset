using System;
using System.Collections.Generic;

namespace CivilizationReset
{
    // Selection policy for the existing development /servers response, not production admission.
    public sealed class ServerListCatalog
    {
        public ServerSelectPage.Entry[] Entries {get;private set;}=new ServerSelectPage.Entry[0];
        public string Selected {get;private set;}
        public string Notice {get;private set;}="";
        private bool loaded;
        public static bool CanEnter(ServerSelectPage.Entry entry)=>entry!=null&&entry.compatible&&(entry.status=="normal"||entry.status=="busy"||entry.id=="local-1"&&entry.status=="api-only");
        public ServerSelectPage.Entry Current=>Array.Find(Entries,item=>item.id==Selected);
        public static string StatusLabel(string status)
        {switch(status){case "normal":return "正常";case "busy":return "繁忙";case "full":return "已满";case "coming_soon":return "即将开放";case "api-only":return "接口测试服";case "maintenance":return "维护中";case "not_open":return "尚未开服";case "queue":return "排队服务待接入";case "open":return "服务开放 · 准入未接入";default:return "暂不可用";}}
        public bool Apply(ServerSelectPage.Entry[] incoming)
        {
            if(incoming==null)return false;
            var ids=new HashSet<string>();var copy=new ServerSelectPage.Entry[incoming.Length];
            for(int i=0;i<incoming.Length;i++){
                var entry=incoming[i];if(entry==null||string.IsNullOrWhiteSpace(entry.id)||string.IsNullOrWhiteSpace(entry.name)||!ids.Add(entry.id))return false;
                copy[i]=new ServerSelectPage.Entry{id=entry.id,name=entry.name,status=entry.status,world_id=entry.world_id,recommended=entry.recommended,recent=entry.recent,compatible=entry.compatible,min_client_build=entry.min_client_build};
            }
            Entries=copy;Notice="";
            if(!loaded){Selected=Array.Find(Entries,e=>e.recent&&CanEnter(e))?.id??Array.Find(Entries,e=>e.recommended&&CanEnter(e))?.id??Array.Find(Entries,CanEnter)?.id;loaded=true;}
            else if(Selected!=null){
                if(Current==null){Selected=null;Notice="原服务器已不在列表，请重新选择。";}
                else if(!CanEnter(Current))Notice="所选服务器当前不能进入，请查看状态。";
            }
            return true;
        }
        public bool Select(string id)
        {
            var entry=Array.Find(Entries,item=>item.id==id);if(entry==null)return false;
            Selected=id;Notice=CanEnter(entry)?"":StatusLabel(entry.status)+"；开放时间请留意公告。";return true;
        }
        public void ChangeTab(string tab)
        {Notice="";var visible=Visible(tab);if(!Array.Exists(visible,e=>e.id==Selected))Selected=Array.Find(visible,CanEnter)?.id;}
        public ServerSelectPage.Entry[] Visible(string tab)=>Array.FindAll(Entries,e=>tab=="all"||tab=="recent"&&e.recent||tab=="recommended"&&e.recommended);
    }
}
