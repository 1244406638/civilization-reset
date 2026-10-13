using System;
using System.Text.RegularExpressions;
using UnityEngine;
namespace CivilizationReset
{
    public static class ServiceEndpoint
    {
        [Serializable] private sealed class Config {public string editor_base_url,player_base_url;}
        public const string ConfigurationError="业务服务地址未配置或无效，请检查环境配置。";
        public static bool LocalDevelopment {
            get {
#if UNITY_EDITOR || (UNITY_STANDALONE_WIN && DEVELOPMENT_BUILD && CR_DESKTOP_LOCAL_TEST)
                return true;
#else
                return false;
#endif
            }
        }
        private static bool loaded;private static string origin;
        // One origin per application session: changing configuration requires a restart/relogin.
        public static bool TryUrl(string path,out string url){
            if(!loaded){loaded=true;try{var asset=Resources.Load<TextAsset>("ServiceEndpoint");var config=asset?JsonUtility.FromJson<Config>(asset.text):null;string normalized;if(config!=null&&TryNormalize(LocalDevelopment?config.editor_base_url:DesktopTransport.Enabled?DesktopTransport.Origin:config.player_base_url,LocalDevelopment,out normalized))origin=normalized;}catch{origin=null;}}
            return TryCombine(origin,path,out url);
        }
        public static bool TryNormalize(string value,bool editor,out string normalized){
            normalized=null;Uri uri;
            if(string.IsNullOrWhiteSpace(value)||value!=value.Trim()||value.IndexOf('\\')>=0||!Uri.TryCreate(value,UriKind.Absolute,out uri))return false;
            foreach(char c in value)if(char.IsWhiteSpace(c)||char.IsControl(c))return false;
            if(!Regex.IsMatch(value,@"^https?://[^/?#\%]+/?$",RegexOptions.IgnoreCase))return false;
            if(string.IsNullOrEmpty(uri.Host)||uri.UserInfo.Length>0||uri.Query.Length>0||uri.Fragment.Length>0||uri.AbsolutePath!="/")return false;
            if(uri.Scheme!=Uri.UriSchemeHttps&&!(editor&&uri.Scheme==Uri.UriSchemeHttp&&uri.IsLoopback))return false;
            System.Net.IPAddress ip;
            if(uri.Port<=0)return false;
            if(!editor&&(uri.IsLoopback||System.Net.IPAddress.TryParse(uri.Host.Trim('[',']'),out ip)&&(ip.Equals(System.Net.IPAddress.Any)||ip.Equals(System.Net.IPAddress.IPv6Any))))return false;
            normalized=uri.GetLeftPart(UriPartial.Authority);return true;
        }
        public static bool TryCombine(string normalizedOrigin,string path,out string url){
            url=null;if(string.IsNullOrEmpty(normalizedOrigin)||string.IsNullOrEmpty(path)||path.Length>2048)return false;
            string route=path;int question=path.IndexOf('?');
            if(question>=0){
                route=path.Substring(0,question);if(route!="/v1/announcements"&&route!="/v1/notifications"&&route!="/v1/leaderboards/overall"&&route!="/v1/shop/offers"&&route!="/v1/profile/roles")return false;
                var names=new System.Collections.Generic.HashSet<string>();
                foreach(string pair in path.Substring(question+1).Split('&')){
                    var parts=pair.Split('=');if(parts.Length!=2||!names.Add(parts[0])||(!(route!="/v1/profile/roles"&&parts[0]=="cursor")&&!(route=="/v1/profile/roles"&&parts[0]=="world_id")&&!(route=="/v1/notifications"&&parts[0]=="scope")&&!(route=="/v1/announcements"&&parts[0]=="client_build")&&!(route=="/v1/leaderboards/overall"&&(parts[0]=="week_key"||parts[0]=="limit"))&&!(route=="/v1/shop/offers"&&parts[0]=="limit"))||!Regex.IsMatch(parts[1],@"^(?:[A-Za-z0-9_.~+-]|%[0-9A-Fa-f]{2})+$"))return false;
                }
            }
            if(!Regex.IsMatch(route,@"^/[A-Za-z0-9_-]+(?:/[A-Za-z0-9_-]+)*$"))return false;
            url=normalizedOrigin+path;return true;
        }
    }
}
