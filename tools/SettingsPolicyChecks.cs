using System;
using System.Reflection;
using System.Collections.Generic;
using CivilizationReset;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
public static class SettingsPolicyChecks {
 public static void Run(){
  if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/"))throw new Exception("isolated only");
  var owner=new GameObject("Owner").AddComponent<ProfileSettingsClient>();owner.enabled=false;
  typeof(ProfileSettingsClient).GetProperty("Sync").SetValue(owner,new ProfileSettingsSync(new Dictionary<string,object>()));
  ProfileSettingsPanel.Open(owner,owner,_=>{});var panel=UnityEngine.Object.FindObjectOfType<ProfileSettingsPanel>();
  if(!panel.transform.Find("Settings panel/Viewport/Rows/用户协议")||!panel.transform.Find("Settings panel/Viewport/Rows/隐私说明"))throw new Exception("missing entries");
  var flags=BindingFlags.NonPublic|BindingFlags.Instance;
  typeof(ProfileSettingsPanel).GetField("policyOpen",flags).SetValue(panel,true);
  typeof(ProfileSettingsPanel).GetField("policyVersion",flags).SetValue(panel,"local-test-v1");
  typeof(ProfileSettingsPanel).GetField("policyText",flags).SetValue(panel,new string('文',6000)+"<b>text</b>");
  typeof(ProfileSettingsPanel).GetMethod("DrawPolicy",flags).Invoke(panel,null);
  Text body=null,version=null;foreach(var t in panel.GetComponentsInChildren<Text>()){if(t.name=="Policy body")body=t;if(t.name=="Policy version")version=t;}
  if(!body||body.supportRichText||body.rectTransform.rect.height<1000)throw new Exception("long text unsafe or clipped");
  if(!version||!version.text.Contains("local-test-v1")||!version.text.Contains("非正式"))throw new Exception("version label");
  foreach(var b in panel.GetComponentsInChildren<Button>())if(b.GetComponent<RectTransform>().rect.height<44)throw new Exception("touch target");
  if(owner.Sync.HasPending||owner.Sync.Local.Count!=0)throw new Exception("settings mutated");
  Debug.Log("POLICY VIEW PASS: entries, literal long text, version, development label, touch targets, preferences unchanged");
 }
}
