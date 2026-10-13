using System;
using System.Reflection;
using CivilizationReset;
using UnityEditor;
using UnityEngine;
public static class WechatClientChecks {
 static void Check(bool value,string reason){if(!value)throw new Exception(reason);}
 public static void Run(){try{
 var d=new DevelopmentSession.Data{mode="wechat-mini",account_id="fixture",session_id="session",refresh_token="refresh",access_token="access",token="access",expires_in=900,refresh_expires_in=604800};
 Check(DevelopmentSession.Valid(d,"wechat-mini"),"Formal session rejected");Check(!DevelopmentSession.Valid(d),"Formal session accepted as development");
 d.mode="local-test";Check(DevelopmentSession.Valid(d),"Development regression");Check(!DevelopmentSession.Valid(d,"wechat-mini"),"Development accepted as formal");
 d.mode="wechat-mini";d.token="wrong";Check(!DevelopmentSession.Valid(d,"wechat-mini"),"Mismatched token accepted");d.token="access";
 Check(!DevelopmentSession.Valid(d,"unknown"),"Unknown mode accepted");d.expires_in=901;Check(!DevelopmentSession.Valid(d,"wechat-mini"),"Excess token lifetime accepted");
 var go=new GameObject("Credential fixture");var c=go.AddComponent<WechatLoginClient>();var flags=BindingFlags.Instance|BindingFlags.NonPublic;
 typeof(WechatLoginClient).GetField("<Busy>k__BackingField",flags).SetValue(c,true);typeof(WechatLoginClient).GetField("requestId",flags).SetValue(c,"new");
 c.OnWechatCode("{\"request_id\":\"old\",\"code\":\"fixture\"}");Check(typeof(WechatLoginClient).GetField("code",flags).GetValue(c)==null,"Late callback accepted");
 c.OnWechatCode("{\"request_id\":\"new\",\"code\":\"fixture\"}");Check((string)typeof(WechatLoginClient).GetField("code",flags).GetValue(c)=="fixture","Current callback lost");
 c.Cancel();c.OnWechatCode("{\"request_id\":\"new\",\"code\":\"fixture\"}");Check(!c.Busy&&typeof(WechatLoginClient).GetField("code",flags).GetValue(c)==null,"Cancel retained credential");UnityEngine.Object.DestroyImmediate(go);
 var root=new GameObject("Canvas",typeof(RectTransform),typeof(Canvas));
 var login=new GameObject("Login",typeof(RectTransform),typeof(BootPage),typeof(LoginPage));login.transform.SetParent(root.transform,false);
 var boot=login.GetComponent<BootPage>();boot.ResourceFolder="UI02";boot.Initialize(Resources.Load<Font>("GameUI/PrototypeChinese"),null);
 var page=login.GetComponent<LoginPage>();page.Prepare();var controller=login.AddComponent<WechatLoginPage>();
 typeof(WechatLoginPage).GetField("page",flags).SetValue(controller,page);
 var policyType=typeof(WechatLoginPage).GetNestedType("Policy",BindingFlags.NonPublic);
 var policy=JsonUtility.FromJson("{\"agreement_versions\":{\"terms\":\"fixture-v1\",\"privacy\":\"fixture-v1\"},\"terms\":\"条款夹具\",\"privacy\":\"隐私夹具\"}",policyType);
 typeof(WechatLoginPage).GetField("policy",flags).SetValue(controller,policy);
 page.SetWaiting(false);Check(login.transform.Find("LoginLabel").GetComponentInChildren<UnityEngine.UI.Text>().text=="微信登录","Wrong platform label");
 page.Handle("LoginButton");Check(!controller.HasConsent&&!page.IsWaiting,"Unconsented platform login");
 page.Handle("TermsLink");Check(page.PolicyVisible,"Formal policy unavailable");page.Handle("PolicyBack");page.Handle("ConsentCheckbox");Check(controller.HasConsent,"Formal consent not wired");
 typeof(WechatLoginPage).GetField("busy",flags).SetValue(controller,true);page.Handle("ConsentCheckbox");Check(controller.HasConsent,"Busy changed consent");
 UnityEngine.Object.DestroyImmediate(root);
 Debug.Log("WECHAT CLIENT PASS: mode separation, token bounds, callback correlation and cancellation; compile passed");EditorApplication.Exit(0);
 }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}}
}
