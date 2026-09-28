using UnityEngine;
using System;
using System.Collections.Generic;

namespace CivilizationReset
{
    // Presentation prediction only. Never sends positions, damage or completion to the server.
    public sealed class TrainingMotion
    {
        public Vector2 Position { get; private set; }
        [Serializable] public sealed class InputFrame { public int seq; public float x,y; }
        private readonly List<InputFrame> pending=new List<InputFrame>();
        private Vector2 predicted,offset;
        private float age,accumulator;
        private int nextSequence=1;
        private const float Step=1f/60;
        public InputFrame[] Pending(){return pending.ToArray();}
        private static bool Walk(Vector2 p)
        {
            return p.x>=40&&p.x<=2360&&p.y>=40&&p.y<=1560
                && !(p.x>878&&p.x<1142&&p.y>278&&p.y<622)
                && !(p.x>1378&&p.x<1662&&p.y>878&&p.y<1162);
        }
        private static Vector2 Move(Vector2 from,Vector2 delta)
        {
            // Same development geometry as tools/protocols/local-test-v0; small substeps prevent tunnelling.
            int count=Mathf.Max(1,Mathf.CeilToInt(delta.magnitude/8));delta/=count;
            for(int i=0;i<count;i++){var next=new Vector2(from.x+delta.x,from.y);if(Walk(next))from=next;next=new Vector2(from.x,from.y+delta.y);if(Walk(next))from=next;}
            return from;
        }
        public void Receive(Vector2 position,int acknowledged,bool reset)
        {
            age=0;
            if(reset){pending.Clear();nextSequence=acknowledged+1;accumulator=0;predicted=Position=position;offset=Vector2.zero;return;}
            pending.RemoveAll(frame=>frame.seq<=acknowledged);
            var before=Position;predicted=position;
            foreach(var frame in pending)predicted=Move(predicted,new Vector2(frame.x,frame.y)*260*Step);
            offset=before-predicted;
            if(offset.sqrMagnitude<.0001f||offset.sqrMagnitude>160*160)offset=Vector2.zero;
            Position=predicted+offset;
        }
        public Vector2 Tick(Vector2 input,float delta,bool enabled)
        {
            age+=Mathf.Max(0,delta);delta=Mathf.Clamp(delta,0,.05f);
            if(!enabled){accumulator=0;return Position;}
            if(age>.35f)return Position; // Do not keep walking through an unresponsive connection.
            accumulator+=delta;input=Vector2.ClampMagnitude(input,1);
            while(accumulator+1e-7f>=Step&&pending.Count<30){accumulator=Mathf.Max(0,accumulator-Step);pending.Add(new InputFrame{seq=nextSequence++,x=input.x,y=input.y});predicted=Move(predicted,input*260*Step);}
            if(pending.Count==30)accumulator=0;
            offset*=Mathf.Exp(-delta/.1f);
            Position=predicted+offset;
            return Position;
        }
    }
}
