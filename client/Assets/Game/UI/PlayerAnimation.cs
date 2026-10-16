using System;
using System.Collections.Generic;
using UnityEngine;
namespace CivilizationReset {
    // Presentation only; no local authority, hidden-player inference or extrapolation.
    public sealed class PlayerAnimation {
        sealed class Track {public Vector2 position;public float received,release,lastMove,walkStarted;public int epoch,frame;public bool initialized,attack,stone,moving,alive=true,hidden,interact;}
        readonly Dictionary<string,Track> tracks=new Dictionary<string,Track>();
        readonly Dictionary<string,int> held=new Dictionary<string,int>();
        readonly Func<float> clock;readonly BossAnimation atlas;bool active=true;
        public PlayerAnimation(Func<float> time){clock=time;atlas=new BossAnimation(time);}
        public void SetActive(bool value){if(active&&!value){held.Clear();foreach(var id in tracks.Keys)held[id]=Sample(id);}if(value)held.Clear();active=value;}
        public void Receive(RoomMapView.Motion motion,RoomGameplay.State game){
            var seen=new HashSet<string>();float now=clock();
            if(motion?.self!=null&&game?.self!=null){var actors=new List<RoomMapView.Actor>(motion.visible??new RoomMapView.Actor[0]);actors.Add(motion.self);
                foreach(var a in actors){if(a==null||string.IsNullOrEmpty(a.actor_id))continue;
                    bool own=a.actor_id==motion.self.actor_id;var v=Array.Find(game.visible??new RoomGameplay.Visible[0],p=>p.actor_id==a.actor_id);if(!own&&v==null)continue;
                    seen.Add(a.actor_id);Track t;if(!tracks.TryGetValue(a.actor_id,out t)){t=new Track();tracks[a.actor_id]=t;}
                    bool stone=own?game.self.stone_remaining_ms>0:v.stone,alive=own?game.self.alive:v.alive,attack=own?game.self.pending_attack:v.pending_attack;
                    if(stone&&!t.stone)t.frame=Sample(a.actor_id);
                    bool fresh=t.initialized&&now-t.received<=.35f;
                    if(fresh&&t.attack&&!attack&&alive&&!stone&&!game.frozen&&t.epoch==game.self.role_epoch)t.release=now+.18f;
                    if(!alive||stone||game.frozen||t.epoch!=game.self.role_epoch)t.release=0;
                    bool moved=fresh&&Vector2.Distance(t.position,new Vector2(a.x,a.y))>2f;
                    if(moved){if(!t.moving||now-t.lastMove>.15f)t.walkStarted=now;t.lastMove=now;t.moving=true;}
                    else if(!fresh||now-t.lastMove>.15f)t.moving=false;
                    if(!alive||stone||attack||game.frozen)t.moving=false;
                    t.position=new Vector2(a.x,a.y);t.received=now;t.initialized=true;t.epoch=game.self.role_epoch;
                    t.stone=stone;t.alive=alive;t.attack=attack;t.hidden=own&&(game.self.hide_state=="hidden"||game.self.hide_state=="entering");t.interact=own&&game.self.interaction_remaining_ms>0;
                }}
            foreach(var id in new List<string>(tracks.Keys))if(!seen.Contains(id)){tracks.Remove(id);held.Remove(id);}
        }
        public int Sample(string id){Track t;if(!tracks.TryGetValue(id,out t))return 0;int frozen;if(!active&&held.TryGetValue(id,out frozen))return frozen;
            if(!t.alive)return 7;if(t.stone)return t.frame;if(t.hidden)return 6;if(t.attack)return 3;if(t.interact)return 5;
            if(clock()-t.received>.25f)return 0;if(clock()<t.release)return 4;
            return t.moving&&clock()-t.lastMove<=.15f?WalkFrame(clock()-t.walkStarted):0;
        }
        // The neutral contact pose joins both existing strides; phase belongs to
        // the current walk, rather than the application's global clock.
        public static int WalkFrame(float elapsed){int phase=(int)(Mathf.Max(0,elapsed)*8)%4;return phase==0?1:phase==2?2:0;}
        readonly CosmeticArt cosmetics=new CosmeticArt();
        public bool Draw(string id,string appearance,Vector2 feet,float height,bool left,Color tint,string outfit=null){
            var key=appearance=="sprite_male"?"M001":appearance=="sprite_female"?"F001":null;if(key==null||atlas.Load(key)==null)return false;
            var old=GUI.color;GUI.color=tint;Track track;bool stone=tracks.TryGetValue(id,out track)&&track.stone;int frame=Sample(id);if(CosmeticArt.Known(outfit))cosmetics.Draw(outfit,key=="M001",frame,left,feet,height,stone);else atlas.DrawFrame(key,frame,left,feet,height,stone);GUI.color=old;return true;
        }
    }
}
