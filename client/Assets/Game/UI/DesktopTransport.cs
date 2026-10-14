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
        public static UnityWebRequestAsyncOperation Send(UnityWebRequest request){
            if(Enabled&&fingerprint==null){var asset=Resources.Load<TextAsset>("DesktopServerTrust");fingerprint=asset?asset.text.Trim():"";}
            if(Enabled&&Uri.TryCreate(request.url,UriKind.Absolute,out var uri)&&uri.GetLeftPart(UriPartial.Authority)==Origin){request.certificateHandler=new Pinned();request.redirectLimit=0;}
            return request.SendWebRequest();
        }
    }
}
