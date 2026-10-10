using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using UnityEngine;
namespace CivilizationReset {
 public sealed class MatchJoinJournal {
  [Serializable] public sealed class Payload { public string operation_id,source_navigation_id,map_id,content_version,protocol_version; }
  [Serializable] public sealed class Record { public int version;public string scope,hash;public Payload payload; }
  readonly string path,scope;
  public MatchJoinJournal(string directory,string scope){if(string.IsNullOrEmpty(scope))throw new ArgumentException("Missing scope");this.scope=scope;path=Path.Combine(directory,"match-join-"+Hash(scope)+".json");}
  static string Hash(string value){using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-","");}
  static bool Id(string id){if(id==null||id.Length!=32)return false;foreach(char c in id)if(!(c>='a'&&c<='f'||c>='0'&&c<='9'))return false;return true;}
  public bool Read(out Record record){record=null;if(!File.Exists(path))return true;try{
   if(new FileInfo(path).Length>4096)return false;var value=JsonUtility.FromJson<Record>(File.ReadAllText(path));var p=value?.payload;
   if(value==null||value.version!=1||value.scope!=scope||p==null||!Id(p.operation_id)||!Id(p.source_navigation_id)||p.map_id!="M001"||!CivilizationReset.Content.ManifestRules.Id(p.content_version)||p.protocol_version!="local-test-v0"||value.hash!=Hash(JsonUtility.ToJson(p)))return false;
   record=value;return true;
  }catch(Exception){return false;}}
  public bool Begin(out Record record){if(!Read(out record))return false;if(record!=null)return true;
   var p=new Payload{operation_id=Guid.NewGuid().ToString("N"),source_navigation_id=Guid.NewGuid().ToString("N"),map_id="M001",content_version=CivilizationReset.Content.ContentRuntime.Instance.ContentVersion,protocol_version="local-test-v0"};
   var value=new Record{version=1,scope=scope,payload=p,hash=Hash(JsonUtility.ToJson(p))};string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
   try{Directory.CreateDirectory(Path.GetDirectoryName(path));var bytes=Encoding.UTF8.GetBytes(JsonUtility.ToJson(value));using(var file=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){file.Write(bytes,0,bytes.Length);file.Flush(true);}File.Move(temp,path);record=value;return true;}catch(Exception){return false;}finally{try{if(File.Exists(temp))File.Delete(temp);}catch(Exception){}}
  }
  public bool Clear(){try{if(File.Exists(path))File.Delete(path);return true;}catch(Exception){return false;}}
 }
}
