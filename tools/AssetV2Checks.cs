using System;
using System.IO;
using CivilizationReset;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class AssetV2Checks {
 public static void Run(){if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/"))throw new Exception("Isolated only");int n=0;Action<bool,string> check=(ok,msg)=>{if(!ok)throw new Exception(msg);n++;};
  foreach(var name in new[]{"gallery","exploration","pickup","confirm","warning","hit","victory"}){var clip=Resources.Load<AudioClip>("OriginalAudio/"+name);check(clip&&clip.samples>0&&clip.channels==1,"audio imported "+name);}
  var audio=new GameObject("volume check");var source=audio.AddComponent<AudioSource>();source.volume=.4f;var channel=audio.AddComponent<SettingsAudioChannel>();
  // Awake is not invoked on edit-mode components; exercise it explicitly.
  typeof(SettingsAudioChannel).GetMethod("Awake",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(channel,null);channel.music=true;SettingsRuntime.Apply("music_volume",.25f);check(Mathf.Abs(source.volume-.1f)<.001f,"music gain immediate");channel.music=false;SettingsRuntime.Apply("effects_volume",0f);check(source.volume==0,"effects mute");SettingsRuntime.Reset();UnityEngine.Object.DestroyImmediate(audio);
  var floor=Resources.Load<Texture2D>("WorldArt/M001-floor-v2");check(floor&&floor.width==1254,"floor imported");
  var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);var go=new GameObject("Bound explorer");UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,scene);var rig=go.AddComponent<ExplorerRig>();check(rig.Build(),"bind succeeds");check(rig.Bones.Count==19,"standard bone hierarchy");check(go.GetComponentsInChildren<SpriteRenderer>().Length==14,"fourteen bound art pieces");check(go.GetComponentsInChildren<Collider>().Length==0,"no gameplay collider");
  rig.Pose("run",.2f);var rotation=rig.Bones["thigh_l"].localRotation;rig.Pose("run",.4f,true);check(rig.Bones["thigh_l"].localRotation==rotation,"stone holds bones");rig.Pose("idle",0,false,true);check(rig.Bones["thigh_l"].localRotation==rotation,"pause holds bones");rig.Pose("idle",0);check(rig.Bones["thigh_l"].localRotation==Quaternion.identity,"resume resets pose");
  var cameraGo=new GameObject("Capture");UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cameraGo,scene);var camera=cameraGo.AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=1.05f;camera.transform.position=new Vector3(0,.8f,-10);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.08f,.15f,.22f);var target=new RenderTexture(512,512,24);camera.targetTexture=target;
  string output=Path.GetFullPath(Path.Combine(Application.dataPath,"../../asset-v2"));Directory.CreateDirectory(output);
  foreach(var action in ExplorerRig.Actions){rig.Pose(action,.5f);camera.Render();var previous=RenderTexture.active;RenderTexture.active=target;var pixels=new Texture2D(512,512,TextureFormat.RGB24,false);pixels.ReadPixels(new Rect(0,0,512,512),0,0);pixels.Apply();var colors=pixels.GetPixels32();int nonBackground=0;var corner=colors[0];foreach(var pixel in colors)if(Math.Abs(pixel.r-corner.r)+Math.Abs(pixel.g-corner.g)+Math.Abs(pixel.b-corner.b)>40)nonBackground++;check(nonBackground>2000,"visible pose "+action);File.WriteAllBytes(Path.Combine(output,action+".png"),pixels.EncodeToPNG());RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(pixels);check(rig.Bones["root"].localScale==Vector3.one,"scale preserved "+action);}
  camera.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(go);UnityEngine.Object.DestroyImmediate(cameraGo);Debug.Log("ASSET V2 PASS: "+n+" assertions; 8 rendered poses");
 }
}
