#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using CivilizationReset;
using WeChatWASM;

// Compile/link validation only. This does not approve production configuration.
public static class WechatDevelopmentBuild
{
    public static void Run()
    {
        string project = Path.GetFullPath(Application.dataPath).Replace('\\', '/');
        if (!project.Contains("/.artifacts/") || !project.EndsWith("/Assets", StringComparison.Ordinal))
            throw new InvalidOperationException("Use an isolated artifacts project");
        string output = Path.GetFullPath("../wechat-build-check");
        if (Directory.Exists(output)) throw new InvalidOperationException("Archive previous build output first");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var canvas = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        var page = new GameObject("Boot", typeof(RectTransform), typeof(BootPage));
        page.transform.SetParent(canvas.transform, false);
        var rect = page.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        const string scenePath = "Assets/WechatBuildEntry.unity";
        EditorSceneManager.SaveScene(scene, scenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.WeixinMiniGame, ScriptingImplementation.IL2CPP);
        var config = WXConvertCore.config;
        config.ProjectConf.Appid = "wx47dcd72fcf55cbe9";
        config.ProjectConf.relativeDST = output;
        config.ProjectConf.DST = output;
        config.ProjectConf.CDN = "https://res.likebing.asia";
        config.CompileOptions.DevelopBuild = true;
        config.CompileOptions.ScriptOnly = false;
        config.CompileOptions.AutoProfile = false;
        EditorUtility.SetDirty(config);
        AssetDatabase.SaveAssets();
        var result = WXConvertCore.DoExport();
        if (result != WXConvertCore.WXExportError.SUCCEED)
            throw new InvalidOperationException("WeChat SDK export failed: " + result);
        Validate();
        Debug.Log("WECHAT FULL BUILD PASS; not uploaded, not a device or production acceptance");
    }

    public static void Validate()
    {
        if (!Path.GetFullPath(Application.dataPath).Replace('\\', '/').Contains("/.artifacts/"))
            throw new InvalidOperationException("Use an isolated artifacts project");
        string output = Path.GetFullPath("../wechat-build-check");
        if (!File.Exists(Path.Combine(output, "minigame", "game.js")))
            throw new InvalidOperationException("SDK did not produce game.js");
        string framework = File.ReadAllText(Path.Combine(output, "minigame", "webgl.wasm.framework.unityweb.js"));
        foreach (string symbol in new[] { "CR_WechatLogin", "CR_RoomOpen", "CR_RoomSend", "CR_RoomClose" })
            if (!framework.Contains("function _" + symbol + "("))
                throw new InvalidOperationException("Platform bridge missing from linked framework: " + symbol);
        Debug.Log("WECHAT LINKED BRIDGES PASS; four native entry points present");
    }
}
#endif
