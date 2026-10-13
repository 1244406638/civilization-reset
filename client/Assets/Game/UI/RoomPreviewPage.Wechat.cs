using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using UnityEngine;
namespace CivilizationReset {
    public sealed partial class RoomPreviewPage {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void CR_RoomOpen(string target,int generation,string url,string grant);
        [DllImport("__Internal")] static extern void CR_RoomSend(int generation,string text);
        [DllImport("__Internal")] static extern void CR_RoomClose();
        [Serializable] sealed class PlatformRoomEvent {public int generation;public string text;}
        void OpenWechatSocket(string url,string grant){gameObject.name="RoomTransport-"+Guid.NewGuid().ToString("N");CR_RoomOpen(gameObject.name,socketGeneration,url,grant);}
        public void OnWechatRoomEvent(string json){try{var value=JsonUtility.FromJson<PlatformRoomEvent>(json);if(value!=null&&value.generation==socketGeneration&&value.text!=null&&value.text.Length<=65536)incoming.Enqueue(new Incoming{generation=value.generation,text=value.text});}catch{}}
        public void OnWechatRoomSent(string generation){if(generation==socketGeneration.ToString())sending=false;}
        Task SendMove(Vector2 direction,int generation){return SendAction(JsonUtility.ToJson(new MoveInput{seq=++inputSeq,x=direction.x,y=direction.y}),generation);}
        Task SendAction(string command,int generation){sending=true;CR_RoomSend(generation,command);return Task.CompletedTask;}
#endif
    }
}
