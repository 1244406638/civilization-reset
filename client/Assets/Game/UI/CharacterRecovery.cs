using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace CivilizationReset
{
    public static class CharacterRecovery
    {
        [Serializable] public sealed class Operation
        {
            public string account,server,kind,id,contextVersion,appearance,name,role;
            public long started;
            public bool Valid(string expectedAccount,string expectedServer)
            {
                return !string.IsNullOrEmpty(account) && account==expectedAccount && server==expectedServer
                    && !string.IsNullOrEmpty(id) && id.Length<=64 && started>0 && started<=DateTime.MaxValue.Ticks
                    && (kind=="create" && !string.IsNullOrEmpty(contextVersion) && !string.IsNullOrEmpty(name)
                        && (appearance=="appearance_female_01" || appearance=="appearance_male_01")
                        || kind=="enter" && !string.IsNullOrEmpty(role));
            }
        }
        [Serializable] private sealed class Envelope {public string payload,sha256;}
        public sealed class Draft {public string Name,Appearance;}
        private static readonly Dictionary<string,Draft> drafts=new Dictionary<string,Draft>();
        private static readonly HashSet<string> navigations=new HashSet<string>();
        private static string draftAccount;
        public static string Hash(string value){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-","").ToLowerInvariant();}
        public static string PathFor(string directory,string account,string server)
        {if(string.IsNullOrEmpty(account)||string.IsNullOrEmpty(server))throw new InvalidDataException("Missing character scope");return Path.Combine(directory,"character-operation-"+Hash(account+"\n"+server)+".json");}
        public static void ChangeAccount(string account){if(draftAccount==account)return;drafts.Clear();navigations.Clear();draftAccount=account;}
        public static void SaveDraft(string account,string server,string name,string appearance){ChangeAccount(account);drafts[server]=new Draft{Name=name,Appearance=appearance};}
        public static Draft GetDraft(string account,string server){ChangeAccount(account);Draft value;return drafts.TryGetValue(server,out value)?new Draft{Name=value.Name,Appearance=value.Appearance}:null;}
        public static void ClearDraft(string account,string server){ChangeAccount(account);drafts.Remove(server);}
        public static bool ConsumeNavigation(string account,string server,string navigation)
        {if(string.IsNullOrEmpty(navigation))return false;ChangeAccount(account);return navigations.Add(server+"\n"+navigation);}
        public static void Write(string path,Operation operation)
        {
            if(!operation.Valid(operation.account,operation.server))throw new InvalidDataException("Invalid character operation");
            if(File.Exists(path))throw new IOException("An unresolved operation exists");
            string payload=JsonUtility.ToJson(operation);
            File.WriteAllText(path+".tmp",JsonUtility.ToJson(new Envelope{payload=payload,sha256=Hash(payload)}));
            File.Move(path+".tmp",path);
        }
        public static Operation Read(string path,string account,string server)
        {
            if(!File.Exists(path))return null;
            if(new FileInfo(path).Length>16384)throw new InvalidDataException("Character operation too large");
            var envelope=JsonUtility.FromJson<Envelope>(File.ReadAllText(path));
            if(envelope==null||string.IsNullOrEmpty(envelope.payload)||envelope.sha256!=Hash(envelope.payload))throw new InvalidDataException("Character operation checksum failed");
            var value=JsonUtility.FromJson<Operation>(envelope.payload);
            if(value==null||!value.Valid(account,server))throw new InvalidDataException("Character operation scope mismatch");
            return value;
        }
    }
}
