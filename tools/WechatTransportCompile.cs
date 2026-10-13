using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Player;
using UnityEngine;
public static class WechatTransportCompile {
 public static void Run(){
  if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/ui05-visual-check/"))throw new Exception("Isolated QA required");
  var selected=BuildTarget.WebGL;
  foreach(BuildTarget target in Enum.GetValues(typeof(BuildTarget)))if(target.ToString().Contains("Mini")||target==BuildTarget.WebGL){bool supported=BuildPipeline.IsBuildTargetSupported(BuildPipeline.GetBuildTargetGroup(target),target);Debug.Log("PLATFORM TARGET "+target+" supported="+supported);if(supported&&target.ToString().Contains("Mini"))selected=target;}
  var output=Path.GetFullPath("../wechat-managed-compile");Directory.CreateDirectory(output);
  var result=PlayerBuildInterface.CompilePlayerScripts(new ScriptCompilationSettings{target=selected,group=BuildPipeline.GetBuildTargetGroup(selected)},output);
  int count=0;if(result.assemblies!=null)foreach(var assembly in result.assemblies)count++;
  if(count==0)throw new Exception("No player assemblies");
  Debug.Log("WECHAT MANAGED COMPILE PASS assemblies="+count+"; not a platform build or device test");
 }
}
