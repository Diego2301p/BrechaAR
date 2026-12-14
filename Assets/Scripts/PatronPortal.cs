// Brecha AR | Identificación secundaria de PosterPortal mediante puntos FAST,
// descriptores binarios y consenso geométrico. No abre el juego por sí sola.
// El patrón solo contiene rasgos del JPG de referencia, nunca imágenes del usuario.
public sealed class PatronPortal
{
    const int MaxP=330, MaxM=160, MaxR=5500;
    public int w,h;
    public byte[] y;
    int[] valor, gris;
    int[] anillo=new int[32], pares=new int[256];
    int[] xs=new int[MaxP],ys=new int[MaxP],fuerza=new int[MaxP];
    uint[] bits=new uint[MaxP*4], baseBits=new uint[MaxR*4];
    float[] u=new float[MaxR],v=new float[MaxR],escala=new float[MaxR];
    int[] mi=new int[MaxM],ri=new int[MaxM],dist=new int[MaxM];
    int puntos,coinciden,total;
    public float cx,cy,ancho,angulo;
    public int apoyo;
    // Firma normalizada del interior de PosterPortal.jpg (16 x 12). Permite
    // verificar un cartel oblicuo aun cuando ya no se distinguen las letras.
    static readonly int[] firma = {
        123,123,126,103,90,94,108,58,45,-74,0,67,67,-7,45,34,
        112,119,117,130,126,110,83,2,20,18,2,38,47,31,43,67,
        119,67,56,-58,38,123,96,-76,-14,7,27,25,16,16,103,58,
        119,40,-97,-103,-97,-25,119,-38,20,78,85,99,76,103,96,112,
        101,-49,-231,-364,-247,-58,90,43,0,-20,-18,-29,4,92,96,58,
        101,-67,-180,-173,-184,-83,90,25,36,47,65,56,63,45,130,65,
        87,-47,-162,-312,-182,-43,105,-20,25,58,54,45,69,83,110,72,
        117,-27,-52,-148,-56,7,128,-7,-36,-56,-83,-74,-81,128,112,121,
        103,47,-31,-65,-5,18,123,13,-16,-18,-45,-45,11,132,112,78,
        34,-38,-25,72,76,101,108,-7,-70,-49,49,117,117,132,132,27,
        -119,-121,-121,-135,-117,-88,-139,-132,-123,-123,-126,-67,7,7,-54,-137,
        -117,-121,-121,-141,-153,-153,-175,-164,-153,-157,-168,-159,-137,-121,-121,-130
    };
    int[] region,cola;
    float calidad;

    public void Preparar(int x,int alto)
    {
        if (x==w && alto==h) return;
        w=x; h=alto;
        y=new byte[w*h];
        valor=new int[w*h];
        gris=new int[w*h];
        region=new int[w*h];
        cola=new int[w*h];
        Inicializar();
    }
    static int Corto(byte[] d,int i) { return d[i]+(d[i+1]<<8); }
    public bool Cargar(byte[] datos)
    {
        if (datos==null || datos.Length%22!=0 || datos.Length>MaxR*22) return false;
        total=datos.Length/22;
        for(int i=0;i<total;i++)
        {
            int j=i*22;
            u[i]=(Corto(datos,j)-20000)*.0001f;
            v[i]=(Corto(datos,j+2)-20000)*.0001f;
            escala[i]=Corto(datos,j+4);
            for(int k=0;k<4;k++)
            {
                int t=j+6+k*4;
                baseBits[i*4+k]=(uint)Corto(datos,t)|((uint)Corto(datos,t+2)<<16);
            }
        }
        return total>0;
    }

    // NUCLEO
    int Siguiente(ref int semilla)
    {
        semilla=(semilla*25173+13849)&65535;
        return semilla>>8;
    }
    int Muestra(ref int z)
    {
        return (Siguiente(ref z)+Siguiente(ref z)+Siguiente(ref z)-382)/24;
    }

    void Inicializar()
    {
        anillo[0]=-3*w; anillo[1]=1-3*w; anillo[2]=2-2*w; anillo[3]=3-w;
        anillo[4]=3; anillo[5]=3+w; anillo[6]=2+2*w; anillo[7]=1+3*w;
        for(int i=8;i<16;i++) anillo[i]=-anillo[i-8];
        for(int i=16;i<32;i++) anillo[i]=anillo[i-16];
        int z=1315;
        for(int i=0;i<256;i++)
        {
            int dx=Muestra(ref z);
            int dy=Muestra(ref z);
            pares[i]=dx+w*dy;
        }
    }
    int Abs(int a) {return a<0?-a:a;}
    float Pos(float a) {return a<0?-a:a;}
    int Esquina(int p)
    {
        int c=y[p];
        const int corte=22;
        if (Abs(y[p+anillo[0]]-c)<corte && Abs(y[p+anillo[8]]-c)<corte) return 0;
        if (Abs(y[p+3]-c)<corte && Abs(y[p-3]-c)<corte) return 0;
        int mas=0,menos=0;
        for(int k=0;k<24;k++)
        {
            int d=y[p+anillo[k]]-c;
            mas=d>=corte ? mas+1:0;
            menos=d<=-corte ? menos+1:0;
            if (mas==9 || menos==9)
            {
                int s=0;
                for(int i=0;i<16;i++)s+=Abs(y[p+anillo[i]]-c);
                return s;
            }
        }
        return 0;
    }
    void Puntos()
    {
        puntos=0;
        int n=w*h;
        for(int i=w+1;i<n-w-1;i++)
            gris[i]=y[i-1-w]+2*y[i-w]+y[i+1-w]+2*y[i-1]+4*y[i]+2*y[i+1]+y[i-1+w]+2*y[i+w]+y[i+1+w];
        for(int j=16;j<h-16;j++)
        for(int i=16;i<w-16;i++)
        {
            int p=j*w+i;
            valor[p]=Esquina(p);
        }
        for(int j=17;j<h-17;j++)
        for(int i=17;i<w-17;i++)
        {
            int p=j*w+i;
            int s=valor[p];
            if(s==0 || s<=valor[p-1] || s<valor[p+1] ||
               s<=valor[p-w] || s<=valor[p-w-1] || s<=valor[p-w+1] ||
               s<valor[p+w] || s<valor[p+w-1] || s<valor[p+w+1])continue;
            int q=puntos;
            if (q==MaxP && s<=fuerza[q-1]) continue;
            if(q<MaxP)puntos++;else q--;
            while(q>0 && fuerza[q-1]<s)
            {
                fuerza[q]=fuerza[q-1];xs[q]=xs[q-1];ys[q]=ys[q-1];q--;
            }
            fuerza[q]=s;xs[q]=i;ys[q]=j;
        }
        for(int i=0;i<puntos;i++)
        {
            int p=ys[i]*w+xs[i];
            for(int k=0;k<4;k++)
            {
                uint b=0;
                for(int t=0;t<32;t++)
                {
                    int a=k*64+2*t;
                    if(gris[p+pares[a]]<gris[p+pares[a+1]]) b|=1u<<t;
                }
                bits[i*4+k]=b;
            }
        }
    }
    int Contar(uint a)
    {
        a=a-((a>>1)&0x55555555u);
        a=(a&0x33333333u)+((a>>2)&0x33333333u);
        a=(a+(a>>4))&0x0F0F0F0Fu;
        a=a+(a>>8);
        return (int)((a+(a>>16))&63u);
    }

    void Asociar(float previo)
    {
        coinciden=0;
        int primero=0,ultimo=total;
        if(previo>0)
        {
            while(primero<total && escala[primero]<previo*.74f)primero++;
            while(ultimo>primero && escala[ultimo-1]>previo*1.34f)ultimo--;
        }
        for(int i=0;i<puntos;i++)
        {
            int optimo=-1, mejor=32, siguiente=60;
            int q=i*4;
            for(int j=primero;j<ultimo;j++)
            {

                int a=4*j;
                int d=Contar(bits[q]^baseBits[a]);
                if(d>10) continue;
                d+=Contar(bits[q+1]^baseBits[a+1]);
                if(d>=siguiente)continue;
                d+=Contar(bits[q+2]^baseBits[a+2]);
                if(d>=siguiente)continue;
                d+=Contar(bits[q+3]^baseBits[a+3]);
                if(d<mejor){siguiente=mejor;mejor=d;optimo=j;}
                else if(d<siguiente)siguiente=d;
            }
            if(optimo<0 || (mejor>23 && mejor*100>siguiente*94)) continue;
            int k=coinciden;
            if(k==MaxM && mejor>=dist[k-1])continue;
            if(k<MaxM)coinciden++;else k--;
            while(k>0 && dist[k-1]>mejor)
            {
                mi[k]=mi[k-1];ri[k]=ri[k-1];dist[k]=dist[k-1];k--;
            }
            mi[k]=i;ri[k]=optimo;dist[k]=mejor;
        }
    }

    float Error(int i,float x0,float y0,float a,float b)
    {
        int r=ri[i];
        float dx=xs[mi[i]]-x0-a*u[r]+b*v[r];
        float dy=ys[mi[i]]-y0-b*u[r]-a*v[r];
        return dx*dx+dy*dy;
    }
    // Una vista lateral acorta el ancho horizontal. Con suficientes rasgos
    // distribuidos, ajustar por separado ambos ejes del plano del póster.
    void Afinar(float a,float b)
    {
        float ux=a,uy=b,vx=-b,vy=a,tx=cx,ty=cy;
        float tol=2.5f+.012f*a;
        for(int paso=0;paso<3;paso++)
        {
            float su=0,sv=0,sx=0,sy=0,uu=0,vv=0,uv=0,xu=0,xv=0,yu=0,yv=0;
            int n=0;
            for(int k=0;k<coinciden;k++)
            {
                int r=ri[k],p=mi[k];
                float i=u[r],j=v[r],x=xs[p],y0=ys[p];
                float dx=x-tx-i*ux-j*vx,dy=y0-ty-i*uy-j*vy;
                if(dx*dx+dy*dy>tol*tol)continue;
                n++;su+=i;sv+=j;sx+=x;sy+=y0;
                uu+=i*i;vv+=j*j;uv+=i*j;
                xu+=x*i;xv+=x*j;yu+=y0*i;yv+=y0*j;
            }
            if(n<14)return;
            uu-=su*su/n; vv-=sv*sv/n; uv-=su*sv/n;
            xu-=sx*su/n; xv-=sx*sv/n; yu-=sy*su/n; yv-=sy*sv/n;
            float det=uu*vv-uv*uv;
            if(det<.00014f*n*n || uu<.009f*n || vv<.006f*n)return;
            ux=(xu*vv-xv*uv)/det; vx=(xv*uu-xu*uv)/det;
            uy=(yu*vv-yv*uv)/det; vy=(yv*uu-yu*uv)/det;
            tx=(sx-ux*su-vx*sv)/n;
            ty=(sy-uy*su-vy*sv)/n;
        }
        float horizontal=(float)System.Math.Sqrt(ux*ux+uy*uy);
        float vertical=(float)System.Math.Sqrt(vx*vx+vy*vy);
        if(vy<.60f*ancho || ux<.5f*ancho || vertical>1.6f*ancho ||
            horizontal<vertical*.45f || horizontal>vertical*1.34f ||
            Pos(ux*vx+uy*vy)>.55f*vertical*horizontal ||
            Pos(tx-cx)>.11f*ancho || Pos(ty-cy)>.11f*ancho)return;
        cx=tx;cy=ty;
        if(vertical>horizontal*1.06f)ancho=vertical;
    }

    bool Consenso()
    {
        apoyo=0;
        if(coinciden<12)return false;
        float a0=0,b0=0,x0=0,y0=0;
        int limite=coinciden<42?coinciden:42;
        for(int i=0;i<limite;i++)
        for(int j=i+1;j<limite;j++)
        {
            float du=u[ri[i]]-u[ri[j]],dv=v[ri[i]]-v[ri[j]];
            float sep=du*du+dv*dv;
            if(sep<.014f)continue;
            float dx=xs[mi[i]]-xs[mi[j]],dy=ys[mi[i]]-ys[mi[j]];
            float a=(dx*du+dy*dv)/sep,b=(dy*du-dx*dv)/sep;
            if(a<48 || a>w*1.34f || Pos(b)>.56f*a ||
               Pos(escala[ri[i]]-a)>.37f*a || Pos(escala[ri[j]]-a)>.37f*a)continue;
            float xx=xs[mi[i]]-a*u[ri[i]]+b*v[ri[i]];
            float yy=ys[mi[i]]-b*u[ri[i]]-a*v[ri[i]];
            float umbral=2.2f+.012f*a;
            int buenos=0;
            for(int k=0;k<coinciden;k++)
                if(Error(k,xx,yy,a,b)<umbral*umbral)buenos++;
            if(buenos>apoyo){apoyo=buenos;a0=a;b0=b;x0=xx;y0=yy;}
        }
        if(apoyo<12)return false;
        for(int it=0;it<2;it++)
        {
            float sx=0,sy=0,su=0,sv=0,den=0,n1=0,n2=0;
            float tol=2.2f+.012f*a0;
            int n=0;
            for(int k=0;k<coinciden;k++)
            {
                if(Error(k,x0,y0,a0,b0)>tol*tol) continue;
                int r=ri[k],p=mi[k];
                float ax=u[r],ay=v[r];
                sx+=xs[p];sy+=ys[p];su+=ax;sv+=ay;
                den+=ax*ax+ay*ay;n1+=xs[p]*ax+ys[p]*ay;n2+=ys[p]*ax-xs[p]*ay;
                n++;
            }
            if(n<12)return false;
            den-=(su*su+sv*sv)/n;
            if(den<.012f*n)return false;
            a0=(n1-(su*sx+sv*sy)/n)/den;
            b0=(n2-(su*sy-sv*sx)/n)/den;
            x0=(sx-a0*su+b0*sv)/n; y0=(sy-b0*su-a0*sv)/n;
            apoyo=n;
        }
        cx=x0;cy=y0;
        ancho=(float)System.Math.Sqrt(a0*a0+b0*b0);
        angulo=(float)System.Math.Atan2(b0,a0);
        if(apoyo<14)return false;
        Afinar(a0,b0);
        return a0>48 && ancho<w*1.36f && Pos(b0)<.58f*a0 && cx>-.35f*ancho &&
            cx<w+.35f*ancho && cy>-.15f*ancho && cy<h+.15f*ancho;
    }

    public bool Medir(float previo)
    {
        Puntos();
        Asociar(previo);
        return Consenso();
    }
    // Segunda lectura. Solo se llama después de Medir, que ya ha filtrado
    // la luminancia. Se comprueba el contenido de cada cuadrilátero, nunca
    // se acepta un rectángulo luminoso por el mero hecho de serlo.
    void Vecino(int p,ref int fin)
    {
        if(region[p]==0)return;
        region[p]=0;
        cola[fin++]=p;
    }
    void Cuadrilatero(int a,int b,int c,int d,int tam)
    {
        float ax=a%w,ay=a/w,bx=b%w,by=b/w,cx0=c%w,cy0=c/w,dx=d%w,dy=d/w;
        float ux=(bx+cx0-ax-dx)*.5f,uy=(by+cy0-ay-dy)*.5f;
        float vx=(dx+cx0-ax-bx)*.5f,vy=(dy+cy0-ay-by)*.5f;
        float baseX=(ax+bx)*.5f,baseY=(ay+by)*.5f;
        float l=(float)System.Math.Sqrt(ux*ux+uy*uy);
        float m=(float)System.Math.Sqrt(vx*vx+vy*vy);
        if(l<14 || m<12 || l>150 || m>100 || ux<l*.72f || vy<m*.72f ||
            l<m*.68f || l>m*2.55f || Pos(ux*vx+uy*vy)>.62f*l*m ||
            tam<.57f*l*m || tam>1.34f*l*m)return;
        float ex=ax+cx0-bx-dx,ey=ay+cy0-by-dy;
        if(ex*ex+ey*ey>.23f*(l<m?l*l:m*m))return;
        ux*=1f+1.5f/l;uy*=1f+1.5f/l;
        for(int i=0;i<3;i++)
        {
            // En una pantalla iluminada la franja verde puede fundirse con
            // el fondo blanco. Probar distintas extensiones de ese borde.
            float ext=i==0?1f:(i==1?1.16f:1.29f);
            float tx=baseX+vx*.5f*ext,ty=baseY+vy*.5f*ext;
            float rx=vx*(1f+1.5f/m)*ext,ry=vy*(1f+1.5f/m)*ext;
            float mx=.5f*(Pos(ux)+Pos(rx)),my=.5f*(Pos(uy)+Pos(ry));
            if(tx-mx<1 || ty-my<1 || tx+mx>=w-2 || ty+my>=h-2)continue;
            float sum=0,sum2=0,producto=0,cara=0;
            for(int j=0;j<12;j++)
            for(int k=0;k<16;k++)
            {
                float fx=(k-7.5f)/16f,fy=(j-5.5f)/12f;
                int px=(int)(tx+ux*fx+rx*fy+.5f),py=(int)(ty+uy*fx+ry*fy+.5f);
                float g=gris[py*w+px]*(1f/16f);
                sum+=g;sum2+=g*g;
                producto+=firma[j*16+k]*g;
                if(j>=4 && j<=6 && k>=2 && k<=4)cara+=g;
            }
            float media=sum/192f;
            float varianza=sum2/192f-media*media;
            if(media<171f || cara/9f>media-13f || varianza<81f)continue;
            float score=producto/(19200f*(float)System.Math.Sqrt(varianza));
            if(score<=calidad)continue;
            calidad=score;
            cx=tx-rx*.09f;cy=ty-ry*.09f;
            // Altura de la zona comparada: 644 de los 1200 px del ancho.
            // Estimar por la altura evita tomar un escorzo lateral por lejanía.
            ancho=(m+1.5f)*ext*(1200f/644f);
        }
    }

    public bool MedirLejos()
    {
        calidad=.62f;
        if(w<48 || h<48)return false;
        for(int t=0;t<3;t++)
        {
            int umbral=(t==0?191:(t==1?166:140))*16;
            // El margen exterior queda siempre a cero y limita la expansión.
            for(int j=1;j<h-1;j++)
            for(int i=1;i<w-1;i++)
            {
                int p=j*w+i;
                region[p]=gris[p]>umbral?1:0;
            }
            for(int inicio=w+1;inicio<w*(h-1);inicio++)
            {
                if(region[inicio]==0)continue;
                int fin=0;
                Vecino(inicio,ref fin);
                int a=0,b=0,c=0,d=0,minS=w+h,maxS=-1,minD=w+h,maxD=-w-h;
                for(int k=0;k<fin;k++)
                {
                    int p=cola[k],x=p%w,y0=p/w;
                    if(x+y0<minS){minS=x+y0;a=p;}
                    if(x+y0>maxS){maxS=x+y0;c=p;}
                    if(x-y0<minD){minD=x-y0;d=p;}
                    if(x-y0>maxD){maxD=x-y0;b=p;}
                    Vecino(p-1,ref fin);Vecino(p+1,ref fin);
                    Vecino(p-w,ref fin);Vecino(p+w,ref fin);
                }
                if(fin>155 && fin<14200)Cuadrilatero(a,b,c,d,fin);
            }
            if(calidad>.74f)break;
        }
        return calidad>.62f;
    }
    // FIN NUCLEO
}

// Lectura local del plano Y de la cámara trasera. La orientación del proyecto
// es horizontal. El algoritmo trabaja con la óptica del sensor y no con el HUD.
internal sealed class CamaraPortal
{
    const int w=384;
    readonly PatronPortal patron=new PatronPortal();
    readonly UnityEngine.XR.ARFoundation.ARCameraManager video;
    readonly RegistroPlano registro;
    RegistroPlano.H previa;
    int sentido;
    float proxima,ultima=-10,amplia;
    double tiempo=-1;
    bool disponible;
    public UnityEngine.Vector3 Normal { get; private set; }

    // Las columnas de la homografía, tras quitar el efecto de la lente,
    // dan los ejes del papel. Aceptar solo ejes casi ortogonales e iguales.
    // La normal apunta desde quien mira hacia la pared.
    internal static UnityEngine.Vector3 NormalDelPlano(RegistroPlano.H f,float fx,float fy,float ox,float oy)
    {
        if(f.Ancho<38f || !(fx>0 && fy>0))return default;
        var x=new UnityEngine.Vector3((f.a-ox*f.p)/fx,(oy*f.p-f.c)/fy,f.p);
        var y=new UnityEngine.Vector3((ox*f.q-f.b)/fx,(f.d-oy*f.q)/fy,-f.q);
        float a=x.sqrMagnitude,b=y.sqrMagnitude;
        if(!(a>0 && b>.70f*a && b<1.43f*a) ||
            System.Math.Abs(UnityEngine.Vector3.Dot(x.normalized,y.normalized))>.16f)return default;
        var n=UnityEngine.Vector3.Cross(x,y).normalized;
        return n.z>.55f ? n : default;
    }

    public CamaraPortal(UnityEngine.XR.ARFoundation.ARCameraManager origen)
    {
        video=origen;
        var puntos=UnityEngine.Resources.Load<UnityEngine.TextAsset>("PatronBrecha");
        var dibujo=UnityEngine.Resources.Load<UnityEngine.TextAsset>("PlantillaPortal");
        disponible=video && puntos && dibujo && dibujo.bytes.Length==8568 && patron.Cargar(puntos.bytes);
        if(disponible)registro=new RegistroPlano(dibujo.bytes);
        else UnityEngine.Debug.LogWarning("[Brecha] Sin plantilla óptica. Se usará el seguimiento de ARCore.");
    }
    public void Pausa()
    {
        tiempo=-1;
        ultima=-10;
        proxima=amplia=0;
    }

    bool Detectar(RegistroPlano.H semilla,bool reciente,bool buscar,out RegistroPlano.H medida)
    {
        registro.Preparar(patron.y,w,patron.h);
        // La última vista y la proyección 3D son solo hipótesis. Cada salida
        // exige que el dibujo coincida en el cuadro de cámara recién recibido.
        if(registro.Ajustar(semilla,out medida,out _) ||
           (reciente && registro.Ajustar(previa,out medida,out _)))return true;
        if(!buscar)return false;
        if(registro.Explorar(out medida))return true;
        if(patron.Medir(0) && registro.Ajustar(RegistroPlano.H.Inicial(
            patron.cx,patron.cy,patron.ancho,patron.angulo),out medida,out _))return true;
        return patron.MedirLejos() && registro.Ajustar(RegistroPlano.H.Inicial(
            patron.cx,patron.cy,patron.ancho,0),out medida,out _);
    }

    public bool Localizar(float ahora,long? sello,float metros,UnityEngine.Vector3 estimado,
                          out UnityEngine.Vector3 relativo,bool soloPista=false)
    {
        relativo=default;
        if(!disponible || ahora<proxima)return false;
        proxima=ahora+.025f;
        try
        {
            if(!video.TryGetIntrinsics(out var k) || k.resolution.x<1 || k.resolution.y<1 ||
               k.focalLength.x<1 || k.focalLength.y<1 || !video.TryAcquireLatestCpuImage(out var imagen))return false;
            bool vertical;
            int h;
            try
            {
                if(imagen.timestamp==tiempo || imagen.planeCount<1)return false;
                tiempo=imagen.timestamp;
                if(sello.GetValueOrDefault()>0 && tiempo>0)
                {
                    double edad=System.Math.Abs(tiempo-sello.Value*1e-9);
                    // Algunos proveedores no usan la misma base de tiempo.
                    if(edad>.052 && edad<10)return false;
                }
                int iw=imagen.width,ih=imagen.height;
                vertical=iw<ih;
                int largo=vertical?ih:iw,corto=vertical?iw:ih;
                if(corto<96)return false;
                h=(corto*w+largo/2)/largo;
                if(h<96)return false;
                patron.Preparar(w,h);
                var plano=imagen.GetPlane(0);
                int salto=plano.rowStride,paso=plano.pixelStride;
                var bytes=plano.data;
                if(salto<=0 || paso<=0 || bytes.Length<=(ih-1)*salto+(iw-1)*paso)return false;
                int p=0;
                bool promediar=largo>=w*2 && corto>=h*2;
                int dx=vertical ? -salto : paso;
                int dy=vertical ? paso : salto;
                int inicial=vertical ? (ih-1)*salto : 0;
                for(int j=0;j<h;j++)
                {
                    int t=(j*2+1)*corto/(2*h),fila=inicial+t*dy;
                    for(int i=0;i<w;i++)
                    {
                        int s=(i*2+1)*largo/(2*w);
                        int q=fila+s*dx;
                        if(promediar)
                            patron.y[p++]=(byte)((bytes[q]+bytes[q-dx]+bytes[q-dy]+bytes[q-dx-dy]+2)/4);
                        else patron.y[p++]=bytes[q];
                    }
                }
            }
            finally { imagen.Dispose(); }
            float ox=k.principalPoint.x/k.resolution.x,oy=k.principalPoint.y/k.resolution.y;
            float fx=k.focalLength.x/k.resolution.x,fy=k.focalLength.y/k.resolution.y;
            if(vertical)
            {
                float x=ox;ox=1f-oy;oy=x;
                float f=fx;fx=fy;fy=f;
            }
            fx*=w;fy*=h;
            // Al abrir, ARCore ya indica el centro. Verificar esa región sin
            // recorrer toda la imagen ni retrasar la búsqueda normal del juego.
            bool global=!soloPista && ahora>=amplia;
            for(int i=0;i<(sentido==0 && (global || soloPista)?2:1);i++)
            {
                bool invertida=sentido<0 || i>0;
                if(invertida)System.Array.Reverse(patron.y);
                float x0=(invertida?1f-ox:ox)*w-.5f,y0=(invertida?1f-oy:oy)*h-.5f;
                RegistroPlano.H semilla=default;
                if(estimado.z>.12f)
                    semilla=RegistroPlano.H.Inicial(x0+fx*estimado.x/estimado.z,
                        y0-fy*estimado.y/estimado.z,metros*fx/estimado.z,0);
                if(!Detectar(semilla,!soloPista && ahora-ultima<.36f,global,out var fin))continue;
                float z=fin.Profundidad(fx,fy,x0,y0,metros);
                if(!(z>.18f && z<4.5f))continue;
                Normal=NormalDelPlano(fin,fx,fy,x0,y0);
                if(!soloPista)
                {
                    sentido=invertida?-1:1;
                    previa=fin;
                    ultima=ahora;
                }
                relativo=new UnityEngine.Vector3((fin.x-x0)*z/fx,(y0-fin.y)*z/fy,z);
                return true;
            }
            if(global)amplia=ahora+.105f;
            return false;
        }
        catch(System.Exception e)
        {
            // Una cámara que todavía está arrancando no debe desactivar el
            // seguimiento óptico de la partida. La fijación por movimiento sigue activa.
            if(soloPista)return false;
            disponible=false;
            UnityEngine.Debug.LogWarning("[Brecha] Se usará el proveedor AR. "+e.Message);
            return false;
        }
    }
}
