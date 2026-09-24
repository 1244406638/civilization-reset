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
    public sealed class BootReadableGradient : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;
            float[] stops={0,.22f,.8f,1};float[] alpha={0,.76f,.76f,0};
            for(int i=0;i<4;i++){
                float x=r.xMin+r.width*stops[i];var c=new Color(1,1,1,alpha[i]);
                vh.AddVert(new Vector3(x,r.yMin),c,Vector2.zero);vh.AddVert(new Vector3(x,r.yMax),c,Vector2.one);
                if(i>0){int k=2*i;vh.AddTriangle(k-2,k-1,k);vh.AddTriangle(k,k-1,k+1);}
            }
        }
    }
}
