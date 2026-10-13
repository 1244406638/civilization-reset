using System;
using System.Collections;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
namespace CivilizationReset {
 public sealed class ProfileSettingsClient:MonoBehaviour {
  static ProfileSettingsClient current;
  string account,token,key;bool busy,focused=true,paused;UnityWebRequest request;int generation;
  public ProfileSettingsSync Sync {get;private set;}
  public static ProfileSettingsClient Bind(string access){
   string account=DevelopmentIdentity.AccountId,url;if(string.IsNullOrEmpty(account)||!ServiceEndpoint.TryUrl("/v1/profile/settings",out url))return null;
   if(current&&current.account==account){current.token=access;return current;}
   if(current){current.Stop();Destroy(current.gameObject);current=null;}SettingsRuntime.Reset();
   var go=new GameObject("Account settings");DontDestroyOnLoad(go);var client=go.AddComponent<ProfileSettingsClient>();current=client;client.account=account;client.token=access;
   using(var hash=SHA256.Create())client.key="cr.settings."+BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(url+"\n"+account))).Replace("-","");
   Dictionary<string,object> values,dirty;int ignored;
   if(!ProfileSettingsWire.Parse(PlayerPrefs.GetString(client.key,""),out values,out ignored))values=new Dictionary<string,object>();
   client.Sync=new ProfileSettingsSync(values);if(ProfileSettingsWire.Parse(PlayerPrefs.GetString(client.key+".dirty",""),out dirty,out ignored))client.Sync.RestoreDirty(dirty);
   foreach(var p in client.Sync.Local)SettingsRuntime.Apply(p.Key,p.Value);
   client.Sync.LocalChanged+=(k,v)=>{SettingsRuntime.Apply(k,v);client.Persist();};return client;
  }
  internal string SessionToken=>token;
  public void Change(string field,object value){Sync.Change(field,value,Time.realtimeSinceStartup);Persist();}
  public void Retry(){Sync.Retry();}
  void Update(){if(account!=DevelopmentIdentity.AccountId){Stop();if(current==this){current=null;SettingsRuntime.Reset();}Destroy(gameObject);return;}if(Sync==null||busy||!focused||paused)return;var next=Sync.Take(Time.realtimeSinceStartup);if(next!=null)StartCoroutine(Send(next));}
  IEnumerator Send(ProfileSettingsSync.Request next){busy=true;int stamp=generation;string url;
   if(!ServiceEndpoint.TryUrl("/v1/profile/settings",out url)){Sync.Complete(next.Id,0,null,0);busy=false;yield break;}
   using(var r=new UnityWebRequest(url,next.Kind==ProfileSettingsSync.Operation.Read?"GET":"PATCH")){
    request=r;r.downloadHandler=new DownloadHandlerBuffer();r.timeout=8;r.redirectLimit=0;
    if(next.Body()!=null){r.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(next.Body()));r.SetRequestHeader("Content-Type","application/json");}
    yield return DevelopmentSession.Ready(token);if(stamp!=generation||account!=DevelopmentIdentity.AccountId)yield break;DevelopmentSession.Authorize(r,token);yield return DesktopTransport.Send(r);
    if(stamp!=generation||account!=DevelopmentIdentity.AccountId)yield break;DevelopmentSession.Observe(r,token);
    Dictionary<string,object> fields=null;int revision=0;int code=(int)r.responseCode;if(code==200&&!ProfileSettingsWire.Parse(r.downloadHandler.text,out fields,out revision))code=0;
    Sync.Complete(next.Id,code,fields,revision);request=null;busy=false;Persist();
   }
  }
  void Persist(){if(Sync==null||string.IsNullOrEmpty(key))return;PlayerPrefs.SetString(key,ProfileSettingsWire.Store(Sync.Local));PlayerPrefs.SetString(key+".dirty",ProfileSettingsWire.Store(Sync.Dirty));PlayerPrefs.Save();}
  void Stop(){generation++;if(request!=null)request.Abort();request=null;StopAllCoroutines();busy=false;if(Sync!=null)Sync.Cancel();Persist();}
  void OnApplicationFocus(bool value){focused=value;if(!value)Stop();}
  void OnApplicationPause(bool value){paused=value;if(value)Stop();}
  void OnApplicationQuit(){Stop();}
  void OnDestroy(){Stop();if(current==this)current=null;}
 }
}
