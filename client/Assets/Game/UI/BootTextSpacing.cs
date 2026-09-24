using UnityEngine;
using UnityEngine.UI;
namespace CivilizationReset
{
    public sealed class BootTextSpacing : BaseMeshEffect
    {
        public float Spacing, Skew;
        public bool Centered=true;
        public override void ModifyMesh(VertexHelper vh)
        {
            if(!IsActive())return;
            int count=vh.currentVertCount/4;
            float offset=Centered?(count-1)*Spacing*.5f:0;
            float shear=Mathf.Tan(-Skew*Mathf.Deg2Rad);
            for(int i=0;i<vh.currentVertCount;i++){
                var v=new UIVertex();vh.PopulateUIVertex(ref v,i);
                v.position.x+=(i/4)*Spacing-offset+v.position.y*shear;
                vh.SetUIVertex(v,i);
            }
        }
    }
}
