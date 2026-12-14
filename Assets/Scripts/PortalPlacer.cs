// C1 · Una instancia en la sala. Ancla nativa y verificación del papel.
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.InputSystem.XR;
using UnityEngine.UI;

[DefaultExecutionOrder(-60)]
public class PortalPlacer : MonoBehaviour
{
    public const string Version = "2.1.1";
    public const float Separacion = .025f;
    public ARTrackedImageManager imageManager;
    public string nombreImagen = "PosterPortal";
    public GameObject portalPrefab;
    [Tooltip("Solo APK Victus. Ancho visible en centímetros.")]
    [Min(1f)] public float anchoVictusCm = 27.2f;

    readonly FijacionUnica fijacion = new FijacionUnica();
    Camera camara;
    ARSession sesion;
    ARCameraManager video;
    long? sello;
    bool nuevoCuadro;
    ARTrackedImage candidata;
    float inicioLectura,inicioEscaneo=-1f,primeraDeteccion=-1f;
    Transform portal;
    PruebaVictus prueba;
    bool jugando;
    string ultimoAviso;

    ARAnchorManager gestor;
    ARAnchor ancla;
    CamaraPortal lector;
    readonly ReferenciaFija sala=new ReferenciaFija();
    readonly GiroDeJuego giros=new GiroDeJuego();
    bool solicitando,terminado;
    int ciclo;
    float ancho=.274f,proximoIntento;
    Quaternion giro;
    bool Lista => video && video.isActiveAndEnabled && sesion.isActiveAndEnabled &&
                 ARSession.state==ARSessionState.SessionTracking &&
                 sesion.currentTrackingMode!=TrackingMode.RotationOnly;
    bool ConAncla => ancla && ancla.trackingState==TrackingState.Tracking;

    // Prueba en el editor sin cámara. Se procesa el nivel grande del dibujo
    // como si fuera luminancia de sensor en una escena de fondo uniforme.
    public static bool ProbarPlantilla()
    {
        var dibujo=Resources.Load<TextAsset>("PlantillaPortal");
        var puntos=Resources.Load<TextAsset>("PatronBrecha");
        if(!dibujo || !puntos || dibujo.bytes.Length!=8568 ||
           !new PatronPortal().Cargar(puntos.bytes))return false;
        byte[] datos=dibujo.bytes;
        var registro=new RegistroPlano(datos);
        byte[] y=new byte[384*288];
        for(int i=0;i<y.Length;i++)y[i]=133;
        registro.Preparar(y,384,288);
        if(registro.Explorar(out _))return false;
        for(int j=0;j<68;j++)System.Array.Copy(datos,2040+j*96,y,(71+j)*384+56,96);
        registro.Preparar(y,384,288);
        if(!registro.Explorar(out var h))return false;
        float z=h.Profundidad(312,312,191.5f,143.5f,.274f);
        return System.Math.Abs(h.x-103.5f)<1.2f && System.Math.Abs(h.y-104.5f)<1.2f &&
               System.Math.Abs(z-.8905f)<.025f;
    }

    static string Motivo()
    {
        switch(ARSession.notTrackingReason)
        {
            case NotTrackingReason.InsufficientFeatures:return "FALTAN DETALLES";
            case NotTrackingReason.InsufficientLight:return "POCA LUZ";
            case NotTrackingReason.ExcessiveMotion:return "GIRO RÁPIDO";
            default:return "SIN POSICIÓN";
        }
    }

    void SoltarAncla()
    {
        ciclo++;
        if(ancla && gestor && gestor.isActiveAndEnabled && gestor.subsystem!=null && gestor.subsystem.running)
            gestor.TryRemoveAnchor(ancla);
        ancla=null;
    }

    async void PedirAncla()
    {
        if(terminado || !portal || ancla || solicitando || Time.unscaledTime<proximoIntento ||
           !gestor || !gestor.isActiveAndEnabled || gestor.subsystem==null || !gestor.subsystem.running)return;
        solicitando=true;
        int id=ciclo;
        var origen=sala.Centro;
        try
        {
            var r=await gestor.TryAddAnchorAsync(new Pose(origen,giro));
            if(!r.status.IsSuccess() || !r.value)return;
            if(!this || ciclo!=id || terminado || !portal || !isActiveAndEnabled)
            {
                if(gestor && gestor.isActiveAndEnabled && gestor.subsystem!=null && gestor.subsystem.running)
                    gestor.TryRemoveAnchor(r.value);
                return;
            }
            ancla=r.value;
        }
        catch(System.Exception e)
        {
            Debug.LogWarning("[Brecha] Reintentando ancla de sesión. "+e.Message);
        }
        finally
        {
            if(this)
            {
                proximoIntento=Time.unscaledTime+1.25f;
                solicitando=false;
            }
        }
    }

    void Seguir(bool fresco)
    {
        float ahora=Time.unscaledTime;
        bool lista=Lista;
        if(lista)PedirAncla();
        bool nativa=lista && ConAncla;
        var origen=imageManager.transform;
        var vista=camara.transform;
        Pose cruda=ReferenciaFija.EnBase(origen,vista);
        float norma=Quaternion.Dot(cruda.rotation,cruda.rotation);
        if(!(cruda.position.sqrMagnitude<1e6f && norma>.98f && norma<1.02f))
        {
            sala.Interrumpir();
            prueba?.Mostrar("SIN POSE");
            return;
        }
        Pose medida=nativa ? ReferenciaFija.EnBase(ancla.transform,vista) : cruda;
        bool sensor=giros.Leer(ahora,out var actitud);
        sala.Avanzar(medida,nativa,lista,ahora,sensor,actitud);
        if(fresco && video.isActiveAndEnabled)
        {
            // La predicción solo facilita el reconocimiento. Al volver se
            // puede recuperar el dibujo sin usar la pose antigua de la hoja.
            var pista=Quaternion.Inverse(sala.Vista.rotation)*(sala.Centro-sala.Vista.position);
            if(lector.Localizar(ahora,sello,ancho,pista,out var relativo))
                sala.Observar(relativo,ahora,lector.Normal);
        }
        var ajuste=sala.Origen(cruda);
        origen.SetPositionAndRotation(ajuste.position,ajuste.rotation);
        if(prueba!=null)
        {
            string modo=sala.Confirmando ? "CONFIRMANDO" :
                ahora-sala.UltimoPapel<.14f ? "PAPEL OK" :
                !lista ? Motivo() : sala.Protegida || !nativa ? "RESERVA" : "ANCLA";
            modo+=sala.ConGiro ? " · G" : " · AR";
            prueba.Mostrar(modo,Vector3.Distance(vista.position,sala.Centro));
        }
    }

    void Start()
    {
#if UNITY_EDITOR
        if(Ensayo.activo)return;
#endif
        // El subsistema de imágenes puede terminar de iniciar después de Start.
        // Buscar comprueba su disponibilidad durante el escaneo.
        if(!imageManager){Debug.LogError("[Brecha] Falta Image Manager.");enabled=false;return;}
        camara=Camera.main;
        sesion=Object.FindFirstObjectByType<ARSession>();
        if(!camara || !sesion || !portalPrefab ||
           !camara.transform.IsChildOf(imageManager.transform))
        {
            Debug.LogError("[Brecha] Revisa el montaje de la cámara, AR Session y el portal.");
            enabled=false;
            return;
        }
        if(sesion.requestedTrackingMode!=TrackingMode.PositionAndRotation)
            sesion.requestedTrackingMode=TrackingMode.PositionAndRotation;
        var driver=camara.GetComponent<TrackedPoseDriver>();
        video=camara.GetComponent<ARCameraManager>();
        if(!video || !driver)
        {
            Debug.LogError("[Brecha] La cámara necesita AR Camera Manager y Tracked Pose Driver.");
            enabled=false;
            return;
        }
        driver.trackingType=TrackedPoseDriver.TrackingType.RotationAndPosition;
        // La pose se lee una vez por ciclo. Evitar una segunda escritura
        // de pose local justo antes de renderizar la imagen ya corregida.
        driver.updateType=TrackedPoseDriver.UpdateType.Update;
        giros.Abrir();
        gestor=imageManager.GetComponent<ARAnchorManager>();
        if(!gestor)gestor=imageManager.gameObject.AddComponent<ARAnchorManager>();
        gestor.enabled=true;
        lector=new CamaraPortal(video);
        video.autoFocusRequested=true;
        video.frameReceived+=AlRecibirCuadro;
        if(Application.identifier.EndsWith(".victus"))
            prueba=new PruebaVictus(GameManager.Instance,camara,Comenzar);
    }

    // Una pantalla de 120 Hz puede presentar varias veces el mismo cuadro AR.
    // Si el proveedor no incluye sello, se cuenta cada evento de cámara.
    void AlRecibirCuadro(ARCameraFrameEventArgs cuadro)
    {
        if(cuadro.timestampNs.GetValueOrDefault()>0 && cuadro.timestampNs==sello)return;
        sello=cuadro.timestampNs;
        nuevoCuadro=true;
    }

    void OnEnable()
    {
        if(video){video.frameReceived+=AlRecibirCuadro;giros.Abrir();}
    }

    void OnDisable()
    {
        if(video)video.frameReceived-=AlRecibirCuadro;
        giros.Cerrar();
        ReiniciarLectura();
    }

    void OnDestroy() => SoltarAncla();

    void OnApplicationPause(bool pausa)
    {
        if(pausa){ReiniciarLectura();giros.Cerrar();}
        else if(video && isActiveAndEnabled)giros.Abrir();
    }

    void ReiniciarLectura()
    {
        candidata=null;
        inicioEscaneo=primeraDeteccion=-1f;
        nuevoCuadro=false;
        sello=null;
        lector?.Pausa();
        sala.Interrumpir();
        fijacion.Interrumpir();
    }

    ARTrackedImage Buscar()
    {
        if(!imageManager.isActiveAndEnabled)return null;
        foreach(var foto in imageManager.trackables)
        {
            if(!foto || !foto.isActiveAndEnabled ||
               foto.trackingState!=TrackingState.Tracking ||
               foto.referenceImage.name!=nombreImagen)continue;
            var v=camara.WorldToViewportPoint(foto.transform.position);
            if(v.z>.12f && v.z<4f && v.x>.08f && v.x<.92f && v.y>.08f && v.y<.92f)
                return foto;
        }
        return null;
    }

    void Avisar(GameManager juego,string texto)
    {
        if(ultimoAviso==texto)return;
        ultimoAviso=texto;
        juego.Mensaje(Version+" · "+texto);
    }

    // Solo durante la apertura y con PosterPortal ya identificado por ARCore.
    // Confirmar el dibujo directamente en otro dato del mismo cuadro (luminancia).
    // Sin una segunda medida coherente, se conserva la prueba de desplazamiento.
    bool CoincideElPapel(Vector3 cartel,Vector3 visor,float ahora,float metros)
    {
        if(sesion.currentTrackingMode!=TrackingMode.PositionAndRotation ||
           !(metros>=.05f && metros<=3f))return false;
        Vector3 previsto=Quaternion.Inverse(camara.transform.rotation)*(cartel-visor);
        if(!(previsto.z>.12f && previsto.z<4f) ||
           !lector.Localizar(ahora,sello,metros,previsto,out var visto,true))return false;
        Vector3 error=visto-previsto;
        return lector.Normal.z>.65f &&
               error.x*error.x+error.y*error.y<=.020f*.020f &&
               Mathf.Abs(error.z)<=.055f*previsto.z && Mathf.Abs(error.z)<=.050f;
    }

    // AR Foundation 6 actualiza cámara e imágenes al principio de Update.
    // Corregir el origen después de esos gestores y antes del juego, para
    // que la mira, el daño y el render usen la misma posición de cámara.
    void Update()
    {
        if(!camara || !imageManager || !sesion)return;
        bool fresco=nuevoCuadro;
        nuevoCuadro=false;
        var juego=GameManager.Instance;
        if(!juego || terminado)return;
        if(!juego.Listo)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            // Diagnóstico optativo para papel sin cambiar el menú de evaluación.
            var pantalla=UnityEngine.InputSystem.Touchscreen.current;
            if(prueba==null && pantalla!=null && pantalla.touches.Count>=2 &&
               pantalla.touches[0].press.isPressed && pantalla.touches[1].press.isPressed)
                prueba=new PruebaVictus(juego,camara,Comenzar);
#endif
            return;
        }
        if(fijacion.Fijada)
        {
            if(portal && (juego.Jugando || (prueba!=null && prueba.EnPrueba)))Seguir(fresco);
            else
            {
                terminado=true;
                prueba?.Terminar();
                SoltarAncla();
                enabled=false;
            }
            return;
        }
        if(juego.Estado!=GameState.Escaneando)return;
        if(inicioEscaneo<0f)inicioEscaneo=Time.unscaledTime;
        bool lista=Lista;
        var foto=lista ? Buscar() : null;
        if(!foto)
        {
            candidata=null;
            fijacion.Interrumpir();
            Avisar(juego,lista ? "Centra el primer póster" : "Mueve el celular y muestra parte de la pared");
            prueba?.Mostrar(lista ? "BUSCANDO" : Motivo());
            return;
        }
        if(!fresco)return;
        if(candidata!=foto)
        {
            candidata=foto;
            inicioLectura=Time.unscaledTime;
            if(primeraDeteccion<0f)primeraDeteccion=inicioLectura;
            fijacion.Interrumpir();
        }
        Vector3 visor=camara.transform.position;
        Vector3 cartel=foto.transform.position;
        if((cartel-visor).sqrMagnitude<.36f*.36f)
        {
            fijacion.Interrumpir();
            Avisar(juego,"Retrocede hasta ver los cuatro bordes");
            prueba?.Mostrar("MUY CERCA");
            return;
        }
        float medida=foto.referenceImage.size.x;
        float ahora=Time.unscaledTime;
        bool coincide=CoincideElPapel(cartel,visor,ahora,medida);
        if(!fijacion.Medir(cartel,visor,ahora,coincide))
        {
            bool leyendo=coincide || fijacion.Traslacion || ahora-inicioLectura<.28f;
            Avisar(juego,leyendo ? "Póster detectado · mantenlo a la vista" :
                "Desplaza el celular 5 a 10 cm hacia un lado");
            prueba?.Mostrar(leyendo ? "LEYENDO" : "MUEVE EL MÓVIL");
            return;
        }

        // La raíz del juego sigue fuera de la jerarquía de cámara e imágenes.
        if(medida>=.05f && medida<=3f)ancho=medida;
        sala.Iniciar(fijacion.Centro,new Pose(visor,camara.transform.rotation));
        giro=fijacion.Lugar.rotation;
        portal=fijacion.Crear(portalPrefab);
        Seguir(true);
        Debug.Log("[Brecha "+Version+"] Desde Empezar hasta detectar el póster "+
            (primeraDeteccion-inicioEscaneo).ToString("F3")+" s. Desde detección hasta apertura "+
            (ahora-primeraDeteccion).ToString("F3")+" s. Portal fijado en "+portal.position.ToString("F3")+
            " a "+Vector3.Distance(visor,fijacion.Centro).ToString("F2")+" m del teléfono.");
        if(prueba!=null && prueba.EnPrueba)
        {
            prueba.Marcar(portal,new Vector2(ancho,ancho*848f/1200f));
            Avisar(juego,"Retrocede y gira hacia otra pared");
        }
        else Comenzar();
    }

    void Comenzar()
    {
        var juego=GameManager.Instance;
        if(jugando || !portal || !juego || juego.Estado!=GameState.Escaneando)return;
        jugando=true;
        prueba?.QuitarMarcas();
        juego.IniciarPartida(portal.GetComponent<EnemySpawner>());
    }
}

// La misma clase realiza la fijación del APK y la prueba del menú Brecha.
// Después de fijar, las llamadas a Medir o Interrumpir son inocuas.
// Reiniciar la partida carga una escena nueva con un nuevo colocador.
public sealed class FijacionUnica
{
    public bool Fijada { get; private set; }
    public bool Traslacion { get; private set; }
    public Vector3 Centro { get; private set; }
    public Pose Lugar { get; private set; }
    int muestras;
    int aciertosPapel;
    float inicioPapel,ultimoPapel;
    Vector3 centroPapel,visorPapel;
    float inicio,ultima;
    Vector3 primerCartel,visorPrevio,media;
    bool creada;

    // Ventana limitada a 2,5 s. Medir admite como máximo una muestra
    // cada 18 ms. No se reserva memoria por fotograma.
    struct Lectura
    {
        public Vector3 visor,relativo;
        public float tiempo;
    }
    readonly Lectura[] historial=new Lectura[144];
    int cantidad,siguiente;
    bool confirmando;
    float inicioMovimiento;
    Vector3 direccion;

    void Guardar(Vector3 visor,Vector3 relativo,float ahora)
    {
        historial[siguiente]=new Lectura{visor=visor,relativo=relativo,tiempo=ahora};
        siguiente=(siguiente+1)%historial.Length;
        if(cantidad<historial.Length)cantidad++;
    }

    // Se necesitan dos lecturas de origen y dos de llegada, separadas en
    // el tiempo. Un salto aislado no sirve como origen ni como llegada.
    // Usar el recorrido reciente permite empezar en mitad de un barrido.
    bool Desplazamiento(Vector3 visor,Vector3 relativo,float ahora,out Vector3 paso)
    {
        paso=default;
        float primera=0;
        for(int i=1;i<=cantidad;i++)
        {
            var anterior=historial[(siguiente-i+historial.Length)%historial.Length];
            float edad=ahora-anterior.tiempo;
            if(edad>2.5f)break;
            if(edad<.06f)continue;
            var delta=visor-anterior.visor;
            var cambio=anterior.relativo-relativo;
            if(delta.sqrMagnitude<.035f*.035f || cambio.sqrMagnitude<.028f*.028f ||
               Vector3.Dot(delta,cambio)<=.5f*delta.sqrMagnitude)continue;
            if(paso.sqrMagnitude==0f){paso=delta;primera=anterior.tiempo;}
            else if(primera-anterior.tiempo>=.04f && Vector3.Dot(paso,delta)>0f)return true;
        }
        return false;
    }

    public void Interrumpir()
    {
        if(Fijada)return;
        muestras=cantidad=siguiente=aciertosPapel=0;
        confirmando=Traslacion=false;
    }

    // Cuatro cuadros de cámara independientes, posición estable y al menos
    // 120 ms de coincidencia óptica. Un giro o una pose AR sola no bastan.
    bool PapelEstable(Vector3 cartel,Vector3 visor,float ahora,bool coincide)
    {
        if(!coincide)return false;
        if(aciertosPapel==0 || ahora-ultimoPapel>.105f ||
           (cartel-centroPapel).sqrMagnitude>.012f*.012f ||
           (visor-visorPapel).sqrMagnitude>.024f*.024f)
        {
            inicioPapel=ahora;
            centroPapel=cartel;
            visorPapel=visor;
            aciertosPapel=0;
        }
        ultimoPapel=ahora;
        aciertosPapel++;
        return aciertosPapel>=4 && ahora-inicioPapel>=.12f;
    }

    public bool Medir(Vector3 cartel,Vector3 visor,float ahora,bool coincide=false)
    {
        if(Fijada)return false;
        Vector3 relativo=cartel-visor;
        if(float.IsNaN(ahora) || float.IsInfinity(ahora) ||
           !(relativo.sqrMagnitude>.10f && relativo.sqrMagnitude<25f))
        {
            Interrumpir();
            return false;
        }
        float dt=ahora-ultima;
        if(muestras>0 && dt>=0 && dt<.018f)return false;
        float limite=.035f+2.2f*dt;
        if(muestras==0 || dt<0f || dt>.25f ||
           (visor-visorPrevio).sqrMagnitude>limite*limite ||
           (cartel-primerCartel).sqrMagnitude>.030f*.030f ||
           (cartel-media).sqrMagnitude>.022f*.022f)
        {
            Interrumpir();
            muestras=1;
            inicio=ultima=ahora;
            primerCartel=media=cartel;
            visorPrevio=visor;
            Guardar(visor,relativo,ahora);
            PapelEstable(cartel,visor,ahora,coincide);
            return false;
        }
        ultima=ahora;
        visorPrevio=visor;
        muestras++;
        float peso=1f/(muestras<12?muestras:12);
        media+=(cartel-media)*peso;

        // Una rotación por sí sola no demuestra traslación. Verificar que
        // el móvil se mueve en la sala y que cambia su vector al cartel.
        if(Desplazamiento(visor,relativo,ahora,out var paso))
        {
            if(!confirmando || Vector3.Dot(direccion,paso)<=0f)
            {
                confirmando=true;
                inicioMovimiento=ahora;
                direccion=paso;
            }
            Traslacion=ahora-inicioMovimiento>=.04f;
        }
        else confirmando=Traslacion=false;
        Guardar(visor,relativo,ahora);
        bool porPapel=PapelEstable(cartel,visor,ahora,coincide);
        if(!porPapel && (!Traslacion || muestras<6 || ahora-inicio<.22f))return false;
        Vector3 frente=visor-media;
        frente.y=0f;
        if(!(frente.sqrMagnitude>.01f))return false;
        frente=frente.normalized;
        Centro=media;
        Lugar=new Pose(Centro+frente*PortalPlacer.Separacion,Quaternion.LookRotation(frente,Vector3.up));
        Fijada=true;
        return true;
    }

    public Transform Crear(GameObject prefab)
    {
        if(!Fijada || creada || !prefab)return null;
        creada=true;
        return Object.Instantiate(prefab,Lugar.position,Lugar.rotation).transform;
    }
}

// Herramienta opcional. Se habilita en papel con dos dedos en el menú inicial.
// La cruz y las esquinas son objetos 3D del portal, NO puntos fijos en la pantalla.
sealed class PruebaVictus
{
    readonly GameManager juego;
    readonly Camera camara;
    readonly Transform lienzo;
    readonly UnityEngine.Events.UnityAction jugar;
    readonly Font fuente;
    GameObject marcas, alternar, iniciar, panel;
    Renderer[] dibujos;
    Text etiqueta, estado;
    Quaternion origen;
    Vector3 puntoInicial;
    bool midiendo;
    float proximo;
    public bool EnPrueba { get; private set; }

    public PruebaVictus(GameManager juego, Camera camara, UnityEngine.Events.UnityAction iniciarPartida)
    {
        this.juego = juego;
        this.camara = camara;
        jugar = iniciarPartida;
        fuente = juego.textoMensaje.font;
        lienzo = juego.textoMensaje.transform.parent.parent;
        Boton(juego.inicio.transform, PortalPlacer.Version+"   PROBAR ANCLAJE", .217f,.155f,260, () =>
        {
            EnPrueba = true;
            juego.Entrar();
        });
    }

    static RectTransform Caja(Transform padre, string nombre, float x, float y, float w, float h)
    {
        var r = (RectTransform)new GameObject(nombre,typeof(RectTransform)).transform;
        r.SetParent(padre,false);
        r.anchorMin = r.anchorMax = new Vector2(x,y);
        r.anchoredPosition = Vector2.zero;
        r.sizeDelta = new Vector2(w,h);
        return r;
    }

    static Image Fondo(RectTransform r, Color color)
    {
        var img = r.gameObject.AddComponent<Image>();
        img.raycastTarget = false;
        img.color = color;
        return img;
    }

    Text Texto(Transform padre,string nombre,float w,float h,int tam)
    {
        var t = Caja(padre,"Texto",.5f,.5f,w,h).gameObject.AddComponent<Text>();
        t.font = fuente;
        t.fontSize = tam;
        t.fontStyle = FontStyle.Bold;
        t.resizeTextForBestFit = true;
        t.resizeTextMinSize = 12;
        t.resizeTextMaxSize = tam;
        t.alignment = TextAnchor.MiddleCenter;
        t.text = nombre;
        t.raycastTarget = false;
        return t;
    }

    GameObject Boton(Transform padre,string titulo,float x,float y,float w,UnityEngine.Events.UnityAction accion)
    {
        var r = Caja(padre,titulo,x,y,w,72);
        var imagen = Fondo(r,new Color(.24f,.83f,1f,1f));
        imagen.raycastTarget = true;
        var b = r.gameObject.AddComponent<Button>();
        b.targetGraphic = imagen;
        b.onClick.AddListener(accion);
        Texto(r,titulo,w-16,62,21).color = new Color(.02f,.09f,.18f);
        return r.gameObject;
    }

    // Escala del lienzo: una unidad de dibujo = un milímetro en la escena.
    static void Trazo(Transform plano,float x,float y,float w,float h,Color color)
    {
        var r = Caja(plano,"Trazo",.5f,.5f,w,h);
        r.anchoredPosition = new Vector2(x,y);
        Fondo(r,color);
    }

    public void Marcar(Transform portal,Vector2 metros)
    {
        origen = camara.transform.rotation;
        puntoInicial = camara.transform.position;
        midiendo = true;
        dibujos = portal.GetComponentsInChildren<Renderer>(true);
        marcas = new GameObject("Referencia física del portal",typeof(RectTransform),typeof(Canvas));
        var plano = (RectTransform)marcas.transform;
        plano.SetParent(portal,false);
        var canvas = marcas.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = camara;
        plano.localScale = Vector3.one * .001f;
        plano.sizeDelta = metros*1000f;
        plano.SetLocalPositionAndRotation(Vector3.back*PortalPlacer.Separacion,Quaternion.identity);
        Color azul = new Color(0f,.94f,1f);
        Color rosa = new Color(1f,.03f,.52f);
        for (int a=-1; a<=1; a+=2)
        for (int b=-1; b<=1; b+=2)
        {
            float x = a*metros.x*500f, y = b*metros.y*500f;
            Trazo(plano,x-a*10,y,26,7,Color.black);
            Trazo(plano,x,y-b*10,7,26,Color.black);
            Trazo(plano,x-a*10,y,23,3,azul);
            Trazo(plano,x,y-b*10,3,23,azul);
        }
        Trazo(plano,0,0,32,7,Color.black);
        Trazo(plano,0,0,7,32,Color.black);
        Trazo(plano,0,0,29,3,rosa);
        Trazo(plano,0,0,3,29,rosa);
        alternar = Boton(lienzo,"VER PORTAL",.14f,.11f,194,()=>VerMarcas(!marcas.activeSelf));
        etiqueta = alternar.GetComponentInChildren<Text>();
        iniciar = Boton(lienzo,"JUGAR",.86f,.11f,180,jugar);
        VerMarcas(true);
    }

    void VerMarcas(bool mostrar)
    {
        foreach (var r in dibujos) if (r) r.forceRenderingOff = mostrar;
        marcas.SetActive(mostrar);
        etiqueta.text = mostrar ? "VER PORTAL" : "VER MARCAS";
    }

    public void QuitarMarcas()
    {
        if (!EnPrueba) return;
        EnPrueba = false;
        if (marcas) { VerMarcas(false); Object.Destroy(marcas); }
        if (alternar) { alternar.SetActive(false); Object.Destroy(alternar); }
        if (iniciar) { iniciar.SetActive(false); Object.Destroy(iniciar); }
        if (panel) { panel.SetActive(false); Object.Destroy(panel); }
        panel = null;
        proximo = 0f;
    }

    public void Mostrar(string modo,float distancia=-1f)
    {
        if (Time.unscaledTime < proximo) return;
        proximo = Time.unscaledTime + .12f;
        if (!panel)
        {
            float ancho = EnPrueba ? 860 : 364;
            var rect = Caja(lienzo,"Diagnóstico Victus",EnPrueba ? .5f : .16f, EnPrueba ? .93f : .16f,ancho,48);
            Fondo(rect,new Color(.03f,.08f,.16f,.93f));
            panel = rect.gameObject;
            estado = Texto(rect,"",ancho-16,40,EnPrueba ? 22 : 18);
        }
        string detalle = distancia>0 ? "   ·   "+distancia.ToString("F2")+" m" : "";
        if (EnPrueba && midiendo)
        {
            float grados = Quaternion.Angle(origen,camara.transform.rotation);
            float cm = Vector3.Distance(puntoInicial,camara.transform.position)*100f;
            detalle += "   ·   Giro "+grados.ToString("F0")+"°   ·   Vista "+cm.ToString("F0")+" cm";
        }
        estado.text = PortalPlacer.Version+"  |  "+modo+detalle;
    }

    public void Terminar()
    {
        if (panel && panel.activeSelf) panel.SetActive(false);
    }
}
