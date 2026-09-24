using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace CivilizationReset.Editor
{
    [InitializeOnLoad]
    public static class LoginPrefabBuilder
    {
        const string PrefabPath="Assets/Resources/UI02/LoginPage.prefab";
        const string ScenePath="Assets/Scenes/UI02_Login.scene";
        static LoginPrefabBuilder(){EditorApplication.update+=TryCreate;}
        static void TryCreate(){
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
            EditorApplication.update-=TryCreate;
            if(!File.Exists(PrefabPath))Create();
        }
        [MenuItem("文明重置/UI02/打开登录页场景")]
        public static void Open(){
            if(EditorApplication.isPlaying){Debug.LogWarning("请先停止播放。");return;}
            if(!File.Exists(PrefabPath))Create();
            if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(ScenePath);
        }
        [MenuItem("文明重置/UI02/定位登录页预制体")]
        public static void Locate(){Selection.activeObject=AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);EditorGUIUtility.PingObject(Selection.activeObject);}
        public static void Create(){
            if(File.Exists(PrefabPath))return; // Never overwrite manual edits.
            foreach(var path in Directory.GetFiles("Assets/Resources/UI02","*.png")){
                var importer=AssetImporter.GetAtPath(path.Replace('\\','/')) as TextureImporter;
                if(importer && importer.textureShape!=TextureImporterShape.Texture2D){importer.textureShape=TextureImporterShape.Texture2D;importer.npotScale=TextureImporterNPOTScale.None;importer.SaveAndReimport();}
            }
            var previous=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            GameObject page=null;
            try{
                var canvas=new GameObject("UI02 Canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
                canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
                var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
                page=new GameObject("UI02 Boot",typeof(RectTransform),typeof(BootPage),typeof(LoginPage));
                var rect=page.GetComponent<RectTransform>();rect.sizeDelta=new Vector2(1920,1080);
                page.GetComponent<BootPage>().ResourceFolder="UI02";
                page.GetComponent<BootPage>().Initialize(Resources.Load<Font>("GameUI/PrototypeChinese"),null);
                string folder="Assets/Resources/UI02/GeneratedSprites";Directory.CreateDirectory(folder);AssetDatabase.Refresh();
                // Persist generated Sprite objects before serializing Image and SpriteSwap references.
                int index=0;
                foreach(var image in page.GetComponentsInChildren<Image>(true)){
                    if(image.sprite&&!AssetDatabase.Contains(image.sprite))AssetDatabase.CreateAsset(image.sprite,folder+"/sprite_"+(index++)+".asset");
                }
                foreach(var b in page.GetComponentsInChildren<Button>(true)){
                    var state=b.spriteState;
                    foreach(var sprite in new[]{state.pressedSprite,state.disabledSprite,state.highlightedSprite})
                        if(sprite&&!AssetDatabase.Contains(sprite))AssetDatabase.CreateAsset(sprite,folder+"/sprite_"+(index++)+".asset");
                }
                page.GetComponent<BootPage>().ReleaseGeneratedSpriteOwnership();
                page.GetComponent<LoginPage>().Prepare();
                var prefab=PrefabUtility.SaveAsPrefabAsset(page,PrefabPath);
                Object.DestroyImmediate(page);page=null;
                var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,canvas.transform);
                var rt=instance.GetComponent<RectTransform>();rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=rt.offsetMax=Vector2.zero;
                BootPage.CreateUICamera();
                new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
                EditorSceneManager.SaveScene(scene,ScenePath);AssetDatabase.SaveAssets();
                Debug.Log("UI02预制体和场景已创建。菜单：文明重置/UI02/打开登录页场景。编辑Art、Text、Hit area子物体并保存即可。");
            }finally{
                if(page)Object.DestroyImmediate(page);
                EditorSceneManager.CloseScene(scene,true);
                if(previous.IsValid())UnityEngine.SceneManagement.SceneManager.SetActiveScene(previous);
            }
        }
    }
}
