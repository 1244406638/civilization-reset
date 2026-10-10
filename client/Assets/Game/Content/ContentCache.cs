using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Collections.Generic;
using UnityEngine;

namespace CivilizationReset.Content
{
    public sealed class ContentCache
    {
        [Serializable] public sealed class Index { public ContentManifest manifest; public string[] groups; public string[] resource_ids; }
        private readonly string root;
        private readonly ContentTrust trust;
        // Serialize transactions across cache instances within the single client process.
        private static readonly object gate=new object();
        private static readonly Dictionary<string,ContentCache> registered=new Dictionary<string,ContentCache>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string,int> inUse=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
        public sealed class CleanupResult { public int caches,removed,busy,failed;public long bytes; }
        sealed class UseLease:IDisposable {
            string path;
            public UseLease(string value){path=value;}
            public void Dispose(){lock(gate){if(path==null)return;int count=inUse[path]-1;if(count==0)inUse.Remove(path);else inUse[path]=count;path=null;}}
        }
        // Protect the whole install/activation interval, including already downloaded blobs.
        public IDisposable HoldUse(){lock(gate){int count;inUse.TryGetValue(root,out count);inUse[root]=count+1;return new UseLease(root);}}
        public static CleanupResult CleanRegistered(){
            lock(gate){var result=new CleanupResult{caches=registered.Count};foreach(var pair in registered){
                if(inUse.ContainsKey(pair.Key)){result.busy++;continue;}
                try{pair.Value.CleanUnused(result);}
                catch(Exception e){if(!(e is InvalidDataException||e is IOException||e is UnauthorizedAccessException||e is ArgumentException||e is CryptographicException||e is InvalidOperationException))throw;result.failed++;}
            }return result;}
        }
        public ContentCache(string dedicatedRoot,ContentTrust policy)
        {
            if(policy==null)throw new ArgumentNullException("policy");
            root=Path.GetFullPath(dedicatedRoot);if(root.Length>Path.GetPathRoot(root).Length)root=root.TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);trust=policy;CheckPath(root);Directory.CreateDirectory(root);
            CheckPath(root);foreach(string folder in new[]{"blobs","staging","pins"}){Directory.CreateDirectory(Path.Combine(root,folder));CheckPath(Path.Combine(root,folder));}
            lock(gate)registered[root]=this;
        }
        private static void CheckPath(string path)
        {
            var at=new DirectoryInfo(Path.GetDirectoryName(path));
            if(Directory.Exists(path))at=new DirectoryInfo(path);
            while(at!=null){if(at.Exists&&(at.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException("CONTENT_CACHE_LINK_REJECTED");at=at.Parent;}
            if(File.Exists(path)&&(File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException("CONTENT_CACHE_LINK_REJECTED");
        }
        private string Owned(string relative){string path=Path.Combine(root,relative);CheckPath(path);return path;}
        public string NewDownloadPath()=>Owned("staging/"+Guid.NewGuid().ToString("N")+".part");
        public string BlobPath(ContentResource resource){if(!ManifestRules.Hash(resource.sha256))throw new InvalidDataException("CONTENT_HASH_INVALID");return Owned("blobs/"+resource.sha256+".bin");}
        public static string Digest(byte[] data){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(data)).Replace("-","").ToLowerInvariant();}
        public static bool Matches(string file,ContentResource r)
        {
            try {CheckPath(file);if(!File.Exists(file)||new FileInfo(file).Length!=r.size_bytes)return false;using(var input=File.OpenRead(file))using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(input)).Replace("-","").ToLowerInvariant()==r.sha256;}
            catch(IOException){return false;}
        }
        public bool Has(ContentResource resource)=>Matches(BlobPath(resource),resource);
        public void Discard(string temporary)
        {
            if(Path.GetDirectoryName(Path.GetFullPath(temporary))!=Owned("staging")||!System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(temporary),@"\A[a-f0-9]{32}\.part\z"))throw new IOException("CONTENT_TEMP_OUTSIDE_CACHE");
            CheckPath(temporary);if(File.Exists(temporary))File.Delete(temporary);
        }
        public void Install(string temporary,ContentResource resource)
        {
            lock(gate){
                if(Path.GetDirectoryName(Path.GetFullPath(temporary))!=Owned("staging")||!System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(temporary),@"\A[a-f0-9]{32}\.part\z"))throw new IOException("CONTENT_TEMP_OUTSIDE_CACHE");
                if(!Matches(temporary,resource))throw new InvalidDataException("CONTENT_HASH_MISMATCH");
                string target=BlobPath(resource);
                if(Has(resource)){Discard(temporary);return;}
                if(File.Exists(target))File.Replace(temporary,target,null);else File.Move(temporary,target);
            }
        }
        private Index ReadIndex(string path,bool checkFiles)
        {
            CheckPath(path);if(!File.Exists(path))return null;
            if(new FileInfo(path).Length>4*1024*1024)throw new InvalidDataException("CONTENT_INDEX_LIMIT");
            var value=JsonUtility.FromJson<Index>(File.ReadAllText(path));
            if(value==null||value.manifest==null||value.groups==null)throw new InvalidDataException("CONTENT_INDEX_INVALID");
            if(value.resource_ids==null)value.resource_ids=new string[0];
            if(value.groups.Length+value.resource_ids.Length==0||value.groups.Length>2048||value.resource_ids.Length>2048||value.groups.Distinct().Count()!=value.groups.Length||value.resource_ids.Distinct().Count()!=value.resource_ids.Length)throw new InvalidDataException("CONTENT_INDEX_INVALID");
            trust.Verify(value.manifest,value.manifest.manifest_version);
            foreach(var r in Selected(value))if(checkFiles&&!Has(r))throw new InvalidDataException("CONTENT_CACHE_INCOMPLETE");
            return value;
        }
        private static IEnumerable<ContentResource> Selected(Index index)
        {
            var seen=new HashSet<string>();
            foreach(var group in index.groups)foreach(var r in ManifestRules.Plan(index.manifest,group))if(seen.Add(r.resource_id))yield return r;
            foreach(var id in index.resource_ids??new string[0])foreach(var r in ManifestRules.PlanResource(index.manifest,id))if(seen.Add(r.resource_id))yield return r;
        }
        public Index ReadActive(){lock(gate)return ReadIndex(Owned("active.json"),true);}
        public Index ReadPin(string id){lock(gate)return ReadIndex(PinPath(id),true);}
        public ContentManifest ReadPinnedManifest(){lock(gate){ContentManifest found=null;foreach(string path in Directory.GetFiles(Owned("pins"))){var value=ReadIndex(path,true);if(value==null||found!=null&&!ManifestRules.Canonical(found).SequenceEqual(ManifestRules.Canonical(value.manifest)))throw new InvalidDataException("CONTENT_PIN_INVALID");found=value.manifest;}return found;}}
        public string ResolveActive(string resourceId){lock(gate){var value=ReadActive();if(value!=null)foreach(var r in Selected(value))if(r.resource_id==resourceId)return BlobPath(r);throw new InvalidDataException("CONTENT_NOT_ACTIVE");}}
        public void Activate(ContentManifest manifest,string expectedVersion,string group)
            =>ActivateSelection(manifest,expectedVersion,group,null);
        public void ActivateResource(ContentManifest manifest,string expectedVersion,string resourceId)
        {
            if(!ManifestRules.Id(resourceId))throw new InvalidDataException("CONTENT_RESOURCE_INVALID");
            ActivateSelection(manifest,expectedVersion,null,resourceId);
        }
        private void ActivateSelection(ContentManifest manifest,string expectedVersion,string group,string resourceId)
        {
            lock(gate){
                trust.Verify(manifest,expectedVersion);var old=ReadIndex(Owned("active.json"),false);
                var pinFiles=Directory.GetFiles(Owned("pins"));
                foreach(string pin in pinFiles){var pinned=ReadIndex(pin,false);if(pinned==null||pinned.manifest.manifest_version!=manifest.manifest_version||!ManifestRules.Canonical(pinned.manifest).SequenceEqual(ManifestRules.Canonical(manifest)))throw new InvalidDataException("CONTENT_VERSION_PINNED");}
                var groups=new HashSet<string>();var resources=new HashSet<string>();
                if(resourceId==null)groups.Add(group);else resources.Add(resourceId);
                if(old!=null&&old.manifest.manifest_version==manifest.manifest_version){
                    if(!ManifestRules.Canonical(old.manifest).SequenceEqual(ManifestRules.Canonical(manifest)))throw new InvalidDataException("CONTENT_VERSION_REUSED");
                    foreach(var previous in old.groups)groups.Add(previous);
                    foreach(var previous in old.resource_ids)resources.Add(previous);
                }
                var index=new Index{manifest=manifest,groups=groups.OrderBy(x=>x,StringComparer.Ordinal).ToArray(),resource_ids=resources.OrderBy(x=>x,StringComparer.Ordinal).ToArray()};
                foreach(var r in Selected(index))if(!Has(r))throw new InvalidDataException("CONTENT_CACHE_INCOMPLETE");
                string next=Owned("active.next.json"),current=Owned("active.json");
                string json=JsonUtility.ToJson(index);
                if(System.Text.Encoding.UTF8.GetByteCount(json)>4*1024*1024)throw new InvalidDataException("CONTENT_INDEX_LIMIT");
                try{File.WriteAllText(next,json);if(File.Exists(current))File.Replace(next,current,null);else File.Move(next,current);}
                finally{if(File.Exists(next))File.Delete(next);}
            }
        }
        public string PinActive()
        {
            lock(gate){var active=ReadActive();if(active==null)throw new InvalidDataException("CONTENT_NOT_ACTIVE");string id=Guid.NewGuid().ToString("N");File.WriteAllText(Owned("pins/"+id+".json"),JsonUtility.ToJson(active));return id;}
        }
        public string ResolvePinned(string pinId,string resourceId)
        {
            lock(gate){var pinned=ReadIndex(PinPath(pinId),true);if(pinned==null)throw new InvalidDataException("CONTENT_PIN_MISSING");foreach(var r in Selected(pinned))if(r.resource_id==resourceId)return BlobPath(r);throw new InvalidDataException("CONTENT_NOT_PINNED");}
        }
        private string PinPath(string id){if(id==null||!System.Text.RegularExpressions.Regex.IsMatch(id,@"\A[a-f0-9]{32}\z"))throw new InvalidDataException("CONTENT_PIN_INVALID");return Owned("pins/"+id+".json");}
        public void ReleasePin(string id){lock(gate){string path=PinPath(id);if(File.Exists(path))File.Delete(path);}}
        public int CleanUnused()=>CleanUnused(null);
        private int CleanUnused(CleanupResult result)
        {
            lock(gate){
                if(inUse.ContainsKey(root))throw new IOException("CONTENT_CACHE_IN_USE");
                var used=new HashSet<string>();var active=ReadIndex(Owned("active.json"),false);var indexes=new List<Index>();if(active!=null)indexes.Add(active);
                foreach(string file in Directory.GetFiles(Owned("pins"))){var pin=ReadIndex(file,false);if(pin==null)throw new InvalidDataException("CONTENT_PIN_INVALID");indexes.Add(pin);}
                foreach(var index in indexes)foreach(var r in Selected(index))used.Add(r.sha256);
                int removed=0;foreach(var file in Directory.GetFiles(Owned("blobs"),"*.bin")){string hash=Path.GetFileNameWithoutExtension(file);if(ManifestRules.Hash(hash)&&!used.Contains(hash)){CheckPath(file);long bytes=new FileInfo(file).Length;File.Delete(file);removed++;if(result!=null){result.removed++;result.bytes+=bytes;}}}
                return removed;
            }
        }
    }
}
