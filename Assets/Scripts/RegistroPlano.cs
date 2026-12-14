// Verificación óptica del dibujo, independiente de las coordenadas de Unity.
// Se estima una homografía entre la plantilla y la luminancia de la cámara.
// Solo los datos de referencia (el JPG del proyecto) están en Resources.
using System;

internal sealed class RegistroPlano
{
    // Coordenadas centradas, en unidades de ancho impreso.
    internal struct H
    {
        public float a,b,x,c,d,y,p,q;
        public static H Inicial(float x,float y,float ancho,float angulo)
        {
            float u=ancho*(float)Math.Cos(angulo),v=ancho*(float)Math.Sin(angulo);
            return new H{x=x,y=y,a=u,b=-v,c=v,d=u};
        }
        public void Ajustar(float[] s)
        {
            // Composición de dos homografías, con normalización en el centro.
            float tx=s[0],ty=s[1],aa=1+s[2],bb=s[3],cc=s[4],dd=1+s[5],pp=s[6],qq=s[7];
            float k=1f/(1f+p*tx+q*ty);
            this=new H{
                a=(a*aa+b*cc+x*pp)*k,b=(a*bb+b*dd+x*qq)*k,x=(a*tx+b*ty+x)*k,
                c=(c*aa+d*cc+y*pp)*k,d=(c*bb+d*dd+y*qq)*k,y=(c*tx+d*ty+y)*k,
                p=(p*aa+q*cc+pp)*k,q=(p*bb+q*dd+qq)*k
            };
        }
        // Una dirección en el plano de la hoja es perpendicular al rayo
        // central. La mayor escala sobre ese plano evita confundir un giro
        // lateral del papel con un aumento de la distancia.
        public float Profundidad(float fx,float fy,float ox,float oy,float metros)
        {
            float u=(x-ox)/fx,v=(y-oy)/fy,k=1f/(u*u+v*v+1);
            float ax=(a-p*x)/fx,ay=(c-p*y)/fy,bx=(b-q*x)/fx,by=(d-q*y)/fy;
            float l=u*ax+v*ay,m=u*bx+v*by;
            float xx=ax*ax+ay*ay-l*l*k,xy=ax*bx+ay*by-l*m*k,yy=bx*bx+by*by-m*m*k;
            float disc=(float)Math.Sqrt((xx-yy)*(xx-yy)+4*xy*xy);
            float sigma=(float)Math.Sqrt(.5f*(xx+yy+disc));
            return sigma>0 ? metros/sigma : 0;
        }
        public float Ancho => (float)Math.Sqrt((a-x*p)*(a-x*p)+(c-y*p)*(c-y*p));
        public bool Valida(int w,int h)
        {
            float ax=a-x*p,ay=c-y*p,bx=b-x*q,by=d-y*q;
            float u=ax*ax+ay*ay,v=bx*bx+by*by,det=ax*by-ay*bx;
            return x>0 && y>0 && x<w-1 && y<h-1 && ax>10 && by>10 &&
                   u>23*23 && v>23*23 && u<w*w*1.7f && v<w*w*1.7f &&
                   u>.25f*v && v>.25f*u && det>0 && det*det>.50f*u*v &&
                   Math.Abs(p)+Math.Abs(q)<.95f;
        }
    }

    // Los gradientes de la plantilla y su pseudoinversa se calculan una vez.
    sealed class Nivel
    {
        public readonly int n,ancho;
        public readonly float[] u,v,t,inv;
        public Nivel(byte[] bytes,int offset,int w)
        {
            int h=w*17/24,paso=w>=96?2:1;
            ancho=w;
            n=((w-2+paso-1)/paso)*((h-2+paso-1)/paso);
            u=new float[n];v=new float[n];t=new float[n];inv=new float[n*8];
            double[,] m=new double[8,16];
            int i=0;
            double sum=0,sum2=0;
            for(int j=1;j<h-1;j+=paso)
            for(int k=1;k<w-1;k+=paso,i++)
            {
                int z=offset+j*w+k;
                float x=u[i]=(k+.5f)/w-.5f,y=v[i]=(j+.5f-h*.5f)/w;
                float l=t[i]=bytes[z];sum+=l;sum2+=l*l;
                float dx=(bytes[z+1]-bytes[z-1])*w*.5f,dy=(bytes[z+w]-bytes[z-w])*w*.5f;
                int b=i*8;
                inv[b]=dx;inv[b+1]=dy;inv[b+2]=dx*x;inv[b+3]=dx*y;
                inv[b+4]=dy*x;inv[b+5]=dy*y;
                inv[b+6]=-x*(dx*x+dy*y);inv[b+7]=-y*(dx*x+dy*y);
                for(int r=0;r<8;r++)for(int c=0;c<8;c++)m[r,c]+=inv[b+r]*inv[b+c];
            }
            double media=sum/n;
            float desv=(float)Math.Sqrt(sum2/n-media*media);
            for(i=0;i<8;i++){m[i,i]+=1e-5*m[0,0];m[i,i+8]=1;}
            for(i=0;i<8;i++)
            {
                double diag=m[i,i];
                if(!(diag>1e-8 && desv>1))throw new ArgumentException("Plantilla sin detalle");
                for(int j=0;j<16;j++)m[i,j]/=diag;
                for(int r=0;r<8;r++)if(i!=r)
                {
                    double f=m[r,i];
                    for(int j=0;j<16;j++)m[r,j]-=f*m[i,j];
                }
            }
            float[] tmp=new float[8];
            for(i=0;i<n;i++)
            {
                t[i]=(t[i]-(float)media)/desv;
                for(int j=0;j<8;j++)
                {
                    double s=0;
                    for(int r=0;r<8;r++)s+=m[j,r+8]*inv[8*i+r];
                    tmp[j]=(float)s*desv;
                }
                Array.Copy(tmp,0,inv,i*8,8);
            }
        }
    }

    readonly Nivel[] niveles;
    readonly float[] paso=new float[8], muestras=new float[2048];
    int w,h,stride;
    int[] integral;
    public RegistroPlano(byte[] referencia)
    {
        if(referencia==null || referencia.Length!=8568)throw new ArgumentException("Plantilla del portal no válida");
        Plantilla(referencia);
        niveles=new[]{new Nivel(referencia,0,24),new Nivel(referencia,408,48),new Nivel(referencia,2040,96)};
    }
    public void Preparar(byte[] y,int ancho,int alto)
    {
        w=ancho;h=alto;stride=w+1;
        int len=stride*(h+1);
        if(integral==null || integral.Length!=len)integral=new int[len];
        for(int j=0,z=0;j<h;j++)
        {
            int s=0,i=(j+1)*stride+1;
            for(int k=0;k<w;k++,i++,z++)
            {
                s+=y[z];integral[i]=s+integral[i-stride];
            }
        }
    }

    // Muestreo de área con interpolación subpíxel.
    float Caja(int i,int dz,int dh)
    {
        return integral[i]+integral[i+dz+dh]-integral[i+dz]-integral[i+dh];
    }
    float Paso(Nivel n,H a)
    {
        int lado=Math.Max(1,(int)(a.Ancho/n.ancho+.5f));
        float borde=(lado-1)*.5f;
        int dh=lado*stride;
        float sum=0,sum2=0,prod=0;
        for(int i=0;i<n.n;i++)
        {
            float u=n.u[i],v=n.v[i],k=1f/(1+a.p*u+a.q*v);
            float x=(a.a*u+a.b*v+a.x)*k-borde,y=(a.c*u+a.d*v+a.y)*k-borde;
            if(!(x>=0 && y>=0 && x<w-lado && y<h-lado))return -1;
            int ix=(int)x,iy=(int)y,z=ix+iy*stride;
            float dx=x-ix,dy=y-iy;
            float arriba=(1-dx)*Caja(z,lado,dh)+dx*Caja(z+1,lado,dh);
            float abajo=(1-dx)*Caja(z+stride,lado,dh)+dx*Caja(z+stride+1,lado,dh);
            float l=muestras[i]=((1-dy)*arriba+dy*abajo)/(lado*lado);
            sum+=l;sum2+=l*l;prod+=n.t[i]*l;
        }
        float media=sum/n.n,v2=sum2/n.n-media*media;
        if(v2<36f)return -1;
        float k0=1f/(float)Math.Sqrt(v2);
        Array.Clear(paso,0,8);
        for(int i=0,z=0;i<n.n;i++)
        {
            float error=n.t[i]-(muestras[i]-media)*k0;
            for(int r=0;r<8;r++)paso[r]+=n.inv[z++]*error;
        }
        return prod*k0/n.n;
    }
    public bool Ajustar(H inicio,out H final,out float confianza)
    {
        final=inicio;confianza=0;
        if(!inicio.Valida(w,h))return false;
        int ultimo=inicio.Ancho>=105?2:1;
        for(int nivel=0;nivel<=ultimo;nivel++)
        {
            H actual=final;
            float mejor=0;
            for(int iter=0;iter<(nivel==0?9:6);iter++)
            {
                float c=Paso(niveles[nivel],actual);
                if(c<.25f || c<mejor-.04f)break;
                if(c>mejor){mejor=c;final=actual;}
                if(c>.9985f)break;
                float factor=nivel==0 ? .72f : .85f;
                for(int j=0;j<8;j++)paso[j]*=factor;
                actual.Ajustar(paso);
                if(!actual.Valida(w,h))break;
            }
            if(mejor<.55f)return false;
            confianza=mejor;
        }
        return confianza>=.77f && final.Ancho>inicio.Ancho*.64f && final.Ancho<inicio.Ancho*1.52f;
    }
    // Búsqueda global sin depender de la pose anterior de ARCore. Comparamos
    // bloques del dibujo en varias escalas y verificamos las mejores hipótesis
    // con la misma homografía que se usa para el seguimiento fino.
    readonly int[] cajas=new int[96];
    readonly float[] tonos=new float[96];
    readonly H[] opciones=new H[6];
    readonly float[] puntuacion=new float[6];
    void Plantilla(byte[] referencia)
    {
        float suma=0,var=0;
        for(int i=0;i<96;i++)
        {
            int z=408+4*(i%12)+(4*(i/12)+1)*48;
            float v=0;
            for(int j=0;j<4;j++)for(int k=0;k<4;k++)v+=referencia[z+j*48+k];
            tonos[i]=v/16;
            suma+=tonos[i];var+=tonos[i]*tonos[i];
        }
        float desv=(float)Math.Sqrt(var-suma*suma/96);
        for(int i=0;i<96;i++)tonos[i]=(tonos[i]-suma/96)/desv;
    }
    public bool Explorar(out H vista)
    {
        vista=default;
        Array.Clear(puntuacion,0,6);
        for(int largo=32;largo<Math.Min(w,250);largo=(int)(largo*1.16f+1))
        {
            int paso=Math.Max(2,largo/15),lado=(largo+6)/12,alto=(largo*2+1)/3;
            int dh=lado*stride;
            for(int i=0;i<96;i++)
                cajas[i]=((i%12)*largo+5)/12+stride*((i/12*largo+5)/12);
            for(int y=0;y+alto+1<h;y+=paso)
            for(int x=0;x+largo+1<w;x+=paso)
            {
                int b=y*stride+x;
                // Centro de la cara oscuro, franja superior oscura, fondo claro.
                float claro=Caja(b+cajas[53],lado,dh)+Caja(b+cajas[77],lado,dh);
                if(claro<2*Caja(b+cajas[50],lado,dh)+20*lado*lado ||
                   claro<2*Caja(b+cajas[6],lado,dh)+24*lado*lado)continue;
                float suma=0,var=0,corr=0;
                for(int i=0;i<96;i++)
                {
                    float v=Caja(b+cajas[i],lado,dh);
                    corr+=tonos[i]*v;suma+=v;var+=v*v;
                }
                var-=suma*suma/96;
                if(var<6000*lado*lado*lado*lado || corr<=0 || corr*corr<.215f*var)continue;
                float score=corr*corr/var;
                int j=5;
                if(score<=puntuacion[j])continue;
                while(j>0 && score>puntuacion[j-1])
                {
                    puntuacion[j]=puntuacion[j-1];opciones[j]=opciones[j-1];j--;
                }
                puntuacion[j]=score;opciones[j]=H.Inicial(x+(largo-1)*.5f,y+(alto-1)*.5f,largo,0);
            }
        }
        for(int i=0;i<6 && puntuacion[i]>0;i++)
            if(Ajustar(opciones[i],out vista,out _))return true;
        return false;
    }
}
