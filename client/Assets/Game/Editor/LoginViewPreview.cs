using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CivilizationReset.Editor
{
    // Synthetic snapshots only. Never updates the open scene or contacts a service.
    public sealed class LoginViewPreview : EditorWindow
    {
        private Scene scene;
        private Camera camera;
        private RenderTexture texture;
        private LoginPage view;
        private RectTransform content;
        private int stage;
        private int size;

        private string intent="未发送网络请求";
        [MenuItem("Civilization Reset/UI02 开发预览")]
        public static void Open(){GetWindow<LoginViewPreview>("UI02 开发预览").Show();}
        private void OnEnable(){
            scene=EditorSceneManager.NewPreviewScene();
            var co=new GameObject("Preview camera",typeof(Camera));SceneManager.MoveGameObjectToScene(co,scene);
            camera=co.GetComponent<Camera>();camera.scene=scene;camera.enabled=false;camera.orthographic=true;
            var canvasObject=new GameObject("Canvas",typeof(RectTransform),typeof(Canvas));SceneManager.MoveGameObjectToScene(canvasObject,scene);
            var canvas=canvasObject.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;
            var go=new GameObject("Boot preview",typeof(RectTransform),typeof(BootPage),typeof(LoginPage));
            content=go.GetComponent<RectTransform>();content.SetParent(canvas.transform,false);content.anchorMin=Vector2.zero;content.anchorMax=Vector2.one;content.offsetMin=content.offsetMax=Vector2.zero;
            go.GetComponent<BootPage>().ResourceFolder="UI02";go.GetComponent<BootPage>().Initialize(Resources.Load<Font>("GameUI/PrototypeChinese"),null);
            view=go.GetComponent<LoginPage>();view.PreviewAction=e=>{intent="仅记录意图："+e;Repaint();};
            Resize();Apply();
        }
        private void Resize(){
            int[] w={1920,640,390},h={1080,360,844};
            camera.targetTexture=null;if(texture){texture.Release();DestroyImmediate(texture);}
            texture=new RenderTexture(w[size],h[size],24);camera.targetTexture=texture;camera.orthographicSize=h[size]/2f;
        }
        private void Apply(){
            view.Handle("PolicyBack");view.SetWaiting(false);view.SetConsentDisplay(stage==1||stage==3||stage==7);view.TestHint("开发预览 · 不代表正式协议或认证");
            if(stage==1)view.TestHint("预览：已勾选测试协议");
            if(stage==2)view.RequireConsent();
            if(stage==3)view.SetWaiting(true);
            if(stage==4)view.ShowFailure("NETWORK");
            if(stage==5||stage==6)view.TestPolicy(stage==5?"测试用户协议":"测试隐私说明",string.Concat(System.Linq.Enumerable.Repeat("仅供排版测试，不是正式协议。\n",60)),"preview-v1");
            if(stage==7)view.SetWaiting(true,success:true);
            if(stage==8||stage==9)view.ShowPolicyStatus("测试用户协议",stage==8);
        }
        private void OnGUI(){
            if(!view)return;
            EditorGUILayout.HelpBox("UI02 十状态预览 · 测试协议 · 不连接认证服务",MessageType.Info);
            EditorGUI.BeginChangeCheck();stage=EditorGUILayout.Popup("状态",stage,new[]{"未勾选","已勾选（测试）","需要同意","登录中","登录失败","用户协议","隐私说明","成功（测试）","协议加载","协议失败"});if(EditorGUI.EndChangeCheck())Apply();
            int next=EditorGUILayout.Popup("尺寸",size,new[]{"1920×1080","640×360","390×844"});if(next!=size){size=next;Resize();}

            GUILayout.BeginHorizontal();if(GUILayout.Button("主操作"))view.Handle("LoginButton");if(GUILayout.Button("协议意图"))view.Handle("TermsLink");if(GUILayout.Button("重置状态")){view.Handle("PolicyBack");Apply();}GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();if(GUILayout.Button("返回登录"))view.Handle("PolicyBack");if(GUILayout.Button("重试意图"))view.Handle("PolicyRetry");GUILayout.EndHorizontal();
            GUILayout.Label(intent);Canvas.ForceUpdateCanvases();view.GetComponent<BootPage>().RefreshLayout();view.LayoutForSize(size!=0,texture.width,texture.height,Vector2.zero,1);view.TickActivity((float)EditorApplication.timeSinceStartup);camera.Render();
            GUI.DrawTexture(GUILayoutUtility.GetRect(position.width,Mathf.Max(100,position.height-210)),texture,ScaleMode.ScaleToFit);
        }
        private void Update(){Repaint();}
        private void OnDisable(){if(camera)camera.targetTexture=null;if(texture){texture.Release();DestroyImmediate(texture);}if(scene.IsValid())EditorSceneManager.ClosePreviewScene(scene);}
    }
}
