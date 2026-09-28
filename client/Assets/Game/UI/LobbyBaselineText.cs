using UnityEngine;
using UnityEngine.UI;

namespace CivilizationReset
{
    // SVG positions text by baseline, whereas uGUI normally positions a line box.
    public sealed class LobbyBaselineText : Text
    {
        public float contentWidth;
        public void SetContent(string value)
        {
            value=value??"";
            if(contentWidth>0&&font){
                font.RequestCharactersInTexture(value+"…",fontSize,fontStyle);
                CharacterInfo glyph;float width=0;
                foreach(char c in value){if(font.GetCharacterInfo(c,out glyph,fontSize,fontStyle))width+=glyph.advance;}
                if(width>contentWidth){
                    font.GetCharacterInfo('…',out glyph,fontSize,fontStyle);float remaining=contentWidth-glyph.advance;int length=0;
                    foreach(char c in value){if(font.GetCharacterInfo(c,out glyph,fontSize,fontStyle))remaining-=glyph.advance;if(remaining<0)break;length++;}
                    value=value.Substring(0,length)+"…";
                }
            }
            text=value;
        }
        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            // Dynamic Text rasterizes at the canvas scale, not the logical fontSize.
            // Request that exact glyph before generating the mesh so a missing atlas
            // entry cannot silently skip baseline alignment after a canvas resize.
            float unit=pixelsPerUnit;
            int rasterSize=Mathf.Max(1,Mathf.RoundToInt(fontSize*unit));
            if(font&&!string.IsNullOrEmpty(text))font.RequestCharactersInTexture(text,rasterSize,fontStyle);
            base.OnPopulateMesh(vertices);
            if(vertices.currentVertCount<4||string.IsNullOrEmpty(text)||char.IsWhiteSpace(text[0]))return;
            CharacterInfo glyph;
            if(!font.GetCharacterInfo(text[0],out glyph,rasterSize,fontStyle))return;
            var vertex=new UIVertex();float top=float.NegativeInfinity;
            for(int i=0;i<4;i++){vertices.PopulateUIVertex(ref vertex,i);top=Mathf.Max(top,vertex.position.y);}
            float baseline=top-glyph.maxY/unit;
            for(int i=0;i<vertices.currentVertCount;i++){vertices.PopulateUIVertex(ref vertex,i);vertex.position.y-=baseline;vertices.SetUIVertex(vertex,i);}
        }
    }
}
