// Isolated engine checks: deterministic input acknowledgements under variable RTT.
using System;
using UnityEngine;
using CivilizationReset;
public static class TrainingMotionChecks {
 static void Check(bool ok,string message){if(!ok)throw new Exception("Motion: "+message);}
 public static void Run(){
  var m=new TrainingMotion();m.Receive(new Vector2(400,700),0,true);
  float serverX=400;int ack=0;
  // Responses acknowledge older inputs, while later inputs are already predicted.
  for(int frame=0;frame<180;frame++){
   float direction=frame<40?1:frame<70?0:frame<110?-1:0;
   var before=m.Position;
   m.Tick(new Vector2(direction,0),1f/60,true);
   Check(Mathf.Abs(m.Position.x-before.x-direction*260/60)<.02f,"frame movement/stop changed by acknowledgement");
   if(frame%8==7||frame%13==12){
    var pending=m.Pending();int count=Mathf.Max(0,pending.Length-3);
    for(int i=0;i<count;i++){serverX+=pending[i].x*260/60;ack=pending[i].seq;}
    before=m.Position;m.Receive(new Vector2(serverX,700),ack,false);
    Check(Vector2.Distance(before,m.Position)<.02f,"delayed acknowledgement jumped");
   }
  }
  var stopped=m.Position;Check(m.Tick(Vector2.right,1f/60,false)==stopped,"pause moved");
  m.Receive(new Vector2(870,450),0,true);
  for(int i=0;i<15;i++)m.Tick(Vector2.right,1f/60,true);
  Check(m.Position.x<=878,"obstacle crossed");
  m.Receive(new Vector2(400,700),0,true);
  for(int i=0;i<60;i++)m.Tick(Vector2.right,1f/60,true);
  stopped=m.Position;Check(m.Tick(Vector2.right,1f/60,true)==stopped,"stale response moved");
  Check(m.Pending().Length<=21,"stale queue unbounded");
  m.Receive(new Vector2(800,800),55,true);Check(m.Pending().Length==0&&m.Position==new Vector2(800,800),"checkpoint reset");
  m.Tick(Vector2.zero,1f/60,true);Check(m.Pending()[0].seq==56,"checkpoint sequence");
  m.Receive(new Vector2(800,800),56,true);Check(m.Tick(Vector2.right,1,true)==new Vector2(800,800),"long frame moved");
  Debug.Log("UI05 Motion checks PASS: variable RTT acknowledgements, stop, reverse, pause, collision, stale freeze, checkpoint sequence");
 }
}
