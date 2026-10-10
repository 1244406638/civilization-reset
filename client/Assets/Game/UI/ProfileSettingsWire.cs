using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;
namespace CivilizationReset {
 // Bounded JSON reader: this contract contains objects and scalar values only.
 public static class ProfileSettingsWire {
  [Serializable] sealed class Quoted {public string value;}
  sealed class Reader {
   readonly string text;int pos;
   public Reader(string value){if(value==null||value.Length>16384)throw new FormatException();text=value;}
   void Space(){while(pos<text.Length&&char.IsWhiteSpace(text[pos]))pos++;}
   void Expect(char c){Space();if(pos>=text.Length||text[pos++]!=c)throw new FormatException();}
   string Str(){Space();int start=pos;Expect('"');bool end=false;while(pos<text.Length){char c=text[pos++];if(c=='"'){end=true;break;}if(c<32)throw new FormatException();if(c=='\\'){if(pos>=text.Length)throw new FormatException();char e=text[pos++];if(e=='u'){for(int i=0;i<4;i++)if(pos>=text.Length||!Uri.IsHexDigit(text[pos++]))throw new FormatException();}else if("\"\\/bfnrt".IndexOf(e)<0)throw new FormatException();}}if(!end)throw new FormatException();return JsonUtility.FromJson<Quoted>("{\"value\":"+text.Substring(start,pos-start)+"}").value;}
   object Value(int depth){if(depth>5)throw new FormatException();Space();if(pos>=text.Length)throw new FormatException();if(text[pos]=='{'){pos++;var result=new Dictionary<string,object>();Space();if(pos<text.Length&&text[pos]=='}'){pos++;return result;}while(true){string key=Str();Expect(':');if(result.ContainsKey(key))throw new FormatException();result.Add(key,Value(depth+1));Space();if(pos<text.Length&&text[pos]=='}'){pos++;return result;}Expect(',');}}
    if(text[pos]=='"')return Str();int start=pos;while(pos<text.Length&&",} \r\n\t".IndexOf(text[pos])<0)pos++;string token=text.Substring(start,pos-start);if(token=="true")return true;if(token=="false")return false;if(token=="null")return null;if(!Regex.IsMatch(token,@"^-?(0|[1-9][0-9]*)(\.[0-9]+)?([eE][+-]?[0-9]+)?$"))throw new FormatException();double n=double.Parse(token,CultureInfo.InvariantCulture);if(double.IsNaN(n)||double.IsInfinity(n))throw new FormatException();return n;
   }
   public Dictionary<string,object> Read(){var root=Value(0) as Dictionary<string,object>;Space();if(root==null||pos!=text.Length)throw new FormatException();return root;}
  }
  public static bool Parse(string json,out Dictionary<string,object> fields,out int revision){fields=null;revision=0;try{var root=new Reader(json).Read();var data=(Dictionary<string,object>)root["data"];var values=(Dictionary<string,object>)data["settings"];object version=data["revision"];if(!(version is double))return false;double n=(double)version;if(n<0||n>int.MaxValue||n!=Math.Floor(n)||values.Count>6)return false;foreach(var p in values)ProfileSettingsSync.Validate(p.Key,p.Value);fields=values;revision=(int)n;return true;}catch{return false;}}
  public static string Store(IDictionary<string,object> fields){var r=new ProfileSettingsSync.Request(0,ProfileSettingsSync.Operation.Patch,0,new Dictionary<string,object>(fields));return "{\"data\":{"+r.Body().Substring(1).Replace("\"expected_revision\"","\"revision\"").Replace("\"changed_fields\"","\"settings\"")+"}";}
 }
}
