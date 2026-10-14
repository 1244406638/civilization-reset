using System;
using System.IO;
using CivilizationReset;
using UnityEngine;
using UnityEngine.UI;
public static class WorldProgressChecks {
 static int checks;
 static void Check(bool value,string why){if(!value)throw new Exception(why);checks++;}
 public static WorldProgress Fixture(){
  var names=new[]{"开天","补天与逐日","文明曙光","春秋战国","秦汉","三国","隋唐宋","元明清","近现代"};
  var eras=new WorldProgress.Era[9];for(int i=0;i<9;i++)eras[i]=new WorldProgress.Era{era_id="E"+i.ToString("000"),title=names[i],state=i==0?"published":i==1?"preparing":"locked",map_ids=i==0?new[]{"M001"}:new string[0]};
  return new WorldProgress{world_id="test-world",current_era_id="E000",content_state="preparing",updated_at="2026-10-11T00:00:00Z",total_points=5100,next_threshold=5000,revision=3,eras=eras,opened_maps=new[]{"M001"},next_story_preview="补天与逐日 · 内容筹备中",recent_contributions=new[]{new WorldProgress.Contribution{match_id="test",points=3}}};
 }
 public static void Run(){
  if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/ui05-visual-check/"))throw new Exception("Isolated project required");
  var data=Fixture();var value=data.Campaign("test-world");Check(value!=null&&value.Valid(),"9 stages valid");Check(value.recent_contribution==3,"recent allocation");Check(data.Campaign("foreign")==null,"world isolation");
  data.content_state="configuration_required";data.next_threshold=0;Check(data.Campaign("test-world").Valid(),"missing threshold is explicit");
  var json=JsonUtility.ToJson(data).Replace("\"next_threshold\":0","\"next_threshold\":null");Check(JsonUtility.FromJson<WorldProgress>(json).Campaign("test-world")!=null,"wire null threshold");
  var store=new LobbyCampaignStore();Check(store.Apply(value),"first revision");Check(!store.Apply(value),"same revision stable");
  foreach(float scale in new[]{1f,.65f}){Render(scale);Render(scale,true);}
  Debug.Log("FD19 WORLD PASS: "+checks+" checks, 12 era-page captures");
 }
 static void Render(float scale,bool development=false){
  var folder=Path.GetFullPath("../fd19-world");Directory.CreateDirectory(folder);
  var rt=new RenderTexture((int)(1920*scale),(int)(1080*scale),24);
  var camera=new GameObject("World QA camera",typeof(Camera)).GetComponent<Camera>();camera.orthographic=true;camera.targetTexture=rt;
  var root=new GameObject("World QA canvas",typeof(Canvas));var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;canvas.scaleFactor=scale;
  var content=new GameObject("Content",typeof(RectTransform)).GetComponent<RectTransform>();content.SetParent(root.transform,false);content.anchorMin=content.anchorMax=content.pivot=new Vector2(0,1);content.sizeDelta=new Vector2(1920,1080);
  var view=new LobbyView(content,Resources.Load<Font>("GameUI/PrototypeChinese"),evt=>{});
  try{view.Render("测试角色",1,"测试世界","appearance_female_01","skipped",false);var campaign=Fixture().Campaign("test-world");if(development){campaign.data_scope="development";campaign.current=0;campaign.target=0;campaign.release_state="configuration_required";campaign.current_era_name="开天（内测）";campaign.recent_contribution=0;foreach(var stage in campaign.stages)if(stage.zone_id!="E000")stage.state="configuration_required";}view.SetCampaign(campaign,null);view.Handle("GrowthRequested");
   for(int page=0;page<3;page++){
    var modal=content.Find("Lobby modal");var titles=modal.GetComponentsInChildren<Text>();bool found=false;foreach(var t in titles)if(t.text==(page==0?"开天":page==1?"秦汉":"近现代"))found=true;Check(found,"page exposes stage "+page);
    Canvas.ForceUpdateCanvases();camera.Render();var prior=RenderTexture.active;RenderTexture.active=rt;var png=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);png.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);png.Apply();File.WriteAllBytes(Path.Combine(folder,(development?"development-":"page-")+page+"-"+scale+".png"),png.EncodeToPNG());RenderTexture.active=prior;UnityEngine.Object.DestroyImmediate(png);
    modal.Find("Era page").GetComponent<Button>().onClick.Invoke();
   }
  }finally{view.Dispose();UnityEngine.Object.DestroyImmediate(root);rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(camera.gameObject);}
 }
}
