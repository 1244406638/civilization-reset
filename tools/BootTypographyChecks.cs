using System;
using System.IO;
using CivilizationReset;
using UnityEngine;
using UnityEngine.UI;
public static class BootTypographyChecks
{
    static void Require(bool value,string message){if(!value)throw new Exception(message);}
    public static void Run(){
        foreach(bool prefab in new[]{false,true})foreach(int width in new[]{1920,1280})Render(prefab,width);
        Debug.Log("UI01 TYPOGRAPHY PASS: dynamic/prefab x 2 scales; rendered baseline, original skew, upright body, hit regions, reference gradient/weight and separate entry press feedback");
    }
    static void Render(bool prefab,int width){
        int height=width*9/16;
        var cameraObject=new GameObject("Typography camera",typeof(Camera));var camera=cameraObject.GetComponent<Camera>();
        camera.orthographic=true;camera.orthographicSize=height/2f;camera.clearFlags=CameraClearFlags.SolidColor;
        var target=new RenderTexture(width,height,24);camera.targetTexture=target;
        var root=new GameObject("Typography canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
        var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;
        var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ConstantPixelSize;scaler.scaleFactor=width/1920f;
        var go=prefab?UnityEngine.Object.Instantiate(Resources.Load<GameObject>("UI01/BootPage")):new GameObject("Dynamic boot",typeof(RectTransform),typeof(BootPage));
        go.transform.SetParent(root.transform,false);var rect=go.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
        Canvas.ForceUpdateCanvases();var page=go.GetComponent<BootPage>();page.Initialize(Resources.Load<Font>("GameUI/PrototypeChinese"),null);page.RefreshLayout();
        Canvas.ForceUpdateCanvases();camera.Render();
        var layout=JsonUtility.FromJson<BootPage.Layout>(Resources.Load<TextAsset>("UI01/layout").text);int checkedLabels=0;
        foreach(var node in layout.nodes){
            if(node.baseline_y<=0)continue;var group=go.transform.Find(node.id);var label=group.GetComponentInChildren<Text>(true);if(!label)continue;
            var effect=label.GetComponent<BootTextSpacing>();Require(effect&&effect.AlignBaseline,node.id+" missing correction");
            Require(label.fontStyle==FontStyle.Normal,node.id+" synthetic style");Require(Mathf.Approximately(effect.Skew,node.id=="EnterLabel"?-10:0),node.id+" unexpected skew");
            var mesh=label.canvasRenderer.GetMesh();Require(mesh.vertexCount>=4,node.id+" empty mesh");
            label.font.RequestCharactersInTexture(label.text,Mathf.RoundToInt(label.fontSize*label.pixelsPerUnit),label.fontStyle);
            CharacterInfo glyph;Require(label.font.GetCharacterInfo(label.text[0],out glyph,Mathf.RoundToInt(label.fontSize*label.pixelsPerUnit),label.fontStyle),node.id+" missing glyph");
            float top=float.NegativeInfinity;for(int i=0;i<4;i++)top=Mathf.Max(top,mesh.vertices[i].y);
            float actual=top-glyph.maxY/label.pixelsPerUnit;
            float expected=label.rectTransform.rect.yMax-effect.BaselineFromTop;
            Require(Mathf.Abs(actual-expected)<1.1f,node.id+" baseline mismatch "+actual+" / "+expected);
            checkedLabels++;
        }
        Require(checkedLabels>=17,"Expected ready page label coverage");
        var hit=go.transform.Find("EnterButton").GetComponentInChildren<Button>().GetComponent<RectTransform>();Require(hit.rect.width==650&&hit.rect.height==164,"Entry hit changed");
        var gradient=go.GetComponentInChildren<BootReadableGradient>(true);
        Require(gradient.rectTransform.anchoredPosition==new Vector2(850,-596)&&gradient.rectTransform.sizeDelta==new Vector2(780,101),"Source gradient geometry");
        var gradientMesh=gradient.canvasRenderer.GetMesh();Require(gradientMesh.vertexCount==8,"Gradient stops");
        Require(Mathf.Abs(gradientMesh.colors32[2].a/255f-.76f)<.005f,"Gradient alpha");
        var caption=go.transform.Find("BrandTagline").GetComponentInChildren<Text>();Require(caption.font==Resources.Load<Font>("GameUI/LobbyChineseRegular"),"Preview caption weight");
        var button=go.transform.Find("EnterButton").GetComponentInChildren<Button>();var feedback=button.GetComponent<BootPressFeedback>();
        var entryText=go.transform.Find("EnterLabel").GetComponentInChildren<Text>().rectTransform;var origin=entryText.anchoredPosition;
        var pointer=new UnityEngine.EventSystems.PointerEventData(null);
        feedback.OnPointerDown(pointer);Require(entryText.anchoredPosition==origin+new Vector2(0,-2),"Separate entry label missed press");
        feedback.OnPointerUp(pointer);Require(entryText.anchoredPosition==origin,"Entry release moved label");
        feedback.OnPointerDown(pointer);feedback.OnPointerExit(pointer);Require(entryText.anchoredPosition==origin,"Entry exit moved label");
        button.interactable=false;feedback.OnPointerDown(pointer);Require(entryText.anchoredPosition==origin,"Disabled entry pressed");button.interactable=true;
        var prior=RenderTexture.active;RenderTexture.active=target;var image=new Texture2D(width,height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();
        File.WriteAllBytes(Path.GetFullPath("../ui01-typography-"+(prefab?"prefab":"dynamic")+"-"+width+".png"),image.EncodeToPNG());RenderTexture.active=prior;
        UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(root);camera.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(cameraObject);
    }
}
