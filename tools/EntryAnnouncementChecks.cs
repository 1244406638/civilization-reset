using System;
using System.Reflection;
using CivilizationReset;
using UnityEngine;
public static class EntryAnnouncementChecks
{
    static readonly BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static void Set(object target,string key,object value)=>target.GetType().GetField(key,Flags).SetValue(target,value);
    static void Require(bool condition,string message){if(!condition)throw new Exception(message);}
    public static void Run()
    {
        var root=new GameObject("Announcement fixture",typeof(RectTransform),typeof(BootPage));
        var reader=new PolicyReader(root.transform,()=>{},()=>{});
        var controller=new EntryAnnouncements(root.GetComponent<BootPage>(),reader,()=>true,"返回选服");
        var data=new LobbyView.Announcements{configured=true,items=new[]{
            new LobbyView.Announcement{announcement_id="a",title="维护公告",body="<script>不能执行</script>\n"+new string('文',3000),version=1},
            new LobbyView.Announcement{announcement_id="b",title="版本公告",body="第二条正文",version=2,read=true}}};
        Set(controller,"page",data);typeof(EntryAnnouncements).GetProperty("IsOpen").GetSetMethod(true).Invoke(controller,new object[]{true});
        typeof(EntryAnnouncements).GetMethod("Show",Flags).Invoke(controller,null);
        Require(reader.Body.text==data.items[0].title+"\n\n"+data.items[0].body&&!reader.Body.supportRichText,"Announcement title/body was interpreted or truncated");
        Require(!data.items[0].read,"Viewing marked announcement read without server confirmation");
        Set(controller,"busy",true);controller.Action();Require((int)typeof(EntryAnnouncements).GetField("index",Flags).GetValue(controller)==0,"Repeated action bypassed request guard");
        Set(controller,"account",DevelopmentIdentity.AccountId);Set(controller,"busy",false);data.items[0].read=true;controller.Action();Require(reader.Body.text.EndsWith("第二条正文"),"Read announcement cannot advance");
        controller.Close();controller.Action();Require(!controller.IsOpen,"Closed reader reopened on stale action");
        Set(controller,"page",new LobbyView.Announcements{configured=true,items=new LobbyView.Announcement[0]});typeof(EntryAnnouncements).GetMethod("Show",Flags).Invoke(controller,null);Require(reader.Body.text=="暂无有效公告。","Empty response is misleading");
        UnityEngine.Object.DestroyImmediate(root);Debug.Log("ENTRY ANNOUNCEMENTS PASS: plain text, full body, explicit read, duplicate guard, advance, close, empty");
    }
}
