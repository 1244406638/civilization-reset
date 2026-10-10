using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace CivilizationReset.Content
{
    [Serializable] public sealed class ContentSignature { public string algorithm,key_id,value; }
    [Serializable] public sealed class ContentResource { public string resource_id,group,url,sha256; public long size_bytes; public string[] dependencies; public bool required; }
    [Serializable] public sealed class ContentManifest { public string manifest_version,content_version,rules_version,protocol_version; public int min_client_build; public ContentSignature signature; public ContentResource[] resources; }
    [Serializable] public sealed class ContentKey { public string key_id,modulus,exponent; }
    [Serializable] public sealed class ContentTrust
    {
        public ContentKey[] keys;
        public string[] allowed_origins;
        public string protocol_version,rules_version;
        public int client_build;
        public bool allow_editor_loopback;

        public bool Allows(string value)
        {
            Uri uri;
            if(string.IsNullOrWhiteSpace(value)||value!=value.Trim()||value.IndexOf('\\')>=0||!Uri.TryCreate(value,UriKind.Absolute,out uri)||uri.UserInfo!=""||uri.Fragment!="")return false;
            foreach(char character in value)if(char.IsControl(character))return false;
            if(uri.Scheme!="https"&&!(UnityEngine.Application.isEditor&&allow_editor_loopback&&uri.Scheme=="http"&&uri.IsLoopback))return false;
            string decoded=Uri.UnescapeDataString(value);
            if(decoded.IndexOf('\\')>=0||Regex.IsMatch(decoded,@"(^|/)\.{1,2}(/|$)"))return false;
            if(allowed_origins==null)return false;
            foreach(var origin in allowed_origins){Uri trusted;if(Uri.TryCreate(origin,UriKind.Absolute,out trusted)&&trusted.AbsolutePath=="/"&&trusted.Query==""&&trusted.Fragment==""&&trusted.UserInfo==""&&trusted.GetLeftPart(UriPartial.Authority)==uri.GetLeftPart(UriPartial.Authority))return true;}
            return false;
        }
        public void Verify(ContentManifest manifest,string expectedVersion)
        {
            ManifestRules.Validate(manifest);
            if(manifest.manifest_version!=expectedVersion||manifest.min_client_build>client_build||client_build<1||manifest.protocol_version!=protocol_version||manifest.rules_version!=rules_version)throw new InvalidDataException("CONTENT_VERSION_INCOMPATIBLE");
            foreach(var resource in manifest.resources)if(!Allows(resource.url))throw new InvalidDataException("CONTENT_ORIGIN_REJECTED");
            ContentKey selected=null;
            if(keys!=null)foreach(var key in keys)if(key!=null&&key.key_id==manifest.signature.key_id){if(selected!=null)throw new InvalidDataException("CONTENT_KEY_AMBIGUOUS");selected=key;}
            if(selected==null)throw new InvalidDataException("CONTENT_KEY_UNTRUSTED");
            try {
                using(var rsa=RSA.Create()){
                    rsa.ImportParameters(new RSAParameters{Modulus=Convert.FromBase64String(selected.modulus),Exponent=Convert.FromBase64String(selected.exponent)});
                    if(rsa.KeySize<2048||!rsa.VerifyData(ManifestRules.Canonical(manifest),Convert.FromBase64String(manifest.signature.value),HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1))throw new InvalidDataException("CONTENT_SIGNATURE_INVALID");
                }
            }catch(FormatException){throw new InvalidDataException("CONTENT_SIGNATURE_INVALID");}
        }
    }
    public static class ManifestRules
    {
        public static bool Id(string value)=>value!=null&&Regex.IsMatch(value,@"\A[A-Za-z0-9_.-]{1,128}\z")&&value!="."&&value!="..";
        public static bool Hash(string value)=>value!=null&&Regex.IsMatch(value,@"\A[a-f0-9]{64}\z");
        public static void Validate(ContentManifest m)
        {
            if(m==null||!Id(m.manifest_version)||!Id(m.content_version)||!Id(m.rules_version)||!Id(m.protocol_version)||m.min_client_build<1||m.signature==null||m.signature.algorithm!="RSA-SHA256-PKCS1"||!Id(m.signature.key_id)||string.IsNullOrEmpty(m.signature.value)||m.resources==null||m.resources.Length>2048)throw new InvalidDataException("CONTENT_MANIFEST_INVALID");
            var map=new Dictionary<string,ContentResource>();long total=0;
            foreach(var r in m.resources){
                if(r==null||!Id(r.resource_id)||map.ContainsKey(r.resource_id)||r.group==null||!Regex.IsMatch(r.group,@"\A[A-Za-z0-9_:.-]{1,128}\z")||string.IsNullOrEmpty(r.url)||r.url.Length>4096||r.size_bytes<1||r.size_bytes>int.MaxValue||!Hash(r.sha256)||r.dependencies==null||r.dependencies.Length>2048)throw new InvalidDataException("CONTENT_RESOURCE_INVALID");
                total+=r.size_bytes;if(total>8L*1024*1024*1024)throw new InvalidDataException("CONTENT_SIZE_LIMIT");
                map.Add(r.resource_id,r);
                var deps=new HashSet<string>();foreach(string dep in r.dependencies)if(!Id(dep)||!deps.Add(dep))throw new InvalidDataException("CONTENT_DEPENDENCY_INVALID");
            }
            var visits=new Dictionary<string,int>();foreach(var id in map.Keys)Visit(id,map,visits,null);
        }
        private static void Visit(string id,Dictionary<string,ContentResource> map,Dictionary<string,int> visits,List<ContentResource> output,int depth=0)
        {
            int state;if(visits.TryGetValue(id,out state)){if(state==1)throw new InvalidDataException("CONTENT_DEPENDENCY_CYCLE");return;}
            if(depth>64)throw new InvalidDataException("CONTENT_DEPENDENCY_DEPTH");
            ContentResource resource;if(!map.TryGetValue(id,out resource))throw new InvalidDataException("CONTENT_DEPENDENCY_MISSING");
            visits[id]=1;foreach(string dep in resource.dependencies)Visit(dep,map,visits,output,depth+1);visits[id]=2;if(output!=null)output.Add(resource);
        }
        public static List<ContentResource> Plan(ContentManifest m,string group)
        {
            Validate(m);var map=new Dictionary<string,ContentResource>();foreach(var r in m.resources)map.Add(r.resource_id,r);
            var result=new List<ContentResource>();var visits=new Dictionary<string,int>();
            foreach(var r in m.resources)if(r.group==group&&r.required)Visit(r.resource_id,map,visits,result);
            if(result.Count==0)throw new InvalidDataException("CONTENT_GROUP_UNAVAILABLE");
            return result;
        }
        public static List<ContentResource> PlanResource(ContentManifest m,string resourceId)
        {
            Validate(m);if(!Id(resourceId))throw new InvalidDataException("CONTENT_RESOURCE_INVALID");
            var map=new Dictionary<string,ContentResource>();foreach(var r in m.resources)map.Add(r.resource_id,r);
            var result=new List<ContentResource>();Visit(resourceId,map,new Dictionary<string,int>(),result);return result;
        }
        public static byte[] Canonical(ContentManifest m)
        {
            using(var stream=new MemoryStream()){
                Action<string> put=value=>{byte[] data=Encoding.UTF8.GetBytes(value);byte[] length=Encoding.ASCII.GetBytes(data.Length.ToString(CultureInfo.InvariantCulture)+":");stream.Write(length,0,length.Length);stream.Write(data,0,data.Length);};
                put("content-manifest-v1");put(m.signature.algorithm);put(m.signature.key_id);put(m.manifest_version);put(m.content_version);put(m.rules_version);put(m.protocol_version);put(m.min_client_build.ToString(CultureInfo.InvariantCulture));put(m.resources.Length.ToString(CultureInfo.InvariantCulture));
                foreach(var r in m.resources){put(r.resource_id);put(r.group);put(r.url);put(r.size_bytes.ToString(CultureInfo.InvariantCulture));put(r.sha256);put(r.required?"1":"0");put(r.dependencies.Length.ToString(CultureInfo.InvariantCulture));foreach(var dep in r.dependencies)put(dep);}
                return stream.ToArray();
            }
        }
    }
}
