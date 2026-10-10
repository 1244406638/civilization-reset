using System;
using CivilizationReset;
using UnityEngine;
public static class MapContractChecks {
 public static void Run(){
  float now=0;var view=new RoomMapView(()=>now);
  var node=new RoomGameplay.Node{id="known",room="A",x=9000,y=9000};
  view.Gameplay=new RoomGameplay.State{nodes=new[]{node},self=new RoomGameplay.Self{hunt_hint=new RoomGameplay.Hint{room="B",expires=12000}}};
  Require(view.KnownNodes.Length==1&&view.HuntRoom=="B","authorized map markers missing");
  node.completed=true;Require(!view.KnownNodes[0].completed,"source mutation changed remembered map");
  view.KnownNodes[0].completed=true;Require(!view.KnownNodes[0].completed,"returned marker mutates history");
  now=.4f;Require(view.HuntRoom==null,"stale hunt marker retained");
  view.Gameplay=new RoomGameplay.State{nodes=new RoomGameplay.Node[0],self=new RoomGameplay.Self()};
  Require(view.KnownNodes.Length==1&&view.HuntRoom==null,"known task lost or expired hint retained");
  view.Gameplay=new RoomGameplay.State{nodes=new[]{node}};Require(view.KnownNodes[0].completed,"confirmed task completion not refreshed");
  view.Gameplay=null;Require(view.KnownNodes.Length==0,"new match inherits old tasks");
  var actor=new Rect(40,40,20,40);
  Require(RoomMapView.OcclusionOpacity(new Rect(30,30,40,60),actor,90,80)==.35f,"foreground prop does not fade");
  Require(RoomMapView.OcclusionOpacity(new Rect(30,30,40,40),actor,70,80)==1,"background prop faded");
  Require(RoomMapView.OcclusionOpacity(new Rect(100,30,40,60),actor,90,80)==1,"unrelated prop faded");
  Debug.Log("FD10 MAP CONTRACT PASS: 10 assertions");
 }
 static void Require(bool ok,string message){if(!ok)throw new Exception(message);}
}
