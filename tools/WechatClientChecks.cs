using System;
using System.Reflection;
using CivilizationReset;
using UnityEditor;
using UnityEngine;
public static class WechatClientChecks {
 static void Check(bool value,string reason){if(!value)throw new Exception(reason);}
 public static void Run(){try{
 var bootData=new BootstrapClient.Data{manifest_version="signed-fixture",feature_flags=new BootstrapClient.Flags(),required_agreements=new[]{new BootstrapClient.Agreement{id="terms",version="v1"},new BootstrapClient.Agreement{id="privacy",version="v1"}}};
 Check(BootstrapClient.AgreementsSupported("wechat",bootData),"Formal agreements rejected");
 Check(!BootstrapClient.AgreementsSupported("development",bootData),"Formal agreements accepted as development");
 bootData.feature_flags.bundled_resources_allowed=true;Check(!BootstrapClient.AgreementsSupported("wechat",bootData),"Bundled formal bypass");bootData.feature_flags.bundled_resources_allowed=false;
 bootData.required_agreements[1].id="terms";Check(!BootstrapClient.AgreementsSupported("wechat",bootData),"Duplicate agreement accepted");bootData.required_agreements[1].id="privacy";
 bootData.required_agreements[0].version="local-test-v1";Check(!BootstrapClient.AgreementsSupported("wechat",bootData),"Test agreement accepted");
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
 var characterObject=new GameObject("Formal character fixture");var character=characterObject.AddComponent<CharacterPage>();
 typeof(CharacterPage).GetField("formalWorld",flags).SetValue(character,"world-main");
 var formalType=typeof(CharacterPage).GetNestedType("FormalData",BindingFlags.NonPublic);
 var parse=typeof(CharacterPage).GetMethod("FormalContext",flags);
 Func<string,object> context=json=>parse.Invoke(character,new[]{JsonUtility.FromJson(json,formalType)});
 Check(context("{\"world_id\":\"world-main\",\"roles\":[]}")!=null,"Empty formal profile rejected");
 Check(context("{\"world_id\":\"development-main\",\"roles\":[]}")==null,"Wrong world accepted");
 string valid="{\"world_id\":\"world-main\",\"profile\":{\"player_id\":\"p1\",\"world_id\":\"world-main\",\"role_id\":\"r1\",\"revision\":1},\"roles\":[{\"player_id\":\"p1\",\"world_id\":\"world-main\",\"role_id\":\"r1\",\"display_name\":\"角色\",\"base_avatar_id\":\"appearance_female_01\"}]}";
 Check(context(valid)!=null,"Existing formal role rejected");
 Check(context(valid.Replace("appearance_female_01","unowned"))==null,"Unknown avatar accepted");
 Check(context(valid.Replace("\"revision\":1","\"revision\":0"))==null,"Invalid profile revision accepted");
 Check(context(valid.Replace("\"display_name\":\"角色\"","\"display_name\":\"\""))==null,"Missing role identity accepted");
 string url;Check(ServiceEndpoint.TryCombine("https://fixture.invalid","/v1/profile/roles?world_id=world-main",out url),"World query rejected");
 foreach(var path in new[]{"/v1/profile/roles?cursor=x","/v1/profile/roles?world_id=x&world_id=y","/v1/profile/roles?world_id=x&token=x"})Check(!ServiceEndpoint.TryCombine("https://fixture.invalid",path,out url),"Unexpected formal query accepted");
 UnityEngine.Object.DestroyImmediate(characterObject);
 CharacterRecoveryChecks.Run();
 Debug.Log("WECHAT CLIENT PASS: mode separation, token bounds, callback correlation and cancellation; compile passed");EditorApplication.Exit(0);
 }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}}
}
