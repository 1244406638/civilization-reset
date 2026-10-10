#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using CivilizationReset.Content;

// Run in an isolated project. Signing material stays outside both the repository and release.
public static class ContentReleaseBuild
{
    [Serializable] public sealed class Optional {public string resource_id,group,file;public string[] asset_paths;}
    [Serializable] public sealed class Config {public string output,cdn_origin,manifest_version,content_version,key_id,private_key_file;public int min_client_build=1;public Optional[] optional;}
    public static void Run(){
        var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-contentReleaseConfig");if(at<0||at+1>=args.Length)throw new Exception("-contentReleaseConfig required");
        var config=JsonUtility.FromJson<Config>(File.ReadAllText(args[at+1]));
        using(var rsa=new RSACryptoServiceProvider(2048)){rsa.PersistKeyInCsp=false;rsa.FromXmlString(File.ReadAllText(config.private_key_file));Build(config,rsa);}
        EditorApplication.Exit(0);
    }
    public static ContentManifest Build(Config config,RSA signer){
        if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/"))throw new Exception("Isolated project required");
        if(!ManifestRules.Id(config.manifest_version)||!ManifestRules.Id(config.content_version)||!ManifestRules.Id(config.key_id)||config.min_client_build<1||signer.KeySize<2048)throw new Exception("Invalid release configuration");
        Uri origin;if(!Uri.TryCreate(config.cdn_origin,UriKind.Absolute,out origin)||origin.Scheme!="https"||origin.UserInfo!=""||origin.Query!=""||origin.Fragment!=""||origin.AbsolutePath!="/")throw new Exception("Trusted HTTPS origin required");
        string output=Path.GetFullPath(config.output);if(Directory.Exists(output))throw new IOException("Release directory exists; versions are immutable");Directory.CreateDirectory(output);
        var grouped=new Dictionary<string,List<string>>{{"entry_bundle",new List<string>()},{"lobby_bundle",new List<string>()},{"map_m001_bundle",new List<string>()}};
        foreach(var asset in AssetDatabase.GetAllAssetPaths()){
            if(!asset.StartsWith("Assets/Resources/",StringComparison.Ordinal)||Directory.Exists(asset)||asset.EndsWith(".cs"))continue;
            string key=asset.Substring("Assets/Resources/".Length);
            if(key.StartsWith("UI02/")||key.StartsWith("UI03/")||key.StartsWith("UI04/"))grouped["entry_bundle"].Add(asset);
            else if(key.StartsWith("UI05/")||key.StartsWith("UI06/")||key.StartsWith("UI07/")||key.StartsWith("PlayerAnimations/"))grouped["lobby_bundle"].Add(asset);
            else if(key.StartsWith("WorldArt/")||key.StartsWith("BossAnimations/")||key=="RoomMap.json")grouped["map_m001_bundle"].Add(asset);
        }
        if(grouped.Any(x=>x.Value.Count==0))throw new Exception("Missing release group");
        var optional=new Dictionary<string,Optional>();foreach(var item in config.optional??new Optional[0]){
            if(item==null||!ManifestRules.Id(item.resource_id)||grouped.ContainsKey(item.resource_id)||optional.ContainsKey(item.resource_id))throw new Exception("Invalid optional ID");optional.Add(item.resource_id,item);
            if(item.asset_paths!=null&&item.asset_paths.Length>0){if(!string.IsNullOrEmpty(item.file)||item.asset_paths.Any(p=>!p.StartsWith("Assets/Resources/",StringComparison.Ordinal)||!File.Exists(p)||p.EndsWith(".cs")))throw new Exception("Invalid optional asset");foreach(var group in grouped.Values)group.RemoveAll(p=>item.asset_paths.Contains(p));grouped.Add(item.resource_id,item.asset_paths.ToList());}
            else {if(string.IsNullOrEmpty(item.file)||!(item.file.EndsWith(".mp4",StringComparison.OrdinalIgnoreCase)||item.file.EndsWith(".webm",StringComparison.OrdinalIgnoreCase)))throw new Exception("Optional raw resources must be video files");File.Copy(item.file,Path.Combine(output,item.resource_id));}
        }
        var builds=grouped.Select(x=>new AssetBundleBuild{assetBundleName=x.Key,assetNames=x.Value.OrderBy(v=>v,StringComparer.Ordinal).ToArray()}).ToArray();
        var built=BuildPipeline.BuildAssetBundles(output,builds,BuildAssetBundleOptions.ChunkBasedCompression|BuildAssetBundleOptions.StrictMode,EditorUserBuildSettings.activeBuildTarget);
        if(!built)throw new Exception("AssetBundle build failed");
        var resources=new List<ContentResource>();
        foreach(string id in grouped.Keys.Concat(optional.Keys).Distinct()){string path=Path.Combine(output,id);bool extra=optional.ContainsKey(id);resources.Add(new ContentResource{resource_id=id,group=extra?optional[id].group:id=="entry_bundle"?"entry":id=="lobby_bundle"?"lobby":"map:M001",url=config.cdn_origin.TrimEnd('/')+"/"+config.manifest_version+"/"+id,size_bytes=new FileInfo(path).Length,sha256=ContentCache.Digest(File.ReadAllBytes(path)),dependencies=!grouped.ContainsKey(id)?new string[0]:id=="map_m001_bundle"?built.GetAllDependencies(id).Concat(new[]{"lobby_bundle"}).Distinct().ToArray():id=="lobby_bundle"?built.GetAllDependencies(id).Concat(new[]{"entry_bundle"}).Distinct().ToArray():built.GetAllDependencies(id),required=!extra});}
        var manifest=new ContentManifest{manifest_version=config.manifest_version,content_version=config.content_version,rules_version="fd1-baseline-1",protocol_version="local-test-v0",min_client_build=config.min_client_build,resources=resources.ToArray(),signature=new ContentSignature{algorithm="RSA-SHA256-PKCS1",key_id=config.key_id,value="pending"}};
        ManifestRules.Validate(manifest);manifest.signature.value=Convert.ToBase64String(signer.SignData(ManifestRules.Canonical(manifest),HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1));
        File.WriteAllText(Path.Combine(output,config.manifest_version+".json"),JsonUtility.ToJson(manifest,true));
        var pub=signer.ExportParameters(false);File.WriteAllText(Path.Combine(output,"public-key.json"),JsonUtility.ToJson(new ContentKey{key_id=config.key_id,modulus=Convert.ToBase64String(pub.Modulus),exponent=Convert.ToBase64String(pub.Exponent)},true));
        Debug.Log("CONTENT RELEASE BUILT "+manifest.manifest_version+" target="+EditorUserBuildSettings.activeBuildTarget);return manifest;
    }
}
#endif
