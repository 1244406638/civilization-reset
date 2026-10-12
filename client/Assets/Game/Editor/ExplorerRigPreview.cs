#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using CivilizationReset;
public sealed class ExplorerRigPreview : EditorWindow {
 PreviewRenderUtility preview;ExplorerRig rig;int action;bool paused,stone;float time;double last;
 [MenuItem("Civilization Reset/角色骨骼开发预览")]
 public static void Open(){GetWindow<ExplorerRigPreview>("骨骼开发预览");}
 void OnEnable(){preview=new PreviewRenderUtility();var go=new GameObject("Rig preview");rig=go.AddComponent<ExplorerRig>();rig.Build();preview.AddSingleGO(go);preview.camera.orthographic=true;preview.camera.orthographicSize=1.05f;preview.camera.transform.position=new Vector3(0,.8f,-10);preview.camera.clearFlags=CameraClearFlags.SolidColor;preview.camera.backgroundColor=new Color(.08f,.15f,.22f);last=EditorApplication.timeSinceStartup;EditorApplication.update+=Tick;}
 void Tick(){double now=EditorApplication.timeSinceStartup;if(!paused&&!stone)time+=(float)(now-last);last=now;Repaint();}
 void OnGUI(){EditorGUILayout.HelpBox("正面分件骨架开发资产；尚未替换正式玩家。侧背面、蒙皮与动作穿插待验收。",MessageType.Info);int next=EditorGUILayout.Popup("动作",action,ExplorerRig.Actions);if(next!=action){action=next;time=0;}paused=EditorGUILayout.Toggle("暂停",paused);stone=EditorGUILayout.Toggle("石化定格",stone);if(GUILayout.Button("重播"))time=0;var area=GUILayoutUtility.GetRect(300,300,GUILayout.ExpandWidth(true),GUILayout.ExpandHeight(true));if(Event.current.type!=EventType.Repaint||preview==null)return;rig.Pose(ExplorerRig.Actions[action],action==0||action==1||action==4?time:Mathf.Repeat(time,1.5f),stone,paused);preview.BeginPreview(area,GUIStyle.none);preview.camera.Render();GUI.DrawTexture(area,preview.EndPreview(),ScaleMode.StretchToFill);}
 void OnDisable(){EditorApplication.update-=Tick;if(preview!=null)preview.Cleanup();preview=null;}
}
#endif
