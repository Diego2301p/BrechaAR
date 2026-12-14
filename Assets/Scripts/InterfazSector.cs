using UnityEngine;
using UnityEngine.UI;

// Presentación del Canvas existente. Conserva las referencias del Inspector y los eventos de sus botones.
public sealed class InterfazSector : MonoBehaviour
{
    static readonly Color Menta=new Color32(95,255,194,255);
    static readonly Color Celeste=new Color32(109,221,255,255);
    static readonly Color Coral=new Color32(255,113,99,255);
    static readonly Color Tinta=new Color32(6,16,35,255);
    static readonly Color Apagado=new Color32(50,73,96,255);
    Image[] salud;
    Image[] mira;
    Text estacion;
    readonly Text[] premios=new Text[4];
    readonly float[] tiempos=new float[4];
    int indice, estadoEstacion=-10;
    float marcaHasta;
    Font fuente;
    PlayerWeapon emisor;

    static RectTransform Caja(Transform p, string nombre, float x, float y, float w, float h)
    {
        var r=(RectTransform)new GameObject(nombre,typeof(RectTransform)).transform;
        r.SetParent(p,false);
        Situar(r,x,y,w,h);
        return r;
    }

    static void Situar(RectTransform r,float x,float y,float w,float h)
    {
        r.anchorMin=r.anchorMax=new Vector2(x,y);
        r.sizeDelta=new Vector2(w,h);
        r.anchoredPosition=Vector2.zero;
    }

    static Image Banda(Transform p,string nombre,float x,float y,float w,float h,Color color)
    {
        var img=Caja(p,nombre,x,y,w,h).gameObject.AddComponent<Image>();
        img.raycastTarget=false;
        img.color=color;
        return img;
    }

    static void Estilo(Text t,string texto,int tam,Color color)
    {
        t.resizeTextForBestFit=true;
        t.resizeTextMinSize=12;
        t.fontSize=t.resizeTextMaxSize=tam;
        t.text=texto;
        t.color=color;
        t.raycastTarget=false;
    }

    Text Rotulo(Transform p,string nombre,float x,float y,float w,float h,int tam,Color color)
    {
        var t=Caja(p,nombre,x,y,w,h).gameObject.AddComponent<Text>();
        t.font=fuente;
        t.alignment=TextAnchor.MiddleCenter;
        t.fontStyle=FontStyle.Bold;
        Estilo(t,"",tam,color);
        return t;
    }

    public void Preparar(GameManager g)
    {
        fuente=g.textoMensaje.font;
        emisor=GetComponent<PlayerWeapon>();
        Portada(g.inicio.transform);
        var hud=g.hud.transform;
        var top=g.textoVida.transform.parent;
        Situar((RectTransform)top,.5f,.919f,1050,76);
        Banda(top,"Línea de estado",.5f,0,1050,3,Celeste);
        foreach(float x in new[]{.21f,.506f,.75f})
            Banda(top,"Divisor",x,.5f,2,42,Apagado);
        Situar(g.textoVida.rectTransform,.106f,.61f,202,37);
        g.textoVida.resizeTextMaxSize=24;
        salud=new Image[g.vidaMaxima];
        for(int i=0;i<salud.Length;i++)
            salud[i]=Banda(top,"Vida "+(i+1),.106f+((i+.5f)/salud.Length-.5f)*.151f,
                .246f,149f/salud.Length,7,Menta);
        Situar(g.textoPuntaje.rectTransform,.63f,.5f,215,48);
        Situar((RectTransform)g.panelNucleo.transform,.5f,.782f,426,64);
        g.panelNucleo.GetComponentInChildren<Text>(true).text="RESISTENCIA DEL REACTOR";
        Situar(g.textoMunicion.rectTransform,.874f,.5f,232,62);
        g.textoMunicion.resizeTextMaxSize=23;
        var boton=hud.Find("DISPARAR");
        Situar((RectTransform)boton,.861f,.155f,219,94);
        Banda(boton,"Borde",.5f,.045f,219,8,new Color32(18,170,149,255));
        var aviso=(RectTransform)g.textoMensaje.transform.parent;
        Situar(aviso,.5f,.077f,558,55);
        Situar(g.textoMensaje.rectTransform,.5f,.5f,530,50);
        // Marcos oscuros para que la mira conserve contraste incluso contra papel blanco.
        mira=new Image[2];
        for(int i=0;i<2;i++)
        {
            var linea=hud.Find(i==0?"Mira H":"Mira V");
            mira[i]=linea.GetComponent<Image>();
            var borde=Banda(hud,"Contraste",.5f,.5f,i==0?32:8,i==0?8:32,Tinta);
            borde.transform.SetSiblingIndex(hud.Find("Mira H").GetSiblingIndex());
        }
        var baseCarga=Banda(hud,"Estado de EN-03",.5f,.352f,300,39,new Color32(6,18,35,242));
        estacion=Rotulo(baseCarga.transform,"Estación",.5f,.5f,286,36,21,Menta);
        baseCarga.gameObject.SetActive(false);
        for(int i=0;i<premios.Length;i++)
        {
            var t=premios[i]=Rotulo(hud,"Puntos flotantes",.5f,.5f,128,54,30,Menta);
            t.gameObject.AddComponent<Outline>().effectColor=Tinta;
            t.gameObject.SetActive(false);
        }
        foreach(var panel in new[]{g.panelVictoria,g.panelDerrota})
        {
            var t=Rotulo(panel.transform,"Resultado",.5f,.87f,650,42,22,Celeste);
            t.text=panel==g.panelVictoria ? "VICTORIA    /    REACTOR DESTRUIDO" : "DERROTA    /    SIN VIDAS";
        }
    }

    void Portada(Transform p)
    {
        p.GetComponent<Image>().color=Tinta;
        var insignia=Caja(p,"Sector 03",.744f,.579f,544,544).gameObject.AddComponent<InsigniaSector>();
        insignia.rectTransform.localScale=Vector3.one*.87f;
        insignia.raycastTarget=false;
        insignia.SetAllDirty();
        var titulos=p.GetComponentsInChildren<Text>(true);
        string[] textos={
            "S E C T O R    /    0 3     +     D E F E N S A",
            "BRECHA  AR",
            "01    Escanea Alerta de invasión y retrocede.",
            "02    Apunta con la mira y pulsa DISPARAR.",
            "03    Centra la celda EN-03 durante 1 s para recargar.",
            "Supera 3 oleadas y destruye el reactor."
        };
        float[] alturas={.84f,.717f,.541f,.46f,.379f,.255f};
        int[] tamanos={20,77,25,25,25,26};
        int n=0;
        foreach(var t in titulos)
        {
            if(t.GetComponentInParent<Button>()) continue;
            if(n>=textos.Length) break;
            Situar(t.rectTransform,.282f,alturas[n],564,n==1 ? 110:49);
            t.alignment=TextAnchor.MiddleLeft;
            t.horizontalOverflow=HorizontalWrapMode.Wrap;
            Estilo(t,textos[n],tamanos[n],n==0 ? Menta : n==5 ? Celeste : Color.white);
            n++;
        }
        Banda(p,"Línea",.282f,.605f,560,3,Apagado);
        var jugar=(RectTransform)p.Find("EMPEZAR");
        Situar(jugar,.744f,.143f,278,78);
        jugar.SetAsLastSibling();
        Banda(jugar,"Borde",.5f,.04f,278,6,new Color32(18,170,149,255));
    }

    public void Vidas(int actual)
    {
        for(int i=0;i<salud.Length;i++)
            salud[i].color=i<actual ? (actual<=2 ? Coral : Menta) : Apagado;
    }

    public void Estacion(bool enfocada,float espera,bool llena)
    {
        int estado=!enfocada ? -2 : espera>0 ? Mathf.CeilToInt(espera*10) : llena ? -1 : 0;
        if(estado==estadoEstacion) return;
        estadoEstacion=estado;
        estacion.transform.parent.gameObject.SetActive(enfocada);
        if(!enfocada)return;
        estacion.color=estado>0 ? Celeste : Menta;
        estacion.text=estado>0 ? $"EN-03   ·   Espera {estado/10},{estado%10} s" :
            llena ? "EN-03   ·   Cargador lleno" : "EN-03   ·   Mantén la mira";
    }

    public void Acierto()
    {
        marcaHasta=Time.time+.12f;
        foreach(var trazo in mira) trazo.color=Menta;
    }

    public void Puntos(int cantidad)
    {
        int i=indice++ % premios.Length;
        var t=premios[i];
        tiempos[i]=Time.time;
        t.text="+"+cantidad;
        t.gameObject.SetActive(true);
        AnimarPunto(i,0f);
    }

    void AnimarPunto(int i,float f)
    {
        var t=premios[i];
        if(f>=1f) { t.gameObject.SetActive(false); return; }
        t.rectTransform.anchoredPosition=new Vector2(72,24+64*f);
        t.color=new Color(Menta.r,Menta.g,Menta.b,Mathf.Clamp01((1-f)*3));
    }

    public void Dispersion(Vector3 centro)
    {
        // Destello original de la partida, sin colisionadores ni objetos permanentes.
        var pulso=Instantiate(emisor.chispa,centro,emisor.camara.transform.rotation);
        pulso.AddComponent<Expansion>();
        Destroy(pulso,.24f);
    }

    void Update()
    {
        if(marcaHasta>0 && Time.time>=marcaHasta)
        {
            marcaHasta=0;
            foreach(var trazo in mira) trazo.color=Color.white;
        }
        for(int i=0;i<premios.Length;i++)
            if(premios[i].gameObject.activeSelf) AnimarPunto(i,(Time.time-tiempos[i])/.75f);
    }
}

public sealed class Expansion : MonoBehaviour
{
    float edad;
    void Update()
    {
        edad+=Time.deltaTime;
        transform.localScale=Vector3.one*Mathf.Max(.01f,2.3f*Mathf.Sin(Mathf.PI*edad/.24f));
        transform.Rotate(0,0,260*Time.deltaTime);
    }
}
