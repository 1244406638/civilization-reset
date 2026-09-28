using UnityEngine;
using UnityEngine.UI;

namespace CivilizationReset
{
    [RequireComponent(typeof(RectTransform), typeof(CanvasRenderer))]
    public sealed class TrainingDangerCircle : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r=rectTransform.rect;
            var center=r.center;
            mesh.AddVert(center,color,Vector2.zero);
            for(int i=0;i<=64;i++)
            {
                float angle=i*Mathf.PI*2/64;
                mesh.AddVert(center+new Vector2(Mathf.Cos(angle)*r.width/2,Mathf.Sin(angle)*r.height/2),color,Vector2.zero);
                if(i>0)mesh.AddTriangle(0,i,i+1);
            }
        }
    }
}
