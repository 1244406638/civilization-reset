using System;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using UnityEngine;
using UnityEngine.Networking;
namespace CivilizationReset {
    // Closed-test server trust is scoped to this exact IP, never a global TLS bypass.
    public static class DesktopTransport {
        public const string Origin="https://193.112.177.60";
        static string fingerprint;
        static int requestNumber;
        static readonly bool trace=Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-network-trace")>=0;
        // Classify routes without logging query strings, account/room IDs, headers or bodies.
        public static string RouteLabel(string url){
            Uri uri;if(!Uri.TryCreate(url,UriKind.Absolute,out uri))return "unknown";
            var p=uri.AbsolutePath.Split(new[]{'/'},StringSplitOptions.RemoveEmptyEntries);
            if(p.Length==0)return "root";
            if(p[0]=="v1"&&p.Length>1){switch(p[1]){case "bootstrap":case "auth":case "profile":case "tutorial":case "content":case "sessions":case "servers":case "lobby":case "match":case "matches":return "v1/"+p[1];}}
            if(p[0]=="training")return "training";
            return "other";
        }

        public static bool Enabled {
            get {
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR && !CR_DESKTOP_LOCAL_TEST
                return true;
#else
                return false;
#endif
            }
        }
        public static bool Validate(byte[] certificate){
            try {
                if(fingerprint==null)return false;
                using(var parsed=new X509Certificate2(certificate)){
                    var now=DateTime.UtcNow;if(now<parsed.NotBefore.ToUniversalTime()||now>parsed.NotAfter.ToUniversalTime())return false;
                }
                using(var sha=SHA256.Create())return fingerprint.Length==64&&BitConverter.ToString(sha.ComputeHash(certificate)).Replace("-","").ToLowerInvariant()==fingerprint;
            }catch{return false;}
        }
        public static bool ValidateSocket(X509Certificate cert){var valid=cert!=null&&Validate(cert.GetRawCertData());
return valid;}
        sealed class Pinned : CertificateHandler {protected override bool ValidateCertificate(byte[] data){return Validate(data);}}
        public static System.Collections.IEnumerator Send(UnityWebRequest request){
            if(Enabled&&fingerprint==null){var asset=Resources.Load<TextAsset>("DesktopServerTrust");fingerprint=asset?asset.text.Trim():"";}
            if(Enabled&&Uri.TryCreate(request.url,UriKind.Absolute,out var uri)&&uri.GetLeftPart(UriPartial.Authority)==Origin){request.certificateHandler=new Pinned();request.redirectLimit=0;}
            int id=System.Threading.Interlocked.Increment(ref requestNumber);string route=RouteLabel(request.url);
            var watch=System.Diagnostics.Stopwatch.StartNew();
            if(trace)Debug.Log("NET BEGIN #"+id+" "+route);
            // Observe before returning to the caller, which may immediately dispose the request.
            yield return request.SendWebRequest();
            watch.Stop();
            try {
                var result=request.result;
                if(trace||result==UnityWebRequest.Result.ConnectionError)
                    Debug.Log("NET END #"+id+" "+route+" status="+request.responseCode+" result="+result+" elapsed_ms="+watch.ElapsedMilliseconds);
            } catch(ObjectDisposedException){if(trace)Debug.Log("NET END #"+id+" "+route+" disposed elapsed_ms="+watch.ElapsedMilliseconds);}
            catch(ArgumentNullException){if(trace)Debug.Log("NET END #"+id+" "+route+" cancelled elapsed_ms="+watch.ElapsedMilliseconds);}
        }
    }
}
