using System;
using System.IO;
using CivilizationReset;
public static class WishDraftChecks {
 static int count;
 static void Check(bool value){if(!value)throw new Exception("Wish draft check failed at "+count);count++;}
 public static void Run(){
  string dir=Path.Combine(Path.GetTempPath(),"cr-wish-qa-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
  try{
   var store=new WishDraftStore(dir,"https://qa.example|account-a");WishDraftStore.Record r;
   Check(store.Read(out r)&&r==null);Check(store.Save("草稿😀",2,null));Check(new WishDraftStore(dir,"https://qa.example|account-a").Read(out r)&&r.draft=="草稿😀"&&r.category==2);
   Check(new WishDraftStore(dir,"https://qa.example|account-b").Read(out r)&&r==null);Check(new WishDraftStore(dir,"https://other.example|account-a").Read(out r)&&r==null);
   string key=new string('a',32);Check(store.Save("草稿😀",2,key));Check(!store.Save("修改",2,key));Check(!store.Save("草稿😀",2,new string('b',32)));Check(!store.Save("草稿😀",2,null));Check(store.Read(out r)&&r.key==key&&r.draft=="草稿😀");
   Check(store.Clear());Check(store.Read(out r)&&r==null);
   var blocker=Path.Combine(dir,"file");File.WriteAllText(blocker,"blocked");Check(!new WishDraftStore(blocker,"scope").Save("草稿",0,null));
   Check(store.Save("草稿",0,null));string path=Directory.GetFiles(dir,"wish-draft-*.json")[0];File.WriteAllText(path,"{}");Check(!store.Read(out r));Check(!store.Save("覆盖",0,null));Check(File.ReadAllText(path)=="{}");
   Console.WriteLine("WISH DRAFT CHECK PASS "+count);
  }finally{string full=Path.GetFullPath(dir),temp=Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;if(!full.StartsWith(temp,StringComparison.OrdinalIgnoreCase))throw new Exception("Unsafe QA cleanup path");Directory.Delete(full,true);}
 }
}
