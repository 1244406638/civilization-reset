using System;
using System.Reflection;
using CivilizationReset;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
public static class ControlLayoutChecks {
 const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
 static int n;static object Get(object p,string key){return p.GetType().GetField(key,Flags).GetValue(p);}static void Call(object p,string key,params object[] args){p.GetType().GetMethod(key,Flags).Invoke(p,args);}static void Check(bool ok,string msg){if(!ok)throw new Exception("Control layout: "+msg);n++;}
 public static void Training(TrainingPage page){n=0;var stick=(PrototypeJoystick)Get(page,"joystick");var action=((Button)Get(page,"action")).GetComponent<RectTransform>();var actor=(RectTransform)Get(page,"actor");var actorPosition=actor.anchoredPosition;
  foreach(float scale in new[]{1f,1f/3f,.44f,1f}){
   SettingsRuntime.LeftHanded=false;Call(page,"ApplyCompact",scale);var start=action.anchoredPosition;var stickStart=stick.Center.anchoredPosition;Canvas.ForceUpdateCanvases();
   stick.InputEnabled=true;var e=new PointerEventData(null){pointerId=123,position=RectTransformUtility.WorldToScreenPoint(null,stick.Center.TransformPoint(Vector3.right*50))};stick.OnPointerDown(e);Check(stick.Value.x>0,"default positive input");
   SettingsRuntime.LeftHanded=true;Call(page,"ApplyCompact",scale);Check(stick.Value==Vector2.zero,"switch releases pointer");Check(stick.Center.anchoredPosition.x>960&&action.anchoredPosition.x<960,"left-hand physical sides");Check(actor.anchoredPosition==actorPosition,"world actor not mirrored");
   stick.InputEnabled=true;e=new PointerEventData(null){pointerId=124,position=RectTransformUtility.WorldToScreenPoint(null,stick.Center.TransformPoint(Vector3.right*50))};stick.OnPointerDown(e);Check(stick.Value.x>0,"left-hand positive input not inverted");stick.OnPointerUp(e);
   SettingsRuntime.LeftHanded=false;Call(page,"ApplyCompact",scale);Check(Vector2.Distance(action.anchoredPosition,start)<.01f&&Vector2.Distance(stick.Center.anchoredPosition,stickStart)<.01f,"roundtrip no drift");
  }
  var map=new RoomMapView();var type=typeof(RoomMapView);type.GetField("dragging",Flags).SetValue(map,true);type.GetField("joystick",Flags).SetValue(map,Vector2.right);map.Aim=new Vector2(.6f,.8f);SettingsRuntime.LeftHanded=true;Call(map,"CheckControlLayout");Check(!(bool)Get(map,"dragging")&&(Vector2)Get(map,"joystick")==Vector2.zero,"room switch releases drag");Check(map.Aim==new Vector2(.6f,.8f),"attack direction unchanged");
  foreach(float width in new[]{640f,1920f}){var r=new Rect(width-214,500,200,62);var mirrored=ControlLayout.Mirror(r,width);Check(mirrored.x==14&&mirrored.y==r.y&&mirrored.size==r.size,"room button geometry");Check(ControlLayout.Mirror(mirrored,width)==r,"room roundtrip");}
  SettingsRuntime.LeftHanded=false;Call(page,"ApplyCompact",1f);Debug.Log("CONTROL LAYOUT PASS: "+n+" assertions");
 }
}
