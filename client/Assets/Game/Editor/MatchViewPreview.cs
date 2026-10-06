using CivilizationReset;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CivilizationReset.Editor
{
    // Separate preview scene; does not edit SampleScene or call any service.
    public sealed class MatchViewPreview : EditorWindow
    {
        private Scene scene;
        private Camera camera;
        private RenderTexture texture;
        private MatchView view;
        private Transform content;
        private int selected;
        private bool male;private int viewport;
        private string intent="未发送任何网络请求";
        [MenuItem("Civilization Reset/UI07 开发预览")]
        public static void Open(){GetWindow<MatchViewPreview>("UI07 开发预览").Show();}
        private void OnEnable()
        {
            scene=EditorSceneManager.NewPreviewScene();
            var cameraObject=new GameObject("Preview camera",typeof(Camera));SceneManager.MoveGameObjectToScene(cameraObject,scene);
            camera=cameraObject.GetComponent<Camera>();camera.scene=scene;camera.enabled=false;camera.orthographic=true;camera.orthographicSize=540;
            texture=new RenderTexture(1920,1080,24);camera.targetTexture=texture;
            var canvasObject=new GameObject("Preview canvas",typeof(RectTransform),typeof(Canvas));SceneManager.MoveGameObjectToScene(canvasObject,scene);
            var canvas=canvasObject.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;
            var rect=new GameObject("Reference",typeof(RectTransform)).GetComponent<RectTransform>();rect.SetParent(canvas.transform,false);rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);rect.sizeDelta=new Vector2(1920,1080);content=rect;
            Refresh();
        }
        private void Refresh()
        {
            view?.Dispose();view=new MatchView(content,"开发预览角色",male?"appearance_male_01":"appearance_female_01",evt=>{intent="仅记录意图："+evt;Repaint();});
            if(selected>=1 && selected<=3)view.Apply(new MatchSeats("preview-only","preview-candidate",1,selected==1?"queued":selected==2?"filling":"allocated",50,selected==1?7:9,selected==1?0:selected==2?11:41,selected!=3));
            if(selected==4)view.ShowRejected("开发预览：正式匹配服务尚未接入。");
            ResizePreview();
        }
        private void ResizePreview(){
            int[] widths={1920,640,844,390},heights={1080,360,390,844};int w=widths[viewport],h=heights[viewport];
            camera.targetTexture=null;texture.Release();DestroyImmediate(texture);texture=new RenderTexture(w,h,24);camera.targetTexture=texture;camera.orthographicSize=h/2f;
            ((RectTransform)content).sizeDelta=new Vector2(w,h);view.SetViewport(viewport!=0,viewport==2?w-80:w,h,new Vector2(viewport==2?40:0,0));
        }
        private void OnGUI()
        {
            EditorGUILayout.HelpBox("开发视图预览 · 所有人数为测试数据 · 未连接匹配服务",MessageType.Info);
            EditorGUI.BeginChangeCheck();selected=GUILayout.Toolbar(selected,new[]{"待确认","排队","补位","锁定","未开放"});male=EditorGUILayout.Toggle("男角色",male);if(EditorGUI.EndChangeCheck())Refresh();
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("帮助"))view.Handle("HelpRequested");
            if(GUILayout.Button("取消确认"))view.Handle("CancelRequested");
            if(GUILayout.Button("确认取消意图"))view.Handle("CancelConfirmed");
            if(GUILayout.Button("关闭帮助/确认"))view.Handle("ModalClosed");
            GUILayout.EndHorizontal();GUILayout.Label(intent);
            int nextViewport=EditorGUILayout.Popup("预览尺寸",viewport,new[]{"1920 × 1080","640 × 360","844 × 390 安全区","390 × 844"});if(nextViewport!=viewport){viewport=nextViewport;ResizePreview();}
            Canvas.ForceUpdateCanvases();camera.Render();
            var rect=GUILayoutUtility.GetRect(position.width,Mathf.Max(100,position.height-145));GUI.DrawTexture(rect,texture,ScaleMode.ScaleToFit);
        }
        private void OnDisable()
        {
            view?.Dispose();view=null;
            if(camera)camera.targetTexture=null;
            if(texture){texture.Release();DestroyImmediate(texture);}
            if(scene.IsValid())EditorSceneManager.ClosePreviewScene(scene);
        }
    }
}
