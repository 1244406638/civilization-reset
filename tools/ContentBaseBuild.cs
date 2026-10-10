#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using CivilizationReset.Content;
public static class ContentBaseBuild {
    public static void Run(){
        if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/"))throw new Exception("Isolated project required");
        var config=JsonUtility.FromJson<ContentRuntime.Settings>(File.ReadAllText("Assets/Resources/ContentConfig.json"));if(config==null||!config.enabled||config.trust?.keys==null||config.trust.keys.Length==0)throw new Exception("Trusted content configuration required");
        var moved=new List<string>();const string staging="Assets/ContentBuildExcluded";
        if(Directory.Exists(staging))throw new Exception("Previous build staging remains; restore assets before retrying");
        Directory.CreateDirectory(staging);AssetDatabase.Refresh();BuildReport report=null;
        try{
            foreach(string name in new[]{"UI02","UI03","UI04","UI05","UI06","UI07","PlayerAnimations","WorldArt","BossAnimations","RoomMap.json"}){
                string original="Assets/Resources/"+name;if(!Directory.Exists(original)&&!File.Exists(original))throw new Exception("Missing split resource: "+name);
                string error=AssetDatabase.MoveAsset(original,staging+"/"+name);if(error!="")throw new Exception(error);moved.Add(name);
            }
            var output=Path.GetFullPath("../desktop-content-base/CivilizationResetQA.exe");Directory.CreateDirectory(Path.GetDirectoryName(output));
            report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/DesktopEntry.unity"},locationPathName=output,target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development,extraScriptingDefines=new[]{"CR_DESKTOP_LOCAL_TEST"}});
        }finally{foreach(string name in moved){string error=AssetDatabase.MoveAsset(staging+"/"+name,"Assets/Resources/"+name);if(error!="")Debug.LogError("Restore content asset: "+error);}if(Directory.Exists(staging)&&Directory.GetFileSystemEntries(staging).Length==0)AssetDatabase.DeleteAsset(staging);AssetDatabase.Refresh();}
        int leaked=0;foreach(var packed in report.packedAssets)foreach(var item in packed.contents)if(item.sourceAssetPath.StartsWith(staging+"/",StringComparison.Ordinal))leaked++;
        if(leaked!=0)throw new Exception("Managed resources leaked into base build: "+leaked);
        Debug.Log("CONTENT BASE RESOURCE LEAKS="+leaked);
        Debug.Log("CONTENT BASE BUILD "+report.summary.result+" errors="+report.summary.totalErrors+" bytes="+report.summary.totalSize);EditorApplication.Exit(report.summary.result==BuildResult.Succeeded?0:1);
    }
}
#endif
