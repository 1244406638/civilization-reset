using System;
using System.Collections;
using System.Reflection;
using CivilizationReset;
using UnityEngine;
using UnityEngine.UI;
public static class LoginLifecycleChecks
{
    const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    static void Set(object o,string n,object v)=>o.GetType().GetField(n,F).SetValue(o,v);
    static object Get(object o,string n)=>o.GetType().GetField(n,F).GetValue(o);
    static object Call(object o,string n,params object[] args)=>o.GetType().GetMethod(n,F).Invoke(o,args);
    public static void Run(){
        var canvas=new GameObject("Canvas",typeof(RectTransform),typeof(Canvas));
        var go=new GameObject("Login",typeof(RectTransform),typeof(BootPage),typeof(LoginPage));go.transform.SetParent(canvas.transform,false);
        var boot=go.GetComponent<BootPage>();boot.ResourceFolder="UI02";boot.Initialize(Resources.Load<Font>("GameUI/PrototypeChinese"),null);
        var page=go.GetComponent<LoginPage>();page.Prepare();var api=go.AddComponent<LocalApiTest>();Set(api,"page",page);
        Set(api,"uncheckedSprite",go.transform.Find("ConsentCheckbox").GetComponentInChildren<Image>().sprite);
        var field=typeof(LocalApiTest).GetField("policy",F);var policy=JsonUtility.FromJson("{\"version\":\"qa-v1\",\"terms\":\"QA terms\",\"privacy\":\"QA privacy\"}",field.FieldType);Set(api,"policy",policy);
        Set(api,"consent",true);page.TestPolicy("测试协议","QA only");
        page.Handle("ConsentCheckbox");Check((bool)Get(api,"consent"),"Modal changed consent");
        page.Handle("LoginButton");Check(!(bool)Get(api,"busy"),"Modal started login");
        page.Handle("Help");Check((bool)Get(page,"policyOpen"),"Background entry changed modal");
        page.Handle("PolicyClose");Check((bool)Get(api,"consent")&&!(bool)Get(page,"policyOpen"),"Closing modal changed consent");
        Set(api,"busy",true);Check(!((IEnumerator)Call(api,"Login")).MoveNext(),"Duplicate login sent request");Set(api,"busy",false);
        Set(api,"generation",10);Check((bool)Call(api,"IsCurrent",10)&&!(bool)Call(api,"IsCurrent",9),"Request generation mismatch");
        Set(api,"routeIssued",true);Check(!(bool)Call(api,"IsCurrent",10)&&!((IEnumerator)Call(api,"Login")).MoveNext(),"Route consumed twice");Set(api,"routeIssued",false);
        page.TestPolicy("测试协议","QA only");Call(api,"OnApplicationPause",true);
        Check(!(bool)Get(api,"foreground")&&!(bool)Get(api,"consent")&&Get(api,"policy")==null&&!(bool)Get(page,"policyOpen"),"Background retained consent/document");
        Check(!(bool)Call(api,"IsCurrent",10)&&!((IEnumerator)Call(api,"Login")).MoveNext()&&!((IEnumerator)Call(api,"LoadPolicy")).MoveNext(),"Background sent or consumed request");
        Call(api,"OnApplicationFocus",false);Call(api,"OnApplicationPause",false);Check(!(bool)Get(api,"foreground"),"Pause resume ignored lost focus");
        Set(api,"foreground",true);Set(api,"policy",policy);Set(api,"consent",true);int before=(int)Get(api,"generation");Call(api,"OnDisable");Check((int)Get(api,"generation")==before+1&&Get(api,"policy")==null&&!(bool)Get(api,"consent"),"Disable failed to invalidate");
        var resolve=typeof(LocalApiTest).GetMethod("ResolvePolicyTitle",BindingFlags.NonPublic|BindingFlags.Static);Check((string)resolve.Invoke(null,new object[]{"TermsLink","测试隐私说明"})=="测试用户协议","Terms opened previous privacy");Check((string)resolve.Invoke(null,new object[]{"PolicyRetry","测试隐私说明"})=="测试隐私说明","Retry lost privacy kind");
        foreach(var json in new[]{"{}","{\"mode\":\"local-test\",\"token\":\"qa\"}"})Check(!DevelopmentSession.Valid(JsonUtility.FromJson<DevelopmentSession.Data>(json)),"Invalid session accepted");
        var session=new DevelopmentSession.Data{mode="local-test",token="qa",access_token="qa",refresh_token="qa-refresh",session_id="qa-session",account_id="qa-account",expires_in=900,refresh_expires_in=604800};
        Check(DevelopmentSession.Valid(session),"Valid development session rejected");session.expires_in=901;Check(!DevelopmentSession.Valid(session),"Excess lifetime accepted");session.expires_in=900;session.access_token="mismatch";Check(!DevelopmentSession.Valid(session),"Token mismatch accepted");
        api.enabled=false;Set(api,"policy",policy);Set(api,"consent",false);Set(api,"foreground",true);
        Check(api.Handle("ConsentCheckbox")&&!api.HasConsent,"Disabled component changed consent");
        Set(api,"consent",true);Check(!((IEnumerator)Call(api,"Login")).MoveNext()&&!((IEnumerator)Call(api,"LoadPolicy")).MoveNext(),"Disabled component started request");
        var classify=typeof(LocalApiTest).GetMethod("ClassifyNetworkFailure",BindingFlags.NonPublic|BindingFlags.Static);
        foreach(var error in new[]{"Request timeout","Request TIMED OUT","Connection timed out after 8000 milliseconds"})Check((string)classify.Invoke(null,new object[]{0L,error})=="TIMEOUT","Timeout classified as network failure");
        Check((string)classify.Invoke(null,new object[]{401L,"timeout"})=="AUTH_EXPIRED","401 lost priority");
        foreach(var error in new[]{null,"Connection reset"})Check((string)classify.Invoke(null,new object[]{0L,error})=="NETWORK","Connection failure mapping wrong");
        UnityEngine.Object.DestroyImmediate(canvas);Debug.Log("UI02 lifecycle PASS: modal isolation, consent preservation, duplicate lock, stale response gate, pause/disable invalidation, session validation, disabled entry guards, timeout variants");
    }
}
