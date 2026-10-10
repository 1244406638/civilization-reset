#if UNITY_EDITOR
using System;
using System.IO;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using CivilizationReset.Content;
public static class ContentReleaseChecks {
    public static void Run(){
        var output=Path.GetFullPath("../content-release-qa-"+Guid.NewGuid().ToString("N"));
        PlayerSettings.productName="ContentReleaseQA"+Guid.NewGuid().ToString("N");
        using(var signer=new RSACryptoServiceProvider(2048)){
            signer.PersistKeyInCsp=false;
            var config=new ContentReleaseBuild.Config{output=output,cdn_origin="https://content-qa.invalid",manifest_version="qa-release-v1",content_version="qa-assets-v1",key_id="qa-memory"};
            var manifest=ContentReleaseBuild.Build(config,signer);var pub=signer.ExportParameters(false);
            var trust=new ContentTrust{client_build=1,rules_version="fd1-baseline-1",protocol_version="local-test-v0",allowed_origins=new[]{config.cdn_origin},keys=new[]{new ContentKey{key_id=config.key_id,modulus=Convert.ToBase64String(pub.Modulus),exponent=Convert.ToBase64String(pub.Exponent)}}};trust.Verify(manifest,config.manifest_version);
            foreach(var resource in manifest.resources)if(!ContentCache.Matches(Path.Combine(output,resource.resource_id),resource))throw new Exception("Release digest mismatch");
            bool blocked=false;try{ContentReleaseBuild.Build(config,signer);}catch(IOException){blocked=true;}if(!blocked)throw new Exception("Immutable release overwrite allowed");
            foreach(var resource in manifest.resources)resource.url="http://127.0.0.1:18794/"+resource.resource_id;
            manifest.signature.value=Convert.ToBase64String(signer.SignData(ManifestRules.Canonical(manifest),HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1));
            File.WriteAllText(Path.Combine(output,manifest.manifest_version+".json"),JsonUtility.ToJson(manifest,true));
            trust.allowed_origins=new[]{"http://127.0.0.1:18793","http://127.0.0.1:18794"};trust.allow_editor_loopback=true;trust.Verify(manifest,manifest.manifest_version);
            File.WriteAllText("../content-release-qa-location.txt",output);
            // QA project only; public key, no private key is ever written.
            File.WriteAllText("Assets/Resources/ContentConfig.json",JsonUtility.ToJson(new ContentRuntime.Settings{enabled=true,trust=trust},true));AssetDatabase.Refresh();
            Debug.Log("CONTENT RELEASE QA PASS: actual lobby/map bundles, signature, hashes, immutable path; "+output);
        }
        EditorApplication.Exit(0);
    }
}
#endif
