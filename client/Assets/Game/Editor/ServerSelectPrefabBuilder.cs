using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace CivilizationReset.Editor
{
    [InitializeOnLoad]
    public static class ServerSelectPrefabBuilder
    {
        const string PrefabPath="Assets/Resources/UI03/ServerSelectPage.prefab";
        const string ScenePath="Assets/Scenes/UI03_ServerSelect.scene";
        static ServerSelectPrefabBuilder(){EditorApplication.update+=TryCreate;}
        static void TryCreate(){
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
            EditorApplication.update-=TryCreate;
            if(!File.Exists(PrefabPath))Create();
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if(asset && !System.Array.Exists(AssetDatabase.GetLabels(asset),x=>x=="ui03-typography-v1") && Resources.Load<Font>("GameUI/PrototypeChineseBold") && Resources.Load<Font>("GameUI/PrototypeChineseHeavy")){
                var edit=PrefabUtility.LoadPrefabContents(PrefabPath);
                try{ServerTypography.Apply(edit.transform);PrefabUtility.SaveAsPrefabAsset(edit,PrefabPath);}
                finally{PrefabUtility.UnloadPrefabContents(edit);}
                var labels=new System.Collections.Generic.List<string>(AssetDatabase.GetLabels(asset));labels.Add("ui03-typography-v1");AssetDatabase.SetLabels(asset,labels.ToArray());
            }
        }
        [MenuItem("文明重置/UI03/打开选服页场景")]
        public static void Open(){
            if(EditorApplication.isPlaying){Debug.LogWarning("请先停止播放。");return;}
            if(!File.Exists(PrefabPath))Create();
            if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(ScenePath);
        }
        [MenuItem("文明重置/UI03/定位选服页预制体")]
        public static void Locate(){Selection.activeObject=AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);EditorGUIUtility.PingObject(Selection.activeObject);}
        public static void Create(){
            if(File.Exists(PrefabPath))return; // Never overwrite manual edits.
            foreach(var path in Directory.GetFiles("Assets/Resources/UI03","*.png")){
                var importer=AssetImporter.GetAtPath(path.Replace('\\','/')) as TextureImporter;
                if(importer && importer.textureShape!=TextureImporterShape.Texture2D){importer.textureShape=TextureImporterShape.Texture2D;importer.npotScale=TextureImporterNPOTScale.None;importer.SaveAndReimport();}
            }
            var previous=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            GameObject page=null;
            try{
                var canvas=new GameObject("UI03 Canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
                canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
                var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
                page=new GameObject("UI03 Boot",typeof(RectTransform),typeof(BootPage),typeof(ServerSelectPage));
                var rect=page.GetComponent<RectTransform>();rect.sizeDelta=new Vector2(1920,1080);
                page.GetComponent<BootPage>().ResourceFolder="UI03";
                page.GetComponent<BootPage>().Initialize(Resources.Load<Font>("GameUI/PrototypeChinese"),null);
                string folder="Assets/Resources/UI03/GeneratedSprites";Directory.CreateDirectory(folder);AssetDatabase.Refresh();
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
                page.GetComponent<ServerSelectPage>().Prepare();
                var prefab=PrefabUtility.SaveAsPrefabAsset(page,PrefabPath);
                Object.DestroyImmediate(page);page=null;
                var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,canvas.transform);
                var rt=instance.GetComponent<RectTransform>();rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=rt.offsetMax=Vector2.zero;
                BootPage.CreateUICamera();
                new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
                EditorSceneManager.SaveScene(scene,ScenePath);AssetDatabase.SaveAssets();
                Debug.Log("UI03预制体和场景已创建。菜单：文明重置/UI03/打开选服页场景。编辑Art、Text、Hit area子物体并保存即可。");
            }finally{
                if(page)Object.DestroyImmediate(page);
                EditorSceneManager.CloseScene(scene,true);
                if(previous.IsValid())UnityEngine.SceneManagement.SceneManager.SetActiveScene(previous);
            }
        }
    }
}
