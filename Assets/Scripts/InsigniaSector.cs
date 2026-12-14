using UnityEngine;
using UnityEngine.UI;

// Ilustración de la portada. Una sola malla de UI, sin cámara ni objetos de RA.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class InsigniaSector : MaskableGraphic
{
    protected override void Awake()
    {
        base.Awake();
        useLegacyMeshGeneration=false;
    }
    static Vector2 Polar(float r, float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;

    static void Franja(VertexHelper vh, float radio, float ancho, float inicio, float arco, Color c, Color borde, int n)
    {
        for (int i=0; i<=n; ++i)
        {
            float a=inicio+arco*i/n;
            int k=vh.currentVertCount;
            vh.AddVert(Polar(radio,a),c,Vector2.zero);
            vh.AddVert(Polar(radio+ancho,a),borde,Vector2.zero);
            if(i==0) continue;
            vh.AddTriangle(k-2,k-1,k);
            vh.AddTriangle(k,k-1,k+1);
        }
    }

    static void Elipse(VertexHelper vh, Vector2 centro, float w, float h, float grados, Color c)
    {
        int k=vh.currentVertCount;
        vh.AddVert(centro,c,Vector2.zero);
        Quaternion q=Quaternion.Euler(0,0,grados);
        for(int i=0;i<=36;i++)
        {
            Vector2 p=Polar(1,i*Mathf.PI/18);
            vh.AddVert(centro+(Vector2)(q*new Vector3(p.x*w,p.y*h,0)),c,Vector2.zero);
            if(i!=0) vh.AddTriangle(k,k+i,k+i+1);
        }
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Color menta=new Color32(99,255,194,255), hielo=new Color32(78,209,255,255);
        Color violeta=new Color32(147,111,255,255), fondo=new Color32(7,20,42,255);
        float vuelta=2*Mathf.PI;
        Franja(vh,1,273,0,vuelta,new Color32(22,100,163,235),new Color32(17,62,122,0),112);
        for(int i=0;i<97;i++)
        {
            var p=Polar(95+(i*43)%173,i*2.39996f);
            float d=i%5==0?1.7f:.9f;
            Elipse(vh,p,d,d,0,new Color32(184,229,255,(byte)(70+(i*51)%172)));
        }
        for(int i=0;i<3;i++)
        {
            float r=112+33*i;
            Color c=i==0?menta:i==1?violeta:hielo;
            int segmentos=12+i*6;
            for(int j=0;j<segmentos;j++)
            {
                float a=vuelta*j/segmentos+.21f*i;
                float l=vuelta/segmentos*(j%4==0?.45f:.85f);
                Franja(vh,r,i==1?10:6,a,l,c,c,12);
                Color fade=c;fade.a=0;
                Franja(vh,r-20,20,a,l,fade,c*.4f,12);
            }
        }
        for(int i=0;i<96;i++)
        {
            Color c=i%4==0?hielo:new Color32(74,123,171,194);
            Franja(vh,194,i%4==0?12:5,i*vuelta/96,.011f,c,c,2);
        }
        Franja(vh,213,1.5f,0,vuelta,new Color32(34,78,120,255),new Color32(31,76,115,255),140);
        for(int j=0;j<4;j++)
        {
            float t=Mathf.PI*.5f*j;
            Franja(vh,212,4,t-.15f,.3f,menta,menta,10);
            Franja(vh,224,13,t-.008f,.016f,menta,menta,2);
        }
        Elipse(vh,Vector2.zero,98,98,0,fondo);
        Elipse(vh,new Vector2(0,9),68,59,0,menta);
        Elipse(vh,new Vector2(0,-22),47,46,0,menta);
        foreach(int s in new[]{-1,1})
        {
            Elipse(vh,new Vector2(32*s,4),23,12,31*s,fondo);
            Elipse(vh,new Vector2(36*s,9),5,3,31*s,hielo);
            Elipse(vh,new Vector2(6*s,-28),2,4,12*s,fondo);
        }
        Elipse(vh,new Vector2(0,-44),13,2,0,fondo);
    }
}
