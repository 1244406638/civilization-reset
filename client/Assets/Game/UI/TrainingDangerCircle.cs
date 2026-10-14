using UnityEngine;
using UnityEngine.UI;

namespace CivilizationReset
{
    [RequireComponent(typeof(RectTransform), typeof(CanvasRenderer))]
    public sealed class TrainingDangerCircle : MaskableGraphic
    {
        private float heading,degrees=360;
        public void SetSector(float aimX,float aimY,float arc)
        {
            float next=Mathf.Atan2(-aimY,aimX);
            if(Mathf.Approximately(next,heading)&&Mathf.Approximately(arc,degrees))return;
            heading=next;degrees=Mathf.Clamp(arc,1,360);SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r=rectTransform.rect;
            var center=r.center;
            mesh.AddVert(center,color,Vector2.zero);
            for(int i=0;i<=64;i++)
            {
                float angle=heading+(i/64f-.5f)*degrees*Mathf.Deg2Rad;
                mesh.AddVert(center+new Vector2(Mathf.Cos(angle)*r.width/2,Mathf.Sin(angle)*r.height/2),color,Vector2.zero);
                if(i>0)mesh.AddTriangle(0,i,i+1);
            }
        }
    }
}
