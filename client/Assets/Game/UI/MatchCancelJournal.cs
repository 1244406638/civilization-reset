using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace CivilizationReset
{
    // Local recovery intent only. Never stores authentication or room credentials.
    public sealed class MatchCancelJournal
    {
        [Serializable] private sealed class Record { public int version; public string scope,ticket; }
        private readonly string scope,path;
        public MatchCancelJournal(string directory,string scope)
        {
            if(string.IsNullOrEmpty(scope))throw new ArgumentException("Missing match scope");
            this.scope=scope;
            using(var hash=SHA256.Create())path=Path.Combine(directory,"match-cancel-"+BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(scope))).Replace("-","")+".json");
        }
        private static bool ValidTicket(string value)
        {
            if(string.IsNullOrEmpty(value)||value.Length>128)return false;
            foreach(char c in value)if(!char.IsLetterOrDigit(c)&&c!='-'&&c!='_')return false;
            return true;
        }
        public bool Read(out string ticket)
        {
            ticket=null;if(!File.Exists(path))return true;
            try {
                var info=new FileInfo(path);if(info.Length>4096)return false;
                var value=JsonUtility.FromJson<Record>(File.ReadAllText(path));
                if(value==null||value.version!=1||value.scope!=scope||!ValidTicket(value.ticket))return false;
                ticket=value.ticket;return true;
            }catch(Exception){return false;}
        }
        public bool Save(string ticket)
        {
            if(!ValidTicket(ticket))return false;
            string prior;if(!Read(out prior))return false;if(prior!=null)return prior==ticket;
            string temp=path+".tmp";
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                byte[] bytes=Encoding.UTF8.GetBytes(JsonUtility.ToJson(new Record{version=1,scope=scope,ticket=ticket}));
                using(var file=new FileStream(temp,FileMode.Create,FileAccess.Write,FileShare.None)){file.Write(bytes,0,bytes.Length);file.Flush(true);}
                File.Move(temp,path);
                return true;
            }catch(Exception){return false;}
            finally{try{if(File.Exists(temp))File.Delete(temp);}catch(Exception){}}
        }
        public bool Clear()
        {
            try{if(File.Exists(path))File.Delete(path);return true;}catch(Exception){return false;}
        }
    }
}
