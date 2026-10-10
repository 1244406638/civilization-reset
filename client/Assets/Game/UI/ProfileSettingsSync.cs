using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
namespace CivilizationReset {
    // One instance per authenticated account. Transport callbacks must return the request id.
    // Runtime adapters subscribe to LocalChanged; this class never changes gameplay or audio by itself.
    public sealed class ProfileSettingsSync {
        public enum Operation { Read, Patch }
        public sealed class Request {
            public long Id {get;private set;} public Operation Kind {get;private set;}
            public int Revision {get;private set;}
            readonly Dictionary<string,object> values;
            internal Request(long id,Operation kind,int revision,Dictionary<string,object> fields){Id=id;Kind=kind;Revision=revision;values=new Dictionary<string,object>(fields);}
            public Dictionary<string,object> ChangedFields {get{return new Dictionary<string,object>(values);}}
            public string Body(){
                if(Kind==Operation.Read)return null;
                var b=new StringBuilder("{\"expected_revision\":").Append(Revision).Append(",\"changed_fields\":{");bool comma=false;
                foreach(var pair in values){if(comma)b.Append(',');comma=true;b.Append('"').Append(pair.Key).Append("\":");
                    if(pair.Value is string)b.Append('"').Append((string)pair.Value).Append('"');
                    else if(pair.Value is bool)b.Append((bool)pair.Value?"true":"false");
                    else b.Append(Convert.ToDouble(pair.Value,CultureInfo.InvariantCulture).ToString("R",CultureInfo.InvariantCulture));}
                return b.Append("}}").ToString();
            }
        }
        readonly Dictionary<string,object> local=new Dictionary<string,object>(),pending=new Dictionary<string,object>();
        Dictionary<string,object> batch;long serial;Request active;double changedAt;int revision;bool known,failed,retryRead;int conflicts;
        public event Action<string,object> LocalChanged;
        public string Status {get;private set;}="等待读取";
        public bool HasPending {get{return pending.Count>0||batch!=null;}}
        public Dictionary<string,object> Local {get{return new Dictionary<string,object>(local);}}
        public ProfileSettingsSync(IDictionary<string,object> current=null){if(current!=null)foreach(var p in current){Validate(p.Key,p.Value);local[p.Key]=p.Value;}}
        public static void Validate(string key,object value){
            if(key=="music_volume"||key=="effects_volume"){
                if(!(value is float||value is double||value is int))throw new ArgumentException("volume type");
                double n=Convert.ToDouble(value,CultureInfo.InvariantCulture);if(double.IsNaN(n)||double.IsInfinity(n)||n<0||n>1)throw new ArgumentException("volume range");return;
            }
            if(key=="vibration"&&value is bool)return;
            string text=value as string;
            if(key=="quality"&&(text=="low"||text=="standard"||text=="high"))return;
            if(key=="text_size"&&(text=="standard"||text=="large"))return;
            if(key=="control_layout"&&(text=="default"||text=="left_handed"))return;
            throw new ArgumentException("unsupported setting");
        }
        static bool Equal(object a,object b){if(a is string||a is bool)return Equals(a,b);return b!=null&&!(b is string)&&!(b is bool)&&Convert.ToDouble(a)==Convert.ToDouble(b);}
        public void Change(string key,object value,double now){
            Validate(key,value);if(double.IsNaN(now)||double.IsInfinity(now))throw new ArgumentException("clock");
            object previous;if(local.TryGetValue(key,out previous)&&Equal(previous,value))return;
            local[key]=value;pending[key]=value;changedAt=now;Status="本机已修改，待保存";LocalChanged?.Invoke(key,value);
        }
        public Request Take(double now){
            if(active!=null||failed)return null;
            if(!known||retryRead){retryRead=false;Status="正在读取";return active=new Request(++serial,Operation.Read,0,new Dictionary<string,object>());}
            if(batch==null){if(pending.Count==0||now-changedAt<1)return null;batch=new Dictionary<string,object>(pending);pending.Clear();conflicts=0;}
            Status="正在保存";return active=new Request(++serial,Operation.Patch,revision,batch);
        }
        public bool Complete(long id,int status,IDictionary<string,object> fields,int newRevision){
            if(active==null||active.Id!=id)return false;var request=active;active=null;
            if(status==409&&request.Kind==Operation.Patch&&conflicts==0){conflicts++;retryRead=true;Status="版本冲突，重新读取";return true;}
            if(status!=200){Fail(status==401?"登录已过期，本机修改保留":"云端保存未完成，本机修改保留");return true;}
            var validated=new Dictionary<string,object>();
            try{if(fields==null||newRevision<0||fields.Count>6)throw new ArgumentException();foreach(var pair in fields){Validate(pair.Key,pair.Value);validated.Add(pair.Key,pair.Value);}
                if(known&&newRevision<revision)throw new ArgumentException("revision regressed");
                if(request.Kind==Operation.Patch)foreach(var pair in batch){object actual;if(!validated.TryGetValue(pair.Key,out actual)||!Equal(pair.Value,actual))throw new ArgumentException("write receipt mismatch");}
            }catch{Fail("设置回执无效，本机修改保留");return true;}
            revision=newRevision;known=true;
            // An in-flight write never overwrites a more recent local edit.
            foreach(var pair in validated){if(pending.ContainsKey(pair.Key)||(request.Kind==Operation.Read&&batch!=null&&batch.ContainsKey(pair.Key)))continue;
                object old;bool changed=!local.TryGetValue(pair.Key,out old)||!Equal(old,pair.Value);local[pair.Key]=pair.Value;if(changed)LocalChanged?.Invoke(pair.Key,pair.Value);}
            if(request.Kind==Operation.Patch)batch=null;
            Status=HasPending?"本机修改待保存":"已同步";return true;
        }
        void Fail(string message){failed=true;Status=message;}
        public Dictionary<string,object> Dirty {get{var result=batch==null?new Dictionary<string,object>():new Dictionary<string,object>(batch);foreach(var p in pending)result[p.Key]=p.Value;return result;}}
        public void RestoreDirty(IDictionary<string,object> fields){foreach(var p in fields)Validate(p.Key,p.Value);foreach(var p in fields){local[p.Key]=p.Value;pending[p.Key]=p.Value;}changedAt=0;}
        public void Retry(){if(active!=null)return;failed=false;retryRead=true;conflicts=0;Status="等待重试";}
        // Keep local dirty values for the same account; invalidate transport callbacks on page suspension.
        public void Cancel(){if(batch!=null){foreach(var p in batch)if(!pending.ContainsKey(p.Key))pending[p.Key]=p.Value;batch=null;}active=null;serial++;known=false;failed=false;retryRead=false;conflicts=0;Status="已暂停，修改保留";}
    }
}
