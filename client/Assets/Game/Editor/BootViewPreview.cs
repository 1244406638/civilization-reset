using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CivilizationReset.Editor
{
    // Synthetic snapshots only. Never updates the open scene or contacts a service.
    public sealed class BootViewPreview : EditorWindow
    {
        private Scene scene;
        private Camera camera;
        private RenderTexture texture;
        private BootStatusPage view;
        private RectTransform content;
        private BootStatusPage.Stage stage;
        private int size;
        private bool unknown,pending,reduceMotion;private double lastTick;
        private string intent="未发送网络请求";
        [MenuItem("Civilization Reset/UI01 开发预览")]
        public static void Open(){GetWindow<BootViewPreview>("UI01 开发预览").Show();}
        private void OnEnable(){
            scene=EditorSceneManager.NewPreviewScene();
            var co=new GameObject("Preview camera",typeof(Camera));SceneManager.MoveGameObjectToScene(co,scene);
            camera=co.GetComponent<Camera>();camera.scene=scene;camera.enabled=false;camera.orthographic=true;
            var canvasObject=new GameObject("Canvas",typeof(RectTransform),typeof(Canvas));SceneManager.MoveGameObjectToScene(canvasObject,scene);
            var canvas=canvasObject.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;
            var go=new GameObject("Boot preview",typeof(RectTransform),typeof(BootPage),typeof(BootStatusPage));
            content=go.GetComponent<RectTransform>();content.SetParent(canvas.transform,false);content.anchorMin=Vector2.zero;content.anchorMax=Vector2.one;content.offsetMin=content.offsetMax=Vector2.zero;
            go.GetComponent<BootPage>().Initialize(Resources.Load<Font>("GameUI/PrototypeChinese"),null);
            view=go.GetComponent<BootStatusPage>();view.Requested=e=>{intent="仅记录意图："+e;Repaint();};
            Resize();Apply();
        }
        private void Resize(){
            int[] w={1920,640,390},h={1080,360,844};
            camera.targetTexture=null;if(texture){texture.Release();DestroyImmediate(texture);}
            texture=new RenderTexture(w[size],h[size],24);camera.targetTexture=texture;camera.orthographicSize=h[size]/2f;
        }
        private void Apply(){view.Apply(new BootStatusPage.Snapshot{State=stage,CanEnter=true,RequestPending=pending,Version="开发预览",Downloaded=61236838,Total=unknown?(ulong?)null:83886080,MaintenanceMessage="开发预览：维护说明测试，不代表真实维护。"});}
        private void OnGUI(){
            if(!view)return;
            EditorGUILayout.HelpBox("UI01 八状态预览 · 测试进度 · 不连接更新服务",MessageType.Info);
            EditorGUI.BeginChangeCheck();stage=(BootStatusPage.Stage)EditorGUILayout.EnumPopup("状态",stage);unknown=EditorGUILayout.Toggle("下载总量未知",unknown);pending=EditorGUILayout.Toggle("请求等待中",pending);if(EditorGUI.EndChangeCheck())Apply();
            int next=EditorGUILayout.Popup("尺寸",size,new[]{"1920×1080","640×360","390×844"});if(next!=size){size=next;Resize();}
            reduceMotion=EditorGUILayout.Toggle("减少动态",reduceMotion);view.ReduceMotion=reduceMotion;
            GUILayout.BeginHorizontal();if(GUILayout.Button("主操作"))view.Handle("Primary");if(GUILayout.Button("帮助"))view.Handle("Help");if(GUILayout.Button("重置状态")){view.transform.Find("Boot state view/Panel/Close help").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();Apply();}GUILayout.EndHorizontal();
            GUILayout.Label(intent);Canvas.ForceUpdateCanvases();view.GetComponent<BootPage>().RefreshLayout();view.LayoutForSize(size!=0,texture.width,texture.height,Vector2.zero,1);view.TickPreview((float)EditorApplication.timeSinceStartup);double now=EditorApplication.timeSinceStartup;view.TickMotion(lastTick==0?0:(float)(now-lastTick));lastTick=now;camera.Render();
            GUI.DrawTexture(GUILayoutUtility.GetRect(position.width,Mathf.Max(100,position.height-210)),texture,ScaleMode.ScaleToFit);
        }
        private void Update(){Repaint();}
        private void OnDisable(){if(camera)camera.targetTexture=null;if(texture){texture.Release();DestroyImmediate(texture);}if(scene.IsValid())EditorSceneManager.ClosePreviewScene(scene);}
    }
}
