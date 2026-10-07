using System;
using CivilizationReset;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
[InitializeOnLoad]
public static class BootEntryChecks
{
    static BootEntryChecks(){EditorApplication.playModeStateChanged+=Entered;}
    public static void Run(){SessionState.SetBool("BootEntryChecks",true);EditorApplication.isPlaying=true;}
    static void Entered(PlayModeStateChange state){if(state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool("BootEntryChecks",false))return;SessionState.SetBool("BootEntryChecks",false);try{
        var root=new GameObject("Entry test",typeof(RectTransform),typeof(Canvas));
        var go=new GameObject("Boot",typeof(RectTransform),typeof(BootPage));go.transform.SetParent(root.transform,false);
        go.GetComponent<BootPage>().Initialize(Resources.Load<Font>("GameUI/PrototypeChinese"),null);
        var page=go.GetComponent<BootStatusPage>();
        go.GetComponent<BootPage>().ShowLogin();
        if(root.GetComponentsInChildren<LoginPage>(true).Length!=0)throw new Exception("Bootstrap bypassed");
        UnityEngine.Object.DestroyImmediate(go.GetComponent<BootstrapClient>());page.Requested=null; // View-only fixture; real startup is covered by BootstrapHttpChecks.
        page.Apply(new BootStatusPage.Snapshot{State=BootStatusPage.Stage.Maintenance});
        var enter=go.transform.Find("EnterButton").GetComponentInChildren<Button>();enter.onClick.Invoke();
        if(root.GetComponentsInChildren<LoginPage>(true).Length!=0)throw new Exception("Blocked state entered login");
        page.Apply(new BootStatusPage.Snapshot{State=BootStatusPage.Stage.Ready,CanEnter=true});enter.onClick.Invoke();enter.onClick.Invoke();
        if(root.GetComponentsInChildren<LoginPage>(true).Length!=1||go.activeSelf)throw new Exception("Login handoff/duplicate entry failed");
        Debug.Log("UI01 ENTRY PASS: real BootPage button binding -> one UI02 LoginPage; blocked state stays boot");EditorApplication.Exit(0);
    }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}}
}
