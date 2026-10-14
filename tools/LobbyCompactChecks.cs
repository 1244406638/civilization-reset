using System;
using System.IO;
using CivilizationReset;
using UnityEngine;
using UnityEngine.UI;

public static class LobbyCompactChecks
{
    private static void Require(bool value,string message){if(!value)throw new Exception(message);}
    public static void Run(){
        // Edit-mode rendering uses bundled resources and an explicit test runtime.
        var runtime=new GameObject("Bundled content QA").AddComponent<CivilizationReset.Content.ContentRuntime>();
        var instance=typeof(CivilizationReset.Content.ContentRuntime).GetField("instance",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
        instance.SetValue(null,runtime);
        try{Render(640,360,0);Render(844,390,40);Debug.Log("UI06 compact checks PASS: 41 cases x 2 sizes; touch/text, offline, modal actions, desktop restore");}finally{instance.SetValue(null,null);UnityEngine.Object.DestroyImmediate(runtime.gameObject);}}
    private static void Render(int width,int height,int inset)
    {
        string folder=Path.GetFullPath("../ui06-compact");Directory.CreateDirectory(folder);
        var cameraObject=new GameObject("Camera",typeof(Camera));var camera=cameraObject.GetComponent<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.015f,.065f,.13f,1);camera.orthographic=true;camera.orthographicSize=height/2f;var rt=new RenderTexture(width,height,24);camera.targetTexture=rt;
        float scale=Mathf.Min((width-inset*2)/1920f,height/1080f);
        for(int i=0;i<41;i++){
            var root=new GameObject("Canvas",typeof(RectTransform),typeof(Canvas));var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;
            var content=new GameObject("Reference",typeof(RectTransform)).GetComponent<RectTransform>();content.SetParent(root.transform,false);content.anchorMin=content.anchorMax=content.pivot=new Vector2(0,1);content.sizeDelta=new Vector2(1920,1080);content.localScale=Vector3.one*scale;content.anchoredPosition=new Vector2((width-1920*scale)/2,-(height-1080*scale)/2);
            string dispatched=null;var view=new LobbyView(content,Resources.Load<Font>("GameUI/PrototypeChinese"),evt=>dispatched=evt);view.Render("测试角色",1,"本地联调服","appearance_female_01","skipped",false);
            var balance=new LobbyView.DevelopmentSummary{available=true,scope="development",balance="123",codex_ids=new string[0],results=new LobbyView.DevelopmentResult[0]};
            view.SetDevelopment(balance);view.ApplyCompact(scale);
            Require(content.Find("Compact lobby/Server").GetComponent<Text>().text.Contains("测试币 123"),"Settled balance missing from compact header");
            view.SetDevelopment(null);view.ApplyCompact(scale);
            Require(content.Find("Compact lobby/Server").GetComponent<Text>().text.Contains("测试币 —"),"Unknown wallet displayed as balance");
            view.ApplyCompact(1);
            view.ApplyCompact(1280f/1920f);
            Require(content.Find("Compact lobby")==null,"1280x720 must retain the reference artwork layout");
            view.SetProfileIdentity("player-qa-owned");
            if(i==1)view.SetConnection(false,"12:00",false);
            if(i==2)view.Handle("HelpRequested");
            if(i==3)view.Handle("GrowthRequested");
            if(i==4)view.Handle("RoleSwitchRequested");
            if(i==5)view.Handle("MatchPrepareRequested");
            if(i==6){view.SetConnection(false,"12:00",false);view.Handle("HelpRequested");}
            if(i==7)view.Handle("SettingsRequested");
            if(i==8){view.SetConnection(false,"12:00",false);view.Handle("SettingsRequested");}
            if(i>=9&&i<13){
                var data=new LobbyView.DevelopmentSummary{available=true,scope="development",balance="9",codex_ids=new[]{"C001"},results=new[]{new LobbyView.DevelopmentResult{match_id="qa",state="committed",outcome="victory",score=60,collection_coin_delta="9"},new LobbyView.DevelopmentResult{match_id="pending",state="pending",outcome="eliminated",score=0,collection_coin_delta="0"}}};
                Require(data.Valid(),"Valid ledger rejected");data.scope="formal";Require(data.Valid(),"Formal ledger rejected");data.scope="invalid";Require(!data.Valid(),"Unknown ledger scope accepted");data.scope="development";
                view.SetDevelopment(data);view.Handle(i==9?"RoleSwitchRequested":i==12?"CodexRequested":"DevelopmentResultsRequested");
                if(i==11)content.Find("Lobby modal/ModalPrimary touch").GetComponent<Button>().onClick.Invoke();
            }
            if(i>=13&&i<18){
                int kind=i-13;
                var n=new LobbyView.Notification{notification_id="11111111-1111-4111-8111-111111111111",match_id="11111111-1111-4111-8111-111111111111",type="development.result_committed",collection_coin_delta="9",score=60,read=kind==1||kind==4};
                var data=new LobbyView.Notifications{available=true,scope="development",items=kind==2?new LobbyView.Notification[0]:new[]{n},unread_count=n.read||kind==2?0:1,next_cursor=kind==4?"1":null};
                if(!data.Valid())throw new Exception("Valid notification rejected");
                view.SetNotifications(data);view.Handle("NotificationsRequested");
                if(kind==0){content.Find("Lobby modal/ModalPrimary touch").GetComponent<Button>().onClick.Invoke();if(dispatched!="NotificationRead:"+n.notification_id||n.read)throw new Exception("Notification read bypassed server");}
                if(kind==3)view.NotificationRequest(false,"通知读取失败，请重试。");
            }
            if(i>=18&&i<24){
                int kind=i-18;
                var a=new LobbyView.Announcement{announcement_id="qa",title="公告展示测试：维护信息与版本说明",body="第一段测试正文，只用于排版验收。\n第二段支持换行，并将长文本分成多页供阅读。\n<script>仅按文字显示</script>\n这是下一页，不应在上一页被截断。",version=1,read=kind==2};
                view.SetAnnouncements(new LobbyView.Announcements{configured=true,items=kind==3?new LobbyView.Announcement[0]:new[]{a},unread_count=a.read||kind==3?0:1});
                if(kind==0)view.Handle("NoticeRequested");else view.Handle("AnnouncementsRequested");
                if(kind==4)view.AnnouncementRequest(false,"公告读取失败，请重试。");
                if(kind==5){content.Find("Lobby modal/ModalPrimary touch").GetComponent<Button>().onClick.Invoke();if(a.read)throw new Exception("Announcement read without server");}
            }
            if(i>=24&&i<28){
                int kind=i-24;var map=new LobbyView.DevelopmentMap{scope="development",map_id="M001",map_version="fd10-development-2",width=72000,height=54000,columns=4,rows=3,room_count=12,link_count=17,room_preview_available=kind==0};
                if(!map.Compatible())throw new Exception("Generated map rejected");if(kind==2){map.map_version="different";if(map.Compatible())throw new Exception("Mismatched map accepted");}
                view.SetMap(kind==3?null:map);view.Handle("MapInfoRequested");
                if(kind==3){content.Find("Lobby modal/ModalPrimary touch").GetComponent<Button>().onClick.Invoke();if(dispatched!="LobbyRetryRequested")throw new Exception("Map refresh missing");view.Handle("MapInfoRequested");}
            }
            if(i>=28&&i<33){
                int kind=i-28;var a=new LobbyView.OwnedAppearance{scope="development",role_id="qa-role",player_id="qa-player",base_avatar_id="appearance_female_01",revision=1,slots=new LobbyView.AppearanceSlots{outfit="local-initial"},entitlements=new[]{"local-initial"}};
                if(!a.Valid())throw new Exception("Owned appearance rejected");a.slots.head="unowned";if(a.Valid())throw new Exception("Unowned head accepted");a.slots.head=null;
                view.SetAppearance(kind==2?null:a);view.Handle(kind==1?"InventoryRequested":"OutfitRequested");
                if(kind==0){content.Find("Lobby modal/ModalPrimary touch").GetComponent<Button>().onClick.Invoke();if(dispatched!="AppearanceSave")throw new Exception("Save route missing");}
                if(kind==3)view.AppearanceRequest(false,"保存结果未确认，请刷新资料核对。");
                if(kind==4)view.AppearanceRequest(false,null,"当前装扮已由服务器保存。");
            }
            if(i>=33&&i<37){
                int kind=i-33;var data=new LobbyView.CodexCatalog{scope="development",catalog_version="fd22-metadata-1",items=new[]{new LobbyView.CodexEntry{entry_id="C001",title="开天石影",category="MYTH",era_id="E000",unlocked=kind==0},new LobbyView.CodexEntry{entry_id="C006",title="青龙偃月刀意象",category="LITERATURE",era_id="E005"}}};
                if(!data.Valid())throw new Exception("Catalog rejected");data.items[0].story_available=true;if(!data.Valid())throw new Exception("Published story metadata rejected");data.items[0].story_available=false;
                view.SetCodex(kind==2?null:data);view.Handle("CodexRequested");
                if(kind==1){content.Find("Lobby modal/ModalPrimary touch").GetComponent<Button>().onClick.Invoke();if(!content.Find("Lobby modal/ModalBody2").GetComponent<Text>().text.Contains("文学"))throw new Exception("C006 cultural label missing");}
                if(kind==3)view.CodexRequest(false,"图鉴目录读取失败，请重试。");
            }
            if(i>=37){
                view.SetProfileIdentity("player-qa-owned");view.Handle("SettingsRequested");if(dispatched!="SettingsOpen")throw new Exception("Settings route missing");dispatched=null;view.Handle("AccountSettingsRequested");
                if(dispatched!=null)throw new Exception("Inspection dispatched logout");
                if(i>37)content.Find("Lobby modal/ModalPrimary touch").GetComponent<Button>().onClick.Invoke();
                if(i==37+1){content.Find("Lobby modal/ModalSecondary touch").GetComponent<Button>().onClick.Invoke();if(dispatched!=null||view.HasModal)throw new Exception("Cancel failed");view.Handle("AccountSettingsRequested");content.Find("Lobby modal/ModalPrimary touch").GetComponent<Button>().onClick.Invoke();}
                if(i==37+2){view.LogoutState(true);view.Handle("ModalClosed");if(!view.HasModal)throw new Exception("Busy logout closed");foreach(var b in content.Find("Lobby modal").GetComponentsInChildren<Button>())if(b.interactable)throw new Exception("Busy logout action enabled");}
                if(i==37+3){view.LogoutState(false,"退出失败，请重试。");content.Find("Lobby modal/ModalPrimary touch").GetComponent<Button>().onClick.Invoke();if(dispatched!="LogoutConfirmed")throw new Exception("Retry missing");}
            }
            view.ApplyCompact(scale);var compact=content.Find("Compact lobby");Require(compact!=null,"Compact view missing");
            Require(compact.Find("Role").GetComponent<Text>().text.Contains("测试角色"),"Compact inherited desktop nickname truncation");
            foreach(var button in compact.GetComponentsInChildren<Button>(false)){var rect=button.GetComponent<RectTransform>();Require(rect.rect.width>=44&&rect.rect.height>=44,"Small touch target "+button.name);var art=button.transform.Find("Artwork").GetComponent<Image>();Require(button.interactable?art.color==Color.white:art.color.r<.6f,"Disabled artwork stayed bright "+button.name);}
            foreach(var text in compact.GetComponentsInChildren<Text>(false))Require(text.fontSize>=16,"Unreadable compact text");
            Require(!content.Find("MatchStart touch").GetComponent<RectTransform>().localScale.Equals(Vector3.one),"Desktop controls not hidden");
            if(i==1){Require(!compact.Find("Match").GetComponent<Button>().interactable,"Offline match active");compact.Find("Reconnect").GetComponent<Button>().onClick.Invoke();Require(dispatched=="ReconnectRequested","Reconnect did not reach controller");}
            if(view.HasModal){Require(compact.Find("Compact modal scrim").GetComponent<Image>().raycastTarget,"Modal background unblocked");var scroll=compact.GetComponentInChildren<ScrollRect>();Require(scroll&&scroll.viewport.GetComponent<RectMask2D>(),"Modal body does not scroll/clip");}
            if(i==6){var buttons=compact.Find("Compact modal").GetComponentsInChildren<Button>();bool found=false;foreach(var button in buttons)if(button.GetComponentInChildren<Text>().text=="新手训练"){found=true;Require(!button.interactable,"Offline training active");}Require(found,"Training action missing");}
            if(i==7||i==8)Require(dispatched=="SettingsOpen"&&!view.HasModal,"Settings routes to standalone responsive panel");
            Canvas.ForceUpdateCanvases();camera.Render();var previous=RenderTexture.active;RenderTexture.active=rt;var png=new Texture2D(width,height,TextureFormat.RGB24,false);png.ReadPixels(new Rect(0,0,width,height),0,0);png.Apply();File.WriteAllBytes(Path.Combine(folder,i+"-"+width+".png"),png.EncodeToPNG());RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(png);
            if(i==5){var buttons=compact.Find("Compact modal").GetComponentsInChildren<Button>();foreach(var button in buttons)button.onClick.Invoke();Require(dispatched=="MatchCancelled"&&!view.HasModal,"Compact cancellation did not reach original controller");view.ApplyCompact(scale);}
            view.ApplyCompact(1);Require(content.Find("Compact lobby")==null&&content.Find("MatchStart touch").localScale==Vector3.one,"Desktop layout not restored");view.Dispose();UnityEngine.Object.DestroyImmediate(root);
        }
        camera.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(cameraObject);
    }
}

public static class PreviousStepsChecks
{
    public static void Run(){CharacterRecoveryChecks.Run();LobbyCompactChecks.Run();LobbyRenderChecks.Run();MatchRenderChecks.Run();}
}
