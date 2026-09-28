using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CivilizationReset.Editor
{
    // Read-only: never removes components or saves user scenes/prefabs.
    [InitializeOnLoad]
    public static class MissingScriptAudit
    {
        static MissingScriptAudit(){EditorApplication.delayCall+=Run;}
        [MenuItem("文明重置/诊断/检查丢失脚本（只读）")]
        public static void Run()
        {
            if(EditorApplication.isCompiling){EditorApplication.delayCall+=Run;return;}
            var lines=new List<string>();var seen=new HashSet<int>();int count=0;
            foreach(var go in Resources.FindObjectsOfTypeAll<GameObject>())Inspect(go,lines,seen,ref count);
            foreach(var id in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Resources"})){
                var root=AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(id));
                if(root)foreach(var t in root.GetComponentsInChildren<Transform>(true))Inspect(t.gameObject,lines,seen,ref count);
            }
            lines.Insert(0,"Missing components: "+count+"; read-only audit; play mode: "+EditorApplication.isPlaying);
            var folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../..",".artifacts"));Directory.CreateDirectory(folder);
            File.WriteAllLines(Path.Combine(folder,"missing-script-audit.txt"),lines);
            Debug.Log("丢失脚本只读检查："+count+" 个；报告："+Path.Combine(folder,"missing-script-audit.txt"));
        }
        private static void Inspect(GameObject go,List<string> lines,HashSet<int> seen,ref int count)
        {
            if(!seen.Add(go.GetInstanceID()))return;
            int missing=GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);if(missing==0)return;
            string hierarchy=go.name;for(var p=go.transform.parent;p;p=p.parent)hierarchy=p.name+"/"+hierarchy;
            lines.Add("count="+missing+" object="+hierarchy+" asset="+AssetDatabase.GetAssetPath(go)+" scene="+go.scene.path);count+=missing;
        }
    }
}
