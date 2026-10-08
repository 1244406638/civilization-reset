using UnityEngine;
using UnityEngine.UI;
namespace CivilizationReset
{
    public sealed class BootTextSpacing : BaseMeshEffect
    {
        public float Spacing, Skew;
        public bool Centered=true;
        // Opt-in for UI01 single-line SVG labels; other pages retain their layout.
        public bool AlignBaseline;
        public float BaselineFromTop;
        public override void ModifyMesh(VertexHelper vh)
        {
            if(!IsActive())return;
            int count=vh.currentVertCount/4;
            float offset=Centered?(count-1)*Spacing*.5f:0;
            float shear=Mathf.Tan(-Skew*Mathf.Deg2Rad);
            float shift=0,baseline=0;
            if(AlignBaseline&&count>0){
                var label=GetComponent<Text>();
                if(label&&label.font&&!string.IsNullOrEmpty(label.text)&&!char.IsWhiteSpace(label.text[0])){
                    float unit=label.pixelsPerUnit;
                    int size=Mathf.Max(1,Mathf.RoundToInt(label.fontSize*unit));
                    label.font.RequestCharactersInTexture(label.text,size,label.fontStyle);
                    CharacterInfo glyph;
                    if(label.font.GetCharacterInfo(label.text[0],out glyph,size,label.fontStyle)){
                        float top=float.NegativeInfinity;
                        for(int j=0;j<4;j++){var point=new UIVertex();vh.PopulateUIVertex(ref point,j);top=Mathf.Max(top,point.position.y);}
                        baseline=label.rectTransform.rect.yMax-BaselineFromTop;
                        shift=baseline-(top-glyph.maxY/unit);
                    }
                }
            }
            for(int i=0;i<vh.currentVertCount;i++){
                var v=new UIVertex();vh.PopulateUIVertex(ref v,i);
                v.position.y+=shift;
                v.position.x+=(i/4)*Spacing-offset+(v.position.y-baseline)*shear;
                vh.SetUIVertex(v,i);
            }
        }
    }
}
