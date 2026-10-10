using System;
using System.Collections;
using CivilizationReset;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad] public static class BossAnimationChecks
{
    static BossAnimationChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("BossAnimationChecks",false)){SessionState.SetBool("BossAnimationChecks",false);new GameObject("Boss Animation QA").AddComponent<BossAnimationRunner>();}};}
    public static void Run(){if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/"))throw new Exception("Isolated project required");EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);var view=EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));view.Show();SessionState.SetBool("BossAnimationChecks",true);EditorApplication.isPlaying=true;}
}
public sealed class BossAnimationRunner:MonoBehaviour
{
    BossAnimation player;int checks;bool flip;float now;RoomGameplay.Npc npc;
    void Check(bool ok,string why){if(!ok)throw new Exception(why);checks++;}
    void Receive(string state,float x=0,float aim=-1){npc=new RoomGameplay.Npc{id="boss",boss_id="B001",kind="boss",state=state,x=x,y=8000,aim_x=aim,telegraph_remaining_ms=400};player.Receive(new[]{npc});}
    IEnumerator Start(){
        player=new BossAnimation(()=>now);
        foreach(var boss in new[]{"B001","B002","B003","P001"}){var a=player.Load(boss);Check(a!=null&&a.frames.Length==8,"atlas "+boss);foreach(var f in a.frames)Check(f.pivot_x>=0&&f.pivot_x<=f.w&&f.pivot_y==f.h,"foot pivot bounds");}
        Check(player.Load("unknown")==null,"missing candidate safe fallback");
        var doors=new DecorationView(()=>now);var d=new RoomGameplay.Decoration{id="door",destroyed=false};
        foreach(var name in new[]{"door_intact","door_broken"}){Check(Resources.Load<Texture2D>("BossAnimations/"+name)!=null,"door texture");Check(Resources.Load<TextAsset>("BossAnimations/"+name)!=null,"door crop");}
        doors.Receive(new[]{d});Check(doors.Progress("door")==0,"intact state");d.destroyed=true;doors.Receive(new[]{d});now+=.125f;Check(Mathf.Abs(doors.Progress("door")-.5f)<.01f,"authoritative destruction fade");doors.SetActive(false);now+=1;Check(Mathf.Abs(doors.Progress("door")-.5f)<.01f,"paused fade");doors.SetActive(true);Check(doors.Progress("door")==1,"finished fade");doors.Receive(null);doors.Receive(new[]{d});Check(doors.Progress("door")==1,"reconnected destroyed door never replays");now=0;

        Receive("enter");Check(player.Sample(npc).frame==0,"entry idle");
        now=.2f;Receive("chase",100);Check(player.Sample(npc).frame>=2&&player.Sample(npc).frame<=3,"movement pose");
        now=.3f;Receive("telegraph",100,1);Check(player.Sample(npc).frame==4&&player.Sample(npc).flip,"right-facing windup");
        now=10;Check(player.Sample(npc).frame==4,"lost packets never invent attack release");
        Receive("recover",100);Check(player.Sample(npc).frame==5,"authority releases ordinary attack");
        player.SetActive(false);int held=player.Sample(npc).frame;now=11;Receive("chase",200);Check(player.Sample(npc).frame==held,"pause holds while snapshots arrive");
        player.SetActive(true);Check(player.Sample(npc).frame==2,"resume uses fresh authority");
        Receive("search",200,-1);Check(player.Sample(npc).frame==6&&!player.Sample(npc).flip,"search prepare");
        now+=.2f;Receive("recover",200);Check(player.Sample(npc).frame==7,"search release on server completion");
        Receive("break",200,-1);Check(player.Sample(npc).frame==6,"break prepare");
        Receive("retarget",200);Check(player.Sample(npc).frame<2,"cancelled special no release");
        Receive("charge_warning",200,-1);Check(player.Sample(npc).frame==6&&!player.Sample(npc).flip,"charge aim aligns left");
        Receive("charge",250,-1);Check(player.Sample(npc).frame==7,"charge stride");
        now+=.4f;var stale=player.Sample(npc);now+=2;Check(player.Sample(npc).frame==stale.frame,"stale animation holds");
        player.Receive(null);Check(player.Sample(npc).frame==0,"invisible history cleared");
        npc=new RoomGameplay.Npc{id="patrol-test",kind="patrol",state="patrol",x=0,y=0};player.Receive(new[]{npc});
        foreach(var state in new[]{"patrol","investigate","chase"}){now+=.1f;npc.state=state;npc.x+=100;player.Receive(new[]{npc});Check(player.Sample(npc).frame>=2&&player.Sample(npc).frame<=3,"patrol locomotion "+state);}
        npc.state="telegraph";npc.aim_x=1;player.Receive(new[]{npc});Check(player.Sample(npc).frame==4&&player.Sample(npc).flip,"patrol telegraph direction");
        now+=10;Check(player.Sample(npc).frame==4,"patrol no local attack release");
        npc.state="recover";player.Receive(new[]{npc});Check(player.Sample(npc).frame==5,"patrol authoritative release");
        player.Receive(null);npc.state="recover";player.Receive(new[]{npc});Check(player.Sample(npc).frame==0,"late recovery never replays unseen attack");
        Debug.Log("BOSS ANIMATION ASSERTIONS PASSED: "+checks);
        foreach(bool mirror in new[]{false,true}){flip=mirror;yield return new WaitForSecondsRealtime(.5f);ScreenCapture.CaptureScreenshot(Application.dataPath+"/../../boss-animation-"+(flip?"right":"left")+".png");yield return new WaitForEndOfFrame();yield return null;}
        Debug.Log("BOSS ANIMATION PASS: "+checks+" assertions, 32 frames in both orientations; no authoritative mutation");EditorApplication.Exit(0);
    }
    void OnGUI(){if(player==null)return;GUI.depth=-10000;GUI.color=new Color(.12f,.16f,.2f,1);GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);GUI.color=Color.white;
        var names=new[]{"B001","B002","B003","P001"};var labels=new[]{"idle A","idle B","walk A","walk B","windup","strike","special prep","special action"};
        float w=Screen.width/8f,h=Screen.height/4f;
        for(int row=0;row<4;row++)for(int col=0;col<8;col++){float x=(col+.5f)*w,y=(row+1)*h-30;
            GUI.Label(new Rect(col*w+5,row*h+4,w,26),names[row]+" "+labels[col]);
            player.DrawFrame(names[row],col,flip,new Vector2(x,y),Mathf.Min(h-55,w*.45f));
            GUI.color=Color.cyan;GUI.DrawTexture(new Rect(x-2,y-2,4,4),Texture2D.whiteTexture);GUI.color=Color.white;
        }
    }
}
