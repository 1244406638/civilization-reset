using UnityEngine;
using UnityEngine.UI;
namespace CivilizationReset
{
    [RequireComponent(typeof(RectTransform), typeof(CanvasRenderer))]
    public sealed class BootReadableGradient : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;
            float[] stops={0,.12f,.88f,1};float[] alpha={0,.94f,.94f,0};
            for(int i=0;i<4;i++){
                float x=r.xMin+r.width*stops[i];var c=new Color(1,1,1,alpha[i]);
                vh.AddVert(new Vector3(x,r.yMin),c,Vector2.zero);vh.AddVert(new Vector3(x,r.yMax),c,Vector2.one);
                if(i>0){int k=2*i;vh.AddTriangle(k-2,k-1,k);vh.AddTriangle(k,k-1,k+1);}
            }
        }
    }
}
