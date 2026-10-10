using System;
using System.Collections.Generic;
using CivilizationReset;
using UnityEngine;
public static class ProfileSettingsSyncChecks {
 static int count;
 static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);count++;}
 static Dictionary<string,object> Fields(params object[] pairs){var d=new Dictionary<string,object>();for(int i=0;i<pairs.Length;i+=2)d[(string)pairs[i]]=pairs[i+1];return d;}
 static void Bad(string key,object value){bool rejected=false;try{ProfileSettingsSync.Validate(key,value);}catch(ArgumentException){rejected=true;}Check(rejected,"accepted invalid "+key);}
 public static void Run(){
  if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/"))throw new Exception("isolated only");count=0;
  var s=new ProfileSettingsSync(Fields("music_volume",.8));int applied=0;s.LocalChanged+=(k,v)=>applied++;
  var read=s.Take(0);Check(read.Kind==ProfileSettingsSync.Operation.Read&&read.Body()==null,"initial GET");Check(s.Take(0)==null,"one request");
  s.Change("music_volume",.3,0);Check(applied==1&&(double)s.Local["music_volume"]==.3,"local immediate");
  Check(s.Complete(read.Id,200,Fields(),0),"empty cloud");Check((double)s.Local["music_volume"]==.3,"empty not mute");Check(s.Take(.99)==null,"debounce");
  var patch=s.Take(1);Check(patch.ChangedFields.Count==1&&patch.Revision==0,"partial write");Check(patch.Body().Contains("\"music_volume\":0.3"),"JSON numeric");
  patch.ChangedFields.Clear();Check(patch.ChangedFields.Count==1,"immutable request");
  s.Change("music_volume",.7,1.1);s.Complete(patch.Id,200,Fields("music_volume",.3),1);Check((double)s.Local["music_volume"]==.7&&s.HasPending,"new edit survives receipt");Check(!s.Complete(patch.Id,200,Fields(),1),"duplicate ignored");Check(s.Take(2)==null,"new debounce");
  patch=s.Take(2.2);s.Complete(patch.Id,409,null,0);read=s.Take(2.2);Check(read.Kind==ProfileSettingsSync.Operation.Read,"conflict GET");
  s.Complete(read.Id,200,Fields("music_volume",.2,"quality","high"),2);Check((double)s.Local["music_volume"]==.7&&(string)s.Local["quality"]=="high","conflict merge actual fields");
  patch=s.Take(2.2);Check(patch.Revision==2&&patch.ChangedFields.Count==1,"conflict retry scope");s.Complete(patch.Id,409,null,0);Check(s.Take(99)==null&&s.HasPending,"no second automatic retry");
  s.Retry();read=s.Take(99);Check(read.Kind==ProfileSettingsSync.Operation.Read,"explicit retry rereads");s.Complete(read.Id,200,Fields("quality","low"),3);patch=s.Take(99);s.Complete(patch.Id,200,Fields("music_volume",.7,"quality","low"),4);Check(!s.HasPending,"retry success");
  s.Change("effects_volume",.4,100);patch=s.Take(101);s.Complete(patch.Id,503,null,0);Check((double)s.Local["effects_volume"]==.4&&s.Take(200)==null,"failure retains local no storm");
  s.Retry();read=s.Take(201);s.Cancel();Check(!s.Complete(read.Id,200,Fields(),5),"canceled response ignored");Check(s.HasPending,"cancel retains edit");read=s.Take(201);s.Complete(read.Id,200,Fields(),5);patch=s.Take(201);Check(patch.ChangedFields.ContainsKey("effects_volume"),"cancel recovers batch");s.Complete(patch.Id,200,Fields("effects_volume",.1),6);Check(s.HasPending&&s.Take(210)==null,"bad receipt no loss");
  var b=new ProfileSettingsSync();read=b.Take(0);b.Complete(read.Id,401,null,0);Check(b.Take(1)==null&&!b.HasPending,"account isolated and auth stops");
  foreach(var pair in Fields("music_volume",0,"effects_volume",1f,"vibration",true,"quality","standard","text_size","large","control_layout","left_handed")){ProfileSettingsSync.Validate(pair.Key,pair.Value);count++;}
  Bad("music_volume",true);Bad("music_volume",double.NaN);Bad("effects_volume",double.PositiveInfinity);Bad("music_volume",-1);Bad("music_volume",1.1);Bad("music_volume","0.2");Bad("vibration",1);Bad("quality","ultra");Bad("text_size",null);Bad("control_layout","right");Bad("account_id","b");
  var c=new ProfileSettingsSync();c.Change("vibration",false,0);read=c.Take(0);c.Complete(read.Id,200,Fields("vibration",true),0);Check((bool)c.Local["vibration"]==false,"first read cannot overwrite dirty");patch=c.Take(1);Check(patch.Body().Contains("\"vibration\":false"),"false serializes");c.Complete(patch.Id,200,Fields("vibration",false),1);c.Change("vibration",false,2);Check(c.Take(3)==null,"same value no write");
  Debug.Log("PROFILE SETTINGS SYNC PASS: "+count+" assertions");
 }
}
