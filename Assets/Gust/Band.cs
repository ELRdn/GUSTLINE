using UnityEngine;
using UnityEngine.UI;

namespace Gust
{
    // A racing stripe, or a segment of an arc for a guard or motion trail.
    public sealed class Band : MaskableGraphic
    {
        float skew, width, sweep;
        public void Shape(float slant, float stroke, float arc)
        {
            if (slant==skew && stroke==width && sweep==arc) return;
            skew=slant; width=stroke; sweep=arc;
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            if (width == 0)
            {
                vh.AddVert(new Vector2(r.xMin-skew,r.yMin),color,Vector2.zero);
                vh.AddVert(new Vector2(r.xMin+skew,r.yMax),color,Vector2.zero);
                vh.AddVert(new Vector2(r.xMax+skew,r.yMax),color,Vector2.zero);
                vh.AddVert(new Vector2(r.xMax-skew,r.yMin),color,Vector2.zero);
                vh.AddTriangle(0,1,2);
                vh.AddTriangle(2,3,0);
                return;
            }
            float radius = r.width*.5f;
            for (int i=0; i<=48; i++)
            {
                float a = Mathf.Deg2Rad*sweep*(i/48f-.5f);
                Vector2 v = new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                vh.AddVert(v*radius, color,Vector2.zero);
                vh.AddVert(v*(radius-width),color,Vector2.zero);
                if (i==0) continue;
                int k = i*2;
                vh.AddTriangle(k-2,k-1,k);
                vh.AddTriangle(k-1,k+1,k);
            }
        }
    }
}
