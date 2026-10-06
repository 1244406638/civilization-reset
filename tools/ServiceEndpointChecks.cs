using System;
using System.Collections;
using System.Reflection;
using CivilizationReset;
using UnityEngine;
public static class ServiceEndpointChecks
{
    static void Check(bool ok,string m){if(!ok)throw new Exception(m);}
    public static void Run(){
        string origin,url;
        Check(ServiceEndpoint.TryNormalize("http://127.0.0.1:8787/",true,out origin)&&origin=="http://127.0.0.1:8787","Editor compatibility");
        Check(ServiceEndpoint.TryNormalize("https://api.example.com/",false,out origin)&&ServiceEndpoint.TryCombine(origin,"/character/operation-status",out url)&&url=="https://api.example.com/character/operation-status","HTTPS route");
        foreach(var value in new[]{null,""," https://api.example.com","http://api.example.com","http://127.0.0.1:8787","https://localhost","https://127.0.0.1","https://[::1]","https://0.0.0.0","https://[::]","https://user:password@api.example.com","https://api.example.com/path","https://api.example.com/path/..","https://api.example.com?","https://api.example.com#","https://api.example.com:0","https://api.example.com\\evil"})Check(!ServiceEndpoint.TryNormalize(value,false,out origin),"Invalid player origin accepted");
        foreach(var path in new[]{"https://other.example.com","//other.example.com","/../login","/a?token=x","/a#b","/a%2fb",""})Check(!ServiceEndpoint.TryCombine("https://api.example.com",path,out url),"Unsafe route accepted");
        Check(ServiceEndpoint.TryUrl("/servers",out url)&&url=="http://127.0.0.1:8787/servers","Default editor config not loaded");
        var flags=BindingFlags.Static|BindingFlags.NonPublic;typeof(ServiceEndpoint).GetField("origin",flags).SetValue(null,null);
        Check(!ServiceEndpoint.TryUrl("/servers",out url),"Missing cached config fell back");
        var go=new GameObject("Endpoint failure");var character=go.AddComponent<CharacterPage>();bool called=false;Action<long,string> result=(code,body)=>{Check(code==0&&body==null,"Configuration failure reported success");called=true;};
        var request=(IEnumerator)typeof(CharacterPage).GetMethod("Request",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(character,new object[]{"/character/context","{}",result});Check(!request.MoveNext()&&called,"Character configuration failure did not short circuit");
        called=false;var training=go.AddComponent<TrainingPage>();request=(IEnumerator)typeof(TrainingPage).GetMethod("Send",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(training,new object[]{"/training/open","{}",result});Check(!request.MoveNext()&&called,"Training configuration failure did not short circuit");
        called=false;var tutorial=go.AddComponent<TutorialEntryPage>();request=(IEnumerator)typeof(TutorialEntryPage).GetMethod("Send",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(tutorial,new object[]{"/lobby/open","{}",result});Check(!request.MoveNext()&&called,"Lobby configuration failure did not short circuit");
        UnityEngine.Object.DestroyImmediate(go);Debug.Log("Service endpoint PASS: environment/origin validation, safe routes, default config, invalid-config callbacks without network");
    }
}
