using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using UnityEngine;
namespace CivilizationReset {
 public sealed class WishDraftStore {
  [Serializable] public sealed class Record {public int version,category;public string scope,draft,key;}
  readonly string path,scope;
  public WishDraftStore(string directory,string scope){if(string.IsNullOrEmpty(scope))throw new ArgumentException("Missing wish scope");this.scope=scope;using(var h=SHA256.Create())path=Path.Combine(directory,"wish-draft-"+BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(scope))).Replace("-","")+".json");}
  bool Valid(Record r){if(r==null||r.version!=1||r.scope!=scope||r.draft==null||r.draft.Length>4096||r.category<0||r.category>4)return false;if(string.IsNullOrEmpty(r.key))return true;if(r.key.Length!=32||!WishPanel.ValidDraft(r.draft,r.category))return false;foreach(char c in r.key)if(!(c>='0'&&c<='9'||c>='a'&&c<='f'))return false;return true;}
  public bool Read(out Record record){record=null;try{if(!File.Exists(path))return true;if(new FileInfo(path).Length>32768)return false;var value=JsonUtility.FromJson<Record>(File.ReadAllText(path));if(!Valid(value))return false;record=value;return true;}catch{return false;}}
  public bool Save(string draft,int category,string key){
   Record previous;if(!Read(out previous))return false;
   if(previous!=null&&!string.IsNullOrEmpty(previous.key)&&(previous.key!=key||previous.draft!=draft||previous.category!=category))return false;
   var value=new Record{version=1,scope=scope,draft=draft,category=category,key=key};if(!Valid(value))return false;
   string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
   try{Directory.CreateDirectory(Path.GetDirectoryName(path));var bytes=Encoding.UTF8.GetBytes(JsonUtility.ToJson(value));using(var f=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){f.Write(bytes,0,bytes.Length);f.Flush(true);}if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);return true;}catch{return false;}finally{try{if(File.Exists(temp))File.Delete(temp);}catch{}}
  }
  public bool Clear(){try{if(File.Exists(path))File.Delete(path);return true;}catch{return false;}}
 }
}
