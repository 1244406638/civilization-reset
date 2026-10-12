using System;
using System.IO;
using CivilizationReset;
using UnityEngine;
using UnityEngine.UI;
public static class LobbyRenderChecks
{
    public static void Run(){
        var parsed=JsonUtility.FromJson<LobbyView.OwnedAppearance>("{\"scope\":\"development\",\"role_id\":\"qa-role\",\"player_id\":\"qa-player\",\"base_avatar_id\":\"appearance_female_01\",\"revision\":1,\"slots\":{\"head\":null,\"outfit\":\"local-initial\",\"back\":null},\"entitlements\":[\"local-initial\"]}");
        if(!parsed.Valid())throw new Exception("Wire appearance null slots rejected");
        string endpoint;
        foreach(string query in new[]{"/v1/announcements?client_build=1","/v1/announcements?client_build=1&cursor=abc%3A20","/v1/notifications?cursor=21"})if(!ServiceEndpoint.TryCombine("https://api.example.com",query,out endpoint)||endpoint!="https://api.example.com"+query)throw new Exception("Valid pagination URL blocked");
        foreach(string query in new[]{"/v1/announcements?url=https://other.example.com","/v1/announcements?cursor=%","/v1/notifications?cursor=1&cursor=2","/a?token=x","/v1/notifications?cursor=1#x","//other.example.com"})if(ServiceEndpoint.TryCombine("https://api.example.com",query,out endpoint))throw new Exception("Invalid query accepted");
        Debug.Log("Announcement/notification URL query guards PASS");CheckMissingRankingView();CheckAdmissionCancel();CheckReconnect();RenderAtScale(1);RenderAtScale(.65f);}
    private static void CheckMissingRankingView()
    {
        var go=new GameObject("Missing view regression",typeof(RectTransform));
        var page=go.AddComponent<TutorialEntryPage>();
        var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
        typeof(TutorialEntryPage).GetField("connected",flags).SetValue(page,true);
        var request=(System.Collections.IEnumerator)typeof(TutorialEntryPage).GetMethod("FetchRanking",flags).Invoke(page,null);
        if(request.MoveNext())throw new Exception("Ranking request started without view");
        if((bool)typeof(TutorialEntryPage).GetField("rankingBusy",flags).GetValue(page))throw new Exception("Missing view left ranking busy");
        UnityEngine.Object.DestroyImmediate(go);
        Debug.Log("Missing ranking view regression PASS");
    }
    private static void CheckAdmissionCancel()
    {
        var go=new GameObject("Admission cancel regression",typeof(RectTransform));
        var page=go.AddComponent<TutorialEntryPage>();
        var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
        var type=typeof(TutorialEntryPage);
        type.GetField("requestGeneration",flags).SetValue(page,42);
        type.GetField("admissionBusy",flags).SetValue(page,true);
        var duplicate=(System.Collections.IEnumerator)type.GetMethod("CheckMatch",flags).Invoke(page,null);
        if(duplicate.MoveNext())throw new Exception("Duplicate admission started");
        type.GetMethod("CancelAdmission",flags).Invoke(page,null);
        if((bool)type.GetField("admissionBusy",flags).GetValue(page))throw new Exception("Admission remained busy");
        if((int)type.GetField("requestGeneration",flags).GetValue(page)!=42)throw new Exception("Cancel invalidated unrelated requests");
        if((int)type.GetField("admissionGeneration",flags).GetValue(page)!=1)throw new Exception("Cancel did not invalidate old admission");
        var missing=(System.Collections.IEnumerator)type.GetMethod("CheckMatch",flags).Invoke(page,null);
        if(missing.MoveNext())throw new Exception("Admission without snapshot started");
        UnityEngine.Object.DestroyImmediate(go);
        Debug.Log("Admission cancellation isolation and duplicate guard PASS");
    }
    private static void CheckReconnect(){var retry=new LobbyReconnect();retry.Failed(0);if(retry.Take(.9,true,false)||retry.Take(1,false,false)||retry.Take(1,true,true)||!retry.Take(1,true,false))throw new Exception("Reconnect first retry");retry.Failed(1);if(retry.Take(2.9,true,false)||!retry.Take(3,true,false))throw new Exception("Reconnect second retry");retry.Failed(3);if(retry.Take(6.9,true,false)||!retry.Take(7,true,false))throw new Exception("Reconnect third retry");retry.Failed(7);if(retry.Take(100,true,false))throw new Exception("Reconnect exceeded budget");retry.Reset();retry.Failed(100);if(!retry.Take(101,true,false))throw new Exception("Manual reconnect reset");}
    private static void RenderAtScale(float scale)
    {
        var folder=Path.GetFullPath("../ui06-states");Directory.CreateDirectory(folder);
        var camera=new GameObject("QA camera",typeof(Camera)).GetComponent<Camera>();camera.orthographic=true;camera.orthographicSize=540*scale;
        var rt=new RenderTexture(Mathf.RoundToInt(1920*scale),Mathf.RoundToInt(1080*scale),24);camera.targetTexture=rt;
        string[] cases={"female","male","help","growth","switch","match","inventory","loading","failed","campaign","admission_failed","offline","stale","preparing","published","rank_empty","rank_unlisted","rank_self","rank_failed","rank_season","ledger_profile","ledger_result","ledger_pending","ledger_codex","notice_unread","notice_read","notice_empty","notice_error","notice_older","message_menu","announcement_long","announcement_read","announcement_empty","announcement_error","announcement_page","map_ready","map_unavailable","map_version","map_missing","appearance_owned","inventory_owned","appearance_missing","appearance_failed","appearance_saved","codex_unlocked","codex_literature","codex_missing","codex_failed","account","logout_confirm","logout_busy","logout_failed"};
        for(int i=0;i<cases.Length;i++){
            var root=new GameObject("Canvas",typeof(RectTransform),typeof(Canvas));var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;canvas.scaleFactor=scale;
            var content=new GameObject("Content",typeof(RectTransform)).GetComponent<RectTransform>();content.SetParent(root.transform,false);content.anchorMin=content.anchorMax=content.pivot=new Vector2(0,1);content.sizeDelta=new Vector2(1920,1080);content.localScale=Vector3.one;
            string dispatched=null;var view=new LobbyView(content,Resources.Load<Font>("GameUI/PrototypeChinese"),evt=>dispatched=evt);
            view.Render("测试角色",1,"local-1",i==1?"appearance_male_01":"appearance_female_01","skipped",i==7||i==8);
            if(i==2)view.Handle("HelpRequested");if(i==3)view.Handle("GrowthRequested");if(i==4)view.Handle("RoleSwitchRequested");if(i==5)view.Handle("MatchPrepareRequested");if(i==6)view.Handle("InventoryRequested");if(i==8)view.Failed("连接失败，请重试。");
            if(i>=20&&i<24){
                view.SetDevelopment(new LobbyView.DevelopmentSummary{available=true,scope="development",balance="9",codex_ids=new[]{"C001"},results=new[]{new LobbyView.DevelopmentResult{match_id="qa",state="committed",outcome="victory",score=60,collection_coin_delta="9"},new LobbyView.DevelopmentResult{match_id="pending",state="pending",outcome="eliminated",score=0,collection_coin_delta="0"}}});
                view.Handle(i==20?"RoleSwitchRequested":i==23?"CodexRequested":"DevelopmentResultsRequested");
                if(i==22)content.Find("Lobby modal/ModalPrimary touch").GetComponent<Button>().onClick.Invoke();
            }
            if(i>=24&&i<29){
                int kind=i-24;
                var n=new LobbyView.Notification{notification_id="11111111-1111-4111-8111-111111111111",match_id="11111111-1111-4111-8111-111111111111",type="development.result_committed",collection_coin_delta="9",score=60,read=kind==1||kind==4};
                var data=new LobbyView.Notifications{available=true,scope="development",items=kind==2?new LobbyView.Notification[0]:new[]{n},unread_count=n.read||kind==2?0:1,next_cursor=kind==4?"1":null};
                if(!data.Valid())throw new Exception("Valid notification rejected");
                view.SetNotifications(data);view.Handle("NotificationsRequested");
                if(kind==0){content.Find("Lobby modal/ModalPrimary touch").GetComponent<Button>().onClick.Invoke();if(dispatched!="NotificationRead:"+n.notification_id||n.read)throw new Exception("Notification read bypassed server");}
                if(kind==3)view.NotificationRequest(false,"通知读取失败，请重试。");
            }
            if(i>=29&&i<35){
                int kind=i-29;
                var a=new LobbyView.Announcement{announcement_id="qa",title="公告展示测试：维护信息与版本说明",body="第一段测试正文，只用于排版验收。\n第二段支持换行，并将长文本分成多页供阅读。\n<script>仅按文字显示</script>\n这是下一页，不应在上一页被截断。",version=1,read=kind==2};
                view.SetAnnouncements(new LobbyView.Announcements{configured=true,items=kind==3?new LobbyView.Announcement[0]:new[]{a},unread_count=a.read||kind==3?0:1});
                if(kind==0)view.Handle("NoticeRequested");else view.Handle("AnnouncementsRequested");
                if(kind==4)view.AnnouncementRequest(false,"公告读取失败，请重试。");
                if(kind==5){content.Find("Lobby modal/ModalPrimary touch").GetComponent<Button>().onClick.Invoke();if(a.read)throw new Exception("Announcement read without server");}
            }
            if(i>=35&&i<39){
                int kind=i-35;var map=new LobbyView.DevelopmentMap{scope="development",map_id="M001",map_version="fd10-development-2",width=72000,height=54000,columns=4,rows=3,room_count=12,link_count=17,room_preview_available=kind==0};
                if(!map.Compatible())throw new Exception("Generated map rejected");if(kind==2){map.map_version="different";if(map.Compatible())throw new Exception("Mismatched map accepted");}
                view.SetMap(kind==3?null:map);view.Handle("MapInfoRequested");
                if(kind==3){content.Find("Lobby modal/ModalPrimary touch").GetComponent<Button>().onClick.Invoke();if(dispatched!="LobbyRetryRequested")throw new Exception("Map refresh missing");view.Handle("MapInfoRequested");}
            }
            if(i>=39&&i<44){
                int kind=i-39;var a=new LobbyView.OwnedAppearance{scope="development",role_id="qa-role",player_id="qa-player",base_avatar_id="appearance_female_01",revision=1,slots=new LobbyView.AppearanceSlots{outfit="local-initial"},entitlements=new[]{"local-initial"}};
                if(!a.Valid())throw new Exception("Owned appearance rejected");a.slots.head="unowned";if(a.Valid())throw new Exception("Unowned head accepted");a.slots.head=null;
                view.SetAppearance(kind==2?null:a);view.Handle(kind==1?"InventoryRequested":"OutfitRequested");
                if(kind==0){content.Find("Lobby modal/ModalPrimary touch").GetComponent<Button>().onClick.Invoke();if(dispatched!="AppearanceSave")throw new Exception("Save route missing");}
                if(kind==3)view.AppearanceRequest(false,"保存结果未确认，请刷新资料核对。");
                if(kind==4)view.AppearanceRequest(false,null,"当前装扮已由服务器保存。");
            }
            if(i>=44&&i<48){
                int kind=i-44;var data=new LobbyView.CodexCatalog{scope="development",catalog_version="fd22-metadata-1",items=new[]{new LobbyView.CodexEntry{entry_id="C001",title="开天石影",category="MYTH",era_id="E000",unlocked=kind==0},new LobbyView.CodexEntry{entry_id="C006",title="青龙偃月刀意象",category="LITERATURE",era_id="E005"}}};
                if(!data.Valid())throw new Exception("Catalog rejected");data.items[0].story_available=true;if(!data.Valid())throw new Exception("Available story metadata rejected");data.items[0].story_available=false;
                view.SetCodex(kind==2?null:data);view.Handle("CodexRequested");
                if(kind==1){content.Find("Lobby modal/ModalPrimary touch").GetComponent<Button>().onClick.Invoke();if(!content.Find("Lobby modal/ModalBody2").GetComponent<Text>().text.Contains("文学"))throw new Exception("C006 cultural label missing");}
                if(kind==3)view.CodexRequest(false,"图鉴目录读取失败，请重试。");
            }
            foreach(var text in content.GetComponentsInChildren<Text>(true))if(text.text.Contains("68%")||text.text.Contains("9,860")||text.text=="晴川"||text.text=="Lv.8")throw new Exception("Preview sample leaked: "+text.name);
            if(i>=2&&i<=6||i==8){var scrim=content.Find("Lobby modal/ModalScrim").GetComponent<Image>();if(!scrim.raycastTarget)throw new Exception("Modal input is not blocked");}
            if(i==2){view.Handle("TrainingRequested");if(dispatched!="TrainingRequested")throw new Exception("Training route missing");}
            if(i==5){if(dispatched!="MatchPrepareRequested")throw new Exception("Prepare route missing");view.Handle("PrepareCancelled");if(dispatched!="MatchCancelled"||view.HasModal)throw new Exception("Prepare cancel missing");view.Handle("MatchPrepareRequested");}
            if(i==9){
                var value=new LobbyCampaign{campaign_id="qa-only",scope="global",revision=2,current=68,target=100,next_zone_name="测试展区",as_of="test",release_state="collecting",stages=new[]{new LobbyCampaign.Stage{zone_id="test",title="测试展区",state="collecting",category="fiction"}}};
                var store=new LobbyCampaignStore();if(!store.Apply(value)||store.Apply(value))throw new Exception("Campaign revision check failed");
                var stale=JsonUtility.FromJson<LobbyCampaign>(JsonUtility.ToJson(value));stale.revision=1;if(store.Apply(stale))throw new Exception("Stale campaign accepted");stale.target=0;stale.revision=3;if(store.Apply(stale))throw new Exception("Invalid campaign accepted");
                view.SetCampaign(value,null);var fill=content.Find("GlobalProgressFill").GetComponent<Image>();if(Mathf.Abs(fill.fillAmount-.68f)>.001f||Mathf.Abs(fill.rectTransform.rect.width-322)>.001f)throw new Exception("Progress ratio invalid");
                view.Handle("GrowthRequested");if(content.Find("Lobby modal/EraTitle0").GetComponent<Text>().text!="测试展区")throw new Exception("Campaign modal differs from card");
            }
            if(i==6){
                foreach(var features in new[]{null,new[]{new LobbyView.Feature{module="inventory",enabled=false}},new[]{new LobbyView.Feature{module="inventory",enabled=true}}}){
                    view.SetFeatures(features);view.Handle("InventoryRequested");
                    if(dispatched!="AppearanceRefresh"||content.Find("Lobby modal/ModalTitle").GetComponent<Text>().text!="背包 · 外观权益"||content.Find("Lobby modal/ModalBody1").GetComponent<Text>().text!="装扮资料暂不可用")throw new Exception("Missing owned data treated as inventory");
                }
            }
            if(i==10){view.AdmissionFailed("正式匹配服务尚未接入。");content.Find("Lobby modal/ModalPrimary touch").GetComponent<Button>().onClick.Invoke();if(dispatched!="MatchPrepareRequested")throw new Exception("Retry missing");view.AdmissionFailed("正式匹配服务尚未接入。");}
            if(i==11){view.SetConnection(false,"12:00:00",true);view.Handle("ModalClosed");if(content.Find("MatchStart touch").GetComponent<Button>().interactable)throw new Exception("Offline dismissal enabled matching");dispatched=null;view.Handle("MatchPrepareRequested");view.Handle("TrainingRequested");if(dispatched!=null)throw new Exception("Offline action allowed");content.Find("Offline reconnect").GetComponent<Button>().onClick.Invoke();if(dispatched!="ReconnectRequested")throw new Exception("Reconnect route missing");view.SetConnection(false,"12:00:00",true);}
            if(i>=12&&i<=14){
                var value=new LobbyCampaign{campaign_id="qa-release",scope="global",revision=3,current=100,target=100,next_zone_id="test",next_zone_name="测试展区",as_of="test",release_state=i==13?"preparing":"published",published_revision=1,stages=new[]{new LobbyCampaign.Stage{zone_id="test",title="测试展区",state=i==13?"preparing":"published",category="myth"}}};
                var seen=new System.Collections.Generic.HashSet<string>();view.ConfigureNotices("qa-role",key=>seen.Contains(key),key=>seen.Add(key));
                if(value.NoticeKey("qa-role")==value.NoticeKey("other-role")&&i!=13)throw new Exception("Notice scope collision");
                view.Handle("HelpRequested");view.SetCampaign(value,null);if(seen.Count!=0)throw new Exception("Notice interrupted modal");
                if(i==12){view.CampaignFailed("断网");view.Handle("ModalClosed");if(seen.Count!=0)throw new Exception("Stale release notice shown");view.Handle("GrowthRequested");content.Find("Lobby modal/Progress retry").GetComponent<Button>().onClick.Invoke();if(dispatched!="CampaignRetryRequested")throw new Exception("Campaign retry missing");}
                if(i==13){view.Handle("ModalClosed");if(seen.Count!=0||view.HasModal)throw new Exception("Preparing treated as published");view.Handle("GrowthRequested");}
                if(i==14){view.Handle("ModalClosed");if(seen.Count!=1||!view.HasModal)throw new Exception("Deferred release missing");view.Handle("ModalClosed");view.SetCampaign(value,null);if(view.HasModal||seen.Count!=1)throw new Exception("Release repeated");value.published_revision=2;value.revision=4;view.SetCampaign(value,null);if(seen.Count!=2||!view.HasModal)throw new Exception("New publication suppressed");}
            }
            if(i>=15&&i<20){
                var board=new LobbyRanking{rank_board_id="qa-board",season_id="qa-season",scope="global",revision=10,as_of="test",rows=new[]{new LobbyRanking.Row{role_id="a",name="测试甲",rank=1,score=100},new LobbyRanking.Row{role_id="b",name="测试乙",rank=1,score=100},new LobbyRanking.Row{role_id="c",name="测试丙",rank=3,score=50}}};
                if(i==15)board.rows=new LobbyRanking.Row[0];
                if(i==17)board.self=new LobbyRanking.Row{role_id="qa-self",name="我的角色",rank=42,score=12345678};
                var store=new LobbyRankingStore();if(!store.Apply(board,"qa-self"))throw new Exception("Valid ranking rejected");
                var stale=JsonUtility.FromJson<LobbyRanking>(JsonUtility.ToJson(board));stale.revision=9;if(store.Apply(stale,"qa-self"))throw new Exception("Old rank revision accepted");
                if(i==19){stale.season_id="new-season";stale.revision=0;stale.rows=new LobbyRanking.Row[0];stale.self=null;if(!store.Apply(stale,"qa-self"))throw new Exception("Season did not replace");board=stale;}
                if(i==17&&board.Valid("other-role"))throw new Exception("Other role self accepted");
                view.SetRanking(board,"ready");if(i==18)view.SetRanking(null,"failed");
                string own=content.Find("MyRank").GetComponent<Text>().text;
                if((i==15||i==19)&&own!="还没有排行记录")throw new Exception("Empty rank state missing");
                if(i==16&&own!="暂未上榜")throw new Exception("Unlisted self missing");
                if(i==17&&own!="我的排名 42")throw new Exception("Self rank missing");
                if(i==18&&own.Contains("记录"))throw new Exception("Failure shown as empty");
                if((i==15||i==18||i==19)&&content.Find("RankName0").GetComponent<Text>().text!="")throw new Exception("Old ranking retained");
                view.Handle("RankingRequested");content.Find("Lobby modal/Rank refresh").GetComponent<Button>().onClick.Invoke();if(dispatched!="RankingRetryRequested")throw new Exception("Ranking refresh not routed");
                if(!content.Find("MatchStart touch").GetComponent<Button>().interactable)throw new Exception("Optional ranking blocked match");
            }
            if(i>=48){
                view.SetProfileIdentity("player-qa-owned");view.Handle("SettingsRequested");if(dispatched!="SettingsOpen")throw new Exception("Settings route missing");dispatched=null;view.Handle("AccountSettingsRequested");
                if(dispatched!=null)throw new Exception("Inspection dispatched logout");
                if(i>48)content.Find("Lobby modal/ModalPrimary touch").GetComponent<Button>().onClick.Invoke();
                if(i==48+1){content.Find("Lobby modal/ModalSecondary touch").GetComponent<Button>().onClick.Invoke();if(dispatched!=null||view.HasModal)throw new Exception("Cancel failed");view.Handle("AccountSettingsRequested");content.Find("Lobby modal/ModalPrimary touch").GetComponent<Button>().onClick.Invoke();}
                if(i==48+2){view.LogoutState(true);view.Handle("ModalClosed");if(!view.HasModal)throw new Exception("Busy logout closed");foreach(var b in content.Find("Lobby modal").GetComponentsInChildren<Button>())if(b.interactable)throw new Exception("Busy logout action enabled");}
                if(i==48+3){view.LogoutState(false,"退出失败，请重试。");content.Find("Lobby modal/ModalPrimary touch").GetComponent<Button>().onClick.Invoke();if(dispatched!="LogoutConfirmed")throw new Exception("Retry missing");}
            }
            var heading=content.Find("GlobalTitle");if(heading==null)heading=content.Find("RoleName");if(heading!=null&&(heading.GetComponent<Text>().fontStyle!=FontStyle.Normal||heading.GetComponent<Text>().font!=Resources.Load<Font>("GameUI/LobbyChineseBold")))throw new Exception("True bold missing");
            Canvas.ForceUpdateCanvases();camera.Render();var previous=RenderTexture.active;RenderTexture.active=rt;var png=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);png.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);png.Apply();File.WriteAllBytes(Path.Combine(folder,cases[i]+(scale==1?"":"-scaled")+".png"),png.EncodeToPNG());RenderTexture.active=previous;
            view.Dispose();UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(png);
        }
        rt.Release();UnityEngine.Object.DestroyImmediate(camera.gameObject);Debug.Log("UI06 52-state render PASS scale="+scale+": reconnect budget, offline action gating, stale/manual refresh, preparing, deferred scoped release dedup, ranking empty/unlisted/self/failure/season/refresh, prior lobby checks");
    }
}
