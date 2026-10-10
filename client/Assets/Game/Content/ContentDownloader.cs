using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace CivilizationReset.Content
{
    // Host owns trusted configuration and routes only after loading the verified assets.
    public sealed class ContentDownloader : MonoBehaviour
    {
        public enum Stage { Checking, Downloading, Verifying, Activating, Ready, Failed, Cancelled }
        public struct Progress { public Stage stage; public long received,total; public string error; }
        public Progress Current { get; private set; }
        public bool Busy { get; private set; }
        UnityWebRequest request;
        Coroutine job;
        ContentCache cache;
        string temporary;
        IDisposable cacheUse;

        [Serializable] sealed class Envelope { public string request_id,server_time; public ContentManifest data; }
        internal sealed class ManifestBody : DownloadHandlerScript
        {
            readonly MemoryStream body=new MemoryStream();
            protected override bool ReceiveData(byte[] data,int length){if(data==null||length<0||body.Length+length>4*1024*1024)return false;body.Write(data,0,length);return true;}
            public string Json=>Encoding.UTF8.GetString(body.ToArray());
        }
        public bool BeginRemote(string manifestUrl,string expectedVersion,string group,ContentTrust trust,ContentCache target)
            =>BeginRemoteSelection(manifestUrl,expectedVersion,group,trust,target,false);
        public bool BeginRemoteResource(string manifestUrl,string expectedVersion,string resourceId,ContentTrust trust,ContentCache target)
            =>BeginRemoteSelection(manifestUrl,expectedVersion,resourceId,trust,target,true);
        bool BeginRemoteSelection(string manifestUrl,string expectedVersion,string selection,ContentTrust trust,ContentCache target,bool individual)
        {
            if(Busy||!isActiveAndEnabled)return false;
            cache=target;Busy=true;Current=new Progress{stage=Stage.Checking};
            if(target==null||trust==null||!trust.Allows(manifestUrl)||!ManifestRules.Id(expectedVersion)){Finish(Stage.Failed,"CONTENT_MANIFEST_REJECTED");return false;}
            cacheUse=target.HoldUse();
            job=StartCoroutine(Guard(Fetch(manifestUrl,expectedVersion,selection,trust,individual)));return true;
        }
        IEnumerator Fetch(string url,string version,string group,ContentTrust trust,bool individual)
        {
            var body=new ManifestBody();request=new UnityWebRequest(url,"GET"){downloadHandler=body,timeout=8,redirectLimit=0};
            yield return request.SendWebRequest();
            if(request.result!=UnityWebRequest.Result.Success||request.responseCode!=200){Finish(Stage.Failed,"CONTENT_MANIFEST_UNAVAILABLE");yield break;}
            var envelope=JsonUtility.FromJson<Envelope>(body.Json);request.Dispose();request=null;
            DateTimeOffset timestamp;
            if(envelope==null||string.IsNullOrEmpty(envelope.request_id)||!DateTimeOffset.TryParse(envelope.server_time,out timestamp))throw new InvalidDataException("CONTENT_ENVELOPE_INVALID");
            trust.Verify(envelope.data,version);
            var download=Run(envelope.data,version,group,individual);while(download.MoveNext())yield return download.Current;
        }

        public bool Begin(ContentManifest manifest, string expectedVersion, string group, ContentTrust trust, ContentCache target)
            =>BeginSelection(manifest,expectedVersion,group,trust,target,false);
        public bool BeginResource(ContentManifest manifest,string expectedVersion,string resourceId,ContentTrust trust,ContentCache target)
            =>BeginSelection(manifest,expectedVersion,resourceId,trust,target,true);
        bool BeginSelection(ContentManifest manifest,string expectedVersion,string group,ContentTrust trust,ContentCache target,bool individual)
        {
            if(Busy||!isActiveAndEnabled)return false;
            cache=target; Busy=true; Current=new Progress{stage=Stage.Checking};
            // Own a snapshot: callers cannot change a verified manifest during an async download.
            ContentManifest snapshot;
            try { if(target==null)throw new ArgumentNullException("target");snapshot=JsonUtility.FromJson<ContentManifest>(JsonUtility.ToJson(manifest)); trust.Verify(snapshot,expectedVersion); }
            catch(Exception){Finish(Stage.Failed,"CONTENT_MANIFEST_REJECTED");return false;}
            cacheUse=target.HoldUse();
            job=StartCoroutine(Guard(Run(snapshot,expectedVersion,group,individual)));
            return true;
        }
        IEnumerator Guard(IEnumerator operation)
        {
            while(true){
                bool next;
                try{next=operation.MoveNext();}
                catch(Exception){Finish(Stage.Failed,"CONTENT_UPDATE_FAILED");yield break;}
                if(!next)yield break;
                yield return operation.Current;
            }
        }
        IEnumerator Run(ContentManifest manifest,string version,string group,bool individual)
        {
            var plan=individual?ManifestRules.PlanResource(manifest,group):ManifestRules.Plan(manifest,group);long total=0,complete=0;
            foreach(var r in plan)total+=r.size_bytes;
            foreach(var r in plan){
                if(cache.Has(r)){complete+=r.size_bytes;continue;}
                bool installed=false;
                for(int attempt=0;attempt<3&&!installed;attempt++){
                    temporary=cache.NewDownloadPath();
                    request=new UnityWebRequest(r.url,"GET"){downloadHandler=new DownloadHandlerFile(temporary),timeout=30,redirectLimit=0};
                    var pending=request.SendWebRequest();
                    while(!pending.isDone){
                        Current=new Progress{stage=Stage.Downloading,received=complete+(long)Math.Min(request.downloadedBytes,(ulong)r.size_bytes),total=total};
                        if(request.downloadedBytes>(ulong)r.size_bytes){request.Abort();break;}
                        yield return null;
                    }
                    bool ok=request.result==UnityWebRequest.Result.Success&&request.responseCode==200;
                    request.Dispose();request=null;
                    Current=new Progress{stage=Stage.Verifying,received=complete,total=total};
                    if(ok&&ContentCache.Matches(temporary,r)){cache.Install(temporary,r);temporary=null;installed=true;}
                    else {cache.Discard(temporary);temporary=null;if(attempt<2)yield return new WaitForSecondsRealtime(attempt==0?1:3);}
                }
                if(!installed){Finish(Stage.Failed,"CONTENT_DOWNLOAD_FAILED");yield break;}
                complete+=r.size_bytes;
            }
            Current=new Progress{stage=Stage.Activating,received=complete,total=total};
            if(individual)cache.ActivateResource(manifest,version,group);else cache.Activate(manifest,version,group);
            Current=new Progress{stage=Stage.Ready,received=total,total=total};Busy=false;job=null;if(cacheUse!=null){cacheUse.Dispose();cacheUse=null;}
        }
        void Finish(Stage stage,string error)
        {
            if(request!=null){request.Abort();request.Dispose();request=null;}
            if(temporary!=null){try{cache.Discard(temporary);}catch(IOException){}catch(UnauthorizedAccessException){} temporary=null;}
            Current=new Progress{stage=stage,error=error};Busy=false;job=null;if(cacheUse!=null){cacheUse.Dispose();cacheUse=null;}
        }
        public void Cancel(){if(!Busy)return;if(job!=null)StopCoroutine(job);Finish(Stage.Cancelled,"CONTENT_CANCELLED");}
        void OnDisable(){Cancel();}
        void OnApplicationPause(bool paused){if(paused)Cancel();}
    }
}
