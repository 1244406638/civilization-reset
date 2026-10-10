using System;
using System.IO;
using CivilizationReset;
using UnityEngine;
using UnityEngine.UI;

public static class MatchRenderChecks
{
    private static void Require(bool ok,string message){if(!ok)throw new Exception(message);}
    public static void Run(){JoinJournal();Journal();Transport();Render(1);Render(.65f);Debug.Log("UI07 view checks PASS (transport actions and 11 cases x 2 sizes)");}
    private static void JoinJournal(){
        string folder=Path.Combine(Application.temporaryCachePath,"join-journal-"+Guid.NewGuid().ToString("N"));
        try{
            var journal=new MatchJoinJournal(folder,"api|role");MatchJoinJournal.Record first,restored;
            Require(journal.Begin(out first),"join intent saved before send");
            Require(new MatchJoinJournal(folder,"api|role").Begin(out restored)&&first.payload.operation_id==restored.payload.operation_id&&first.payload.source_navigation_id==restored.payload.source_navigation_id,"reload keeps operation and navigation");
            Require(new MatchJoinJournal(folder,"other|role").Read(out restored)&&restored==null,"join scope isolation");
            string file=Directory.GetFiles(folder,"*.json")[0];string text=File.ReadAllText(file);
            File.WriteAllText(file,text.Replace("local-bundled-v1","tampered"));Require(!journal.Read(out restored)&&!journal.Begin(out restored),"immutable join payload corruption blocked");
            File.WriteAllText(file,text.Replace("api|role","other|role"));Require(!journal.Read(out restored),"join wrong scope blocked");
            Require(journal.Clear()&&journal.Read(out restored)&&restored==null,"join terminal clears record");
            File.WriteAllText(Path.Combine(folder,"blocked"),"file");Require(!new MatchJoinJournal(Path.Combine(folder,"blocked"),"scope").Begin(out restored),"join disk failure blocks send");
            Debug.Log("UI07 join journal PASS: IDs preserved, scope/hash validation, storage failure");
        }finally{if(Directory.Exists(folder))Directory.Delete(folder,true);}
    }
    private static void Journal(){
        string folder=Path.Combine(Application.temporaryCachePath,"match-journal-"+Guid.NewGuid().ToString("N"));
        try{
            var journal=new MatchCancelJournal(folder,"api|server|role-a");string ticket;
            Require(journal.Read(out ticket)&&ticket==null,"no pending cancellation");
            Require(journal.Save("ticket-a"),"durable cancel write");
            Require(new MatchCancelJournal(folder,"api|server|role-a").Read(out ticket)&&ticket=="ticket-a","new journal instance recovers original ticket");
            Require(!journal.Save("ticket-b"),"pending ticket cannot be replaced");
            Require(journal.Save("ticket-a"),"same intent write is idempotent");
            Require(new MatchCancelJournal(folder,"api|server|role-b").Read(out ticket)&&ticket==null,"role isolated");
            Require(new MatchCancelJournal(folder,"other-api|server|role-a").Read(out ticket)&&ticket==null,"origin isolated");
            Require(!journal.Save("../ticket"),"path injection rejected");
            string file=Directory.GetFiles(folder,"*.json")[0];var original=File.ReadAllText(file);
            File.WriteAllText(file,original.Replace("role-a","role-z"));Require(!journal.Read(out ticket),"wrong scope rejected");
            File.WriteAllText(file,"{broken");Require(!journal.Read(out ticket)&&!journal.Save("ticket-a"),"corrupt record blocks overwrite");
            File.WriteAllText(file,original.Replace("\"version\":1","\"version\":9"));Require(!journal.Read(out ticket),"future version rejected");
            File.WriteAllText(file,original.Replace("\"version\":1,",""));Require(!journal.Read(out ticket),"missing version rejected");
            Require(journal.Clear()&&journal.Read(out ticket)&&ticket==null,"confirmed cleanup");
            File.WriteAllText(Path.Combine(folder,"blocked"),"file");Require(!new MatchCancelJournal(Path.Combine(folder,"blocked"),"scope").Save("ticket-a"),"storage failure rejects cancellation");
            Debug.Log("UI07 cancel journal PASS: durable reload, scope, immutable ticket, invalid records, storage failure");
        }finally{if(Directory.Exists(folder))Directory.Delete(folder,true);}
    }
    private static void Transport(){
        var parent=new GameObject("Runtime adapter QA",typeof(RectTransform));int cancels=0,retries=0,returns=0;
        var view=new MatchView(parent.transform,"","",action=>{if(action=="CancelConfirmed")cancels++;if(action=="RetryRequested")retries++;if(action=="LobbyRequested")returns++;});
        view.SetTransport("等待","人数未知","cancel");Require(view.Current==null&&view.CanCancel,"waiting requires no fictional seat count");
        view.Handle("CancelRequested");view.Handle("CancelConfirmed");view.Handle("CancelConfirmed");Require(cancels==1&&!view.CanCancel,"runtime cancel intent deduplicated");
        view.SetTransport("结果未知","查询原票据","retry");view.Handle("CancelRequested");Require(retries==1&&cancels==1,"unknown result action dispatches retry, not new cancellation");
        view.SetTransport("匹配结束","已确认","return");view.Handle("CancelRequested");Require(returns==1,"confirmed terminal returns");
        view.SetTransport("等待","","cancel");view.Handle("CancelRequested");view.Apply(Seats(1,1,49,"allocated",false));Require(!view.CanCancel&&!view.HasModal,"allocation closes cancellation even with stale transport action");
        view.Dispose();UnityEngine.Object.DestroyImmediate(parent);
    }
    private static MatchSeats Seats(long revision,int humans,int bots,string phase="queued",bool cancel=true,string ticket="fixture")=>new MatchSeats(ticket,"candidate",revision,phase,50,humans,bots,cancel);
    private static void Render(float scale)
    {
        string folder=Path.GetFullPath("../ui07-states");Directory.CreateDirectory(folder);
        var cameraObject=new GameObject("Camera",typeof(Camera));var camera=cameraObject.GetComponent<Camera>();camera.orthographic=true;camera.orthographicSize=540*scale;
        var rt=new RenderTexture(Mathf.RoundToInt(1920*scale),Mathf.RoundToInt(1080*scale),24);camera.targetTexture=rt;
        for(int i=0;i<11;i++){
            var canvasObject=new GameObject("Canvas",typeof(RectTransform),typeof(Canvas));var canvas=canvasObject.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;canvas.scaleFactor=scale;
            var content=new GameObject("Reference",typeof(RectTransform)).GetComponent<RectTransform>();content.SetParent(canvas.transform,false);content.anchorMin=content.anchorMax=content.pivot=new Vector2(0,1);content.sizeDelta=new Vector2(1920,1080);
            int intents=0;var view=new MatchView(content,"测试角色",i==2?"appearance_male_01":"appearance_female_01",evt=>intents++);
            Require(!view.CanCancel,"Unknown ticket allowed cancellation");
            if(i>=1 && i<=6){
                Require(!view.Apply(Seats(0,0,0)),"Zero humans accepted");Require(!view.Apply(Seats(0,51,0)),"Capacity overflow accepted");Require(!view.Apply(Seats(0,1,int.MaxValue)),"Bot overflow accepted");
                Require(!view.Apply(Seats(-1,7,0)),"Negative revision accepted");Require(!view.Apply(Seats(1,7,0,"allocated",false)),"Unfilled allocation accepted");
                Require(!view.Apply(Seats(1,9,41,"allocated",true)),"Cancellable allocation accepted");
                Require(view.Apply(Seats(1,7,0)),"Valid seats rejected");Require(!view.Apply(Seats(1,8,0)),"Duplicate revision accepted");Require(!view.Apply(Seats(0,8,0)),"Old revision accepted");Require(!view.Apply(Seats(2,8,0,ticket:"other")),"Other ticket accepted");
                Require(view.Apply(Seats(2,6,0)),"Decreased population rejected");Require(!view.ShowRejected("late rejection"),"Owned ticket lost to rejection");
            }
            if(i==3)Require(view.Apply(Seats(3,9,11,"filling")),"Filling rejected");
            if(i==4){view.Handle("CancelRequested");Require(view.HasModal,"Cancel modal missing");view.Apply(Seats(3,9,41,"allocated",false));Require(!view.HasModal&&!view.CanCancel,"Lock failed to invalidate cancel");view.Handle("CancelConfirmed");Require(intents==0,"Locked cancellation dispatched");Require(!view.Apply(Seats(4,9,0)),"Allocation regressed");}
            if(i==5){view.Handle("HelpRequested");view.Apply(Seats(3,5,0));Require(view.HasModal&&view.Current.Humans==5,"Help froze updates");}
            if(i==6){view.Handle("CancelRequested");view.Handle("CancelConfirmed");view.Handle("CancelConfirmed");Require(intents==1&&!view.CanCancel,"Cancel intent duplicated");}
            if(i==7){view.ShowRejected("匹配服务尚未开放，请返回大厅。");Require(!view.Apply(Seats(1,7,0)),"Rejected view accepted ticket");view.Handle("LobbyRequested");Require(intents==1,"Rejected return missing");}
            if(i==8){view.Apply(Seats(1,7,0,cancel:false));view.Handle("CancelRequested");Require(!view.HasModal&&!view.CanCancel,"Service cancellation permission ignored");view.Apply(Seats(2,7,0));view.Handle("CancelRequested");Require(view.HasModal,"Cancel confirmation missing");view.Handle("HelpRequested");Require(view.HasModal,"Modal leaked input");}
            if(i>=9){view.Apply(Seats(1,2,48,"allocated",false));view.SetStage(i==9?"loading":"syncing");}
            var root=content.Find("Match view");
            foreach(var text in root.GetComponentsInChildren<Text>(true))Require(!text.text.Contains("晴川")&&!text.text.Contains("第32件")&&!text.text.Contains("00:12")&&!text.text.Contains("5 秒")&&!text.text.Contains("18 / 50")&&!text.text.Contains("72%"),"Art sample leaked: "+text.name);
            foreach(var image in root.GetComponentsInChildren<Image>(true))if(image.name.StartsWith("Seat")||image.name=="HeroPortrait")Require(!image.raycastTarget,"Decoration blocks input");
            if(view.HasModal)Require(root.Find("ModalScrim").GetComponent<Image>().raycastTarget,"Modal does not block input");
            if(i==4)Require(!root.Find("Back touch").GetComponent<Button>().interactable&&!root.Find("MainAction touch").GetComponent<Button>().interactable,"Locked buttons remain active");
            if(i==0)Require(root.Find("PopulationValue").GetComponent<Text>().text=="— / 50","Unknown population changed");
            if(i>=9){Require(root.Find("LoadFill").GetComponent<RectTransform>().sizeDelta.x==(i==9?0:root.Find("LoadTrack").GetComponent<RectTransform>().sizeDelta.x-24),"load fill must represent real readiness");}
            Canvas.ForceUpdateCanvases();camera.Render();var previous=RenderTexture.active;RenderTexture.active=rt;var png=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);png.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);png.Apply();File.WriteAllBytes(Path.Combine(folder,i+"-"+rt.width+".png"),png.EncodeToPNG());RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(png);
            view.Dispose();view.Dispose();UnityEngine.Object.DestroyImmediate(canvasObject);
        }
        camera.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(cameraObject);
    }
}
