using System;
using System.IO;
using UnityEngine;

namespace CivilizationReset
{
    // Private development recovery credential; never serialized into an asset or log.
    public static class DevelopmentIdentity
    {
        private static string accountId;
        public static string AccountId {get{return accountId;}set{if(accountId!=value)CharacterRecovery.ChangeAccount(value);accountId=value;}}
        public static string ResumeKey()
        {
            var path=Path.Combine(Application.persistentDataPath,"development-identity.txt");
            if(File.Exists(path)){var existing=File.ReadAllText(path).Trim();if(existing.Length!=64)throw new InvalidDataException("开发身份文件损坏，请保留文件以便恢复。");return existing;}
            var key=Guid.NewGuid().ToString("N")+Guid.NewGuid().ToString("N");File.WriteAllText(path,key);return key;
        }
    }
}
