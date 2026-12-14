using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.ARSubsystems;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.ARSubsystems;
using Target = UnityEditor.Build.NamedBuildTarget;

public static class CompilarBrecha
{
    const string escena="Assets/Generado/Brecha.unity";
    const string biblioteca="Assets/Generado/Posters.asset";
    const string idPrueba="cl.diegoahumada.brechaar.victus";

    [MenuItem("Brecha/4 Crear APK Android")]
    public static void CrearAPK() => Compilar(false);

    [MenuItem("Brecha/5 Crear APK de prueba Victus")]
    public static void CrearVictus() => Compilar(true);

    static void Medir(XRReferenceImageLibrary lib, Vector2 a, Vector2 b)
    {
        lib.SetSize(0,a);
        lib.SetSize(1,b);
        EditorUtility.SetDirty(lib);
        AssetDatabase.SaveAssets();
    }

    // Medida horizontal del área impresa entre los dos bordes de color.
    const float AnchoImpreso = .274f;
    const float AltoImpreso = AnchoImpreso * 848f / 1200f;

    public static Vector2 TamanoImpreso => new Vector2(AnchoImpreso,AltoImpreso);

    static bool ConfigurarImpresion(XRReferenceImageLibrary lib)
    {
        Vector2 portal=lib[0].size, estacion=lib[1].size;
        bool usarImpresos;
        if(Application.isBatchMode)
        {
            // El .bat adapta el valor A4 del generador y respeta medidas personalizadas.
            usarImpresos=Mathf.Abs(portal.x-.297f)<.0001f && Mathf.Abs(estacion.x-.297f)<.0001f;
        }
        else
        {
            string actual=(portal.x*100f).ToString("F1")+" cm (portal) y "+
                (estacion.x*100f).ToString("F1")+" cm (estación)";
            int opcion=EditorUtility.DisplayDialogComplex("Brecha AR 2.1 · Pósters impresos",
                "Elige el ancho del dibujo sin los márgenes blancos.\n\n"+
                "Usar 27,4 cm guarda la medida en los dos pósters del proyecto.\n"+
                "Conservar medidas usa "+actual+".",
                "Usar 27,4 cm","Cancelar","Conservar medidas");
            if(opcion==1)return false;
            usarImpresos=opcion==0;
        }
        if(usarImpresos)
        {
            if(!Application.isBatchMode)Undo.RecordObject(lib,"Calibrar pósters impresos de Brecha AR");
            var tam=TamanoImpreso;
            lib.SetSpecifySize(0,true);
            lib.SetSpecifySize(1,true);
            Medir(lib,tam,tam);
            for(int i=0;i<2;i++)
                Exigir(lib[i].specifySize && Mathf.Abs(lib[i].size.x-AnchoImpreso)<.0001f,
                    "No se guardó el ancho de "+lib[i].name+".");
        }
        for(int i=0;i<2;i++)
        {
            Exigir(Verificar.MedidaValida(lib[i]),"Revisa Specify Size y el ancho de "+lib[i].name+".");
            Debug.Log("[Brecha] "+lib[i].name+" · "+Mathf.RoundToInt(lib[i].size.x*1000f)+" mm de ancho.");
        }
        return true;
    }

    static void Compilar(bool prueba)
    {
        Exigir(!EditorApplication.isPlayingOrWillChangePlaymode,"Sal de Play antes de crear el APK.");
        if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.Android)
            throw new System.InvalidOperationException("Selecciona Android en Build Profiles y pulsa Switch Profile.");
        if(!File.Exists(escena)) Montaje.Crear();
        if(!File.Exists(escena)) throw new FileNotFoundException(escena);
        if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(escena);
        Montaje.Configurar();
        AssetDatabase.SaveAssets();
        var lib=AssetDatabase.LoadAssetAtPath<XRReferenceImageLibrary>(biblioteca);
        if(!lib || lib.count!=2 || lib[0].name!="PosterPortal" || lib[1].name!="PosterEstacion")
            throw new System.InvalidOperationException("Revisa la biblioteca Posters y el orden de las imágenes.");
        if(!prueba && !ConfigurarImpresion(lib))return;
        if(Application.isBatchMode) Verificar.Revisar();
        var portal=RevisarPortal();
        ProbarGeometria(portal.portalPrefab);
        Vector2 a=lib[0].size, b=lib[1].size;
        string original=PlayerSettings.GetApplicationIdentifier(Target.Android);
        string producto=PlayerSettings.productName;
        string archivo=prueba?"BrechaAR_Victus_2_1.apk":"BrechaAR.apk";
        string versionAnterior=PlayerSettings.bundleVersion;
        int codigoAnterior=PlayerSettings.Android.bundleVersionCode;
        var destino=Path.GetFullPath(Path.Combine(Application.dataPath,"..","APK",archivo));
        Directory.CreateDirectory(Path.GetDirectoryName(destino));
        EditorUserBuildSettings.buildAppBundle=false;
        EditorUserBuildSettings.exportAsGoogleAndroidProject=false;
        PlayerSettings.Android.useCustomKeystore=false;
        try
        {
            PlayerSettings.bundleVersion=prueba ? PortalPlacer.Version : "2.1.2";
            PlayerSettings.Android.bundleVersionCode=Mathf.Max(prueba ? 22 : 23,codigoAnterior);
            if(prueba)
            {
                PlayerSettings.SetApplicationIdentifier(Target.Android,idPrueba);
                PlayerSettings.productName="Brecha AR Victus "+PortalPlacer.Version;
                // PDF A4 centrado en la captura de Chrome del panel de 15,6 pulgadas.
                float ancho=portal.anchoVictusCm*.01f;
                if(!(ancho>=.05f && ancho<=3f))
                    throw new System.InvalidOperationException("Revisa Ancho Victus Cm en GameSystems (en centímetros).");
                Vector2 tam=new Vector2(ancho,ancho*210f/297f);
                Debug.Log("[Brecha] Ancho físico Victus: "+portal.anchoVictusCm.ToString("F1")+" cm.");
                Medir(lib,tam,tam);
            }
            var reporte=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes=new[]{escena},locationPathName=destino,
                target=BuildTarget.Android,options=BuildOptions.None
            });
            if(reporte.summary.result!=BuildResult.Succeeded || !File.Exists(destino))
                throw new System.InvalidOperationException("No se pudo crear el APK. Revisa el registro de Unity.");
        }
        finally
        {
            PlayerSettings.bundleVersion=versionAnterior;
            PlayerSettings.Android.bundleVersionCode=codigoAnterior;
            if(prueba)
            {
                PlayerSettings.SetApplicationIdentifier(Target.Android,original);
                PlayerSettings.productName=producto;
                Medir(lib,a,b);
            }
        }
        Debug.Log("APK listo en "+destino);
        if(!Application.isBatchMode) EditorUtility.RevealInFinder(destino);
    }

    static void Exigir(bool correcto, string texto)
    {
        if (!correcto) throw new System.InvalidOperationException("[Brecha "+PortalPlacer.Version+"] "+texto);
    }

    static bool TieneEntrada(UnityEngine.InputSystem.InputAction accion,string control)
    {
        if(accion==null)return false;
        foreach(var entrada in accion.bindings)
            if(string.Equals(entrada.effectivePath,"<HandheldARInputDevice>/"+control,
                System.StringComparison.OrdinalIgnoreCase))return true;
        return false;
    }

    static PortalPlacer RevisarPortal()
    {
        var lista=Object.FindObjectsByType<PortalPlacer>(FindObjectsSortMode.None);
        Exigir(lista.Length==1 && lista[0].enabled && lista[0].gameObject.activeInHierarchy,"Se necesita un solo PortalPlacer activo.");
        var p=lista[0];
        Exigir(p.nombreImagen=="PosterPortal" && p.imageManager && p.imageManager.enabled,
            "Comprueba el Image Manager y Nombre Imagen en GameSystems.");
        var lib=AssetDatabase.LoadAssetAtPath<XRReferenceImageLibrary>(biblioteca);
        Exigir(Verificar.BibliotecaCorrecta(lib),
            "Revisa las imágenes de Posters.asset. Usa PosterPortal.jpg y PosterEstacion.jpg en ese orden, con tamaño físico.");
        Exigir(!p.imageManager.trackedImagePrefab,
            "En XR Origin > AR Tracked Image Manager deja Tracked Image Prefab en None para evitar duplicados.");
        var estaciones=Object.FindObjectsByType<RechargeStation>(FindObjectsSortMode.None);
        Exigir(estaciones.Length==1 && estaciones[0].enabled && estaciones[0].arma &&
            Verificar.Conexiones(p,estaciones[0],lib),
            "Ambos scripts deben usar Posters.asset y el mismo gestor. Asigna PosterPortal y PosterEstacion.");
        Exigir(Object.FindObjectsByType<ARTrackedImageManager>(FindObjectsSortMode.None).Length==1 &&
            p.imageManager.gameObject.activeInHierarchy,"Se necesita un único gestor de imágenes en XR Origin.");
        Exigir(Object.FindObjectsByType<EnemySpawner>(FindObjectsSortMode.None).Length==0,
            "La escena ya contiene un portal. Elimina la copia de la jerarquía y conserva el prefab asignado en GameSystems.");
        var anclas=Object.FindObjectsByType<ARAnchorManager>(FindObjectsSortMode.None);
        Exigir(anclas.Length==0 || (anclas.Length==1 && anclas[0].gameObject==p.imageManager.gameObject),
            "Deja un solo AR Anchor Manager, en el mismo XR Origin que AR Tracked Image Manager.");
        if(anclas.Length==0)Debug.Log("[Brecha] Se añadirá AR Anchor Manager al iniciar la escena en Android.");
        var s=p.portalPrefab ? p.portalPrefab.GetComponent<EnemySpawner>() : null;
        Exigir(s && s.puntoSalida && s.nucleo && s.puntoSalida.IsChildOf(s.transform) &&
            s.nucleo.transform.IsChildOf(s.transform),"Falta la salida o el núcleo dentro del portal.");
        Exigir(s.enabled && s.gameObject.activeSelf && s.oleadas!=null && s.oleadas.Count==3 &&
            Verificar.Enemigos(s),"Revisa el prefab del portal, sus tres oleadas, los enemigos y las crías.");
        if(!Verificar.Capas(s,estaciones[0].arma,LayerMask.NameToLayer("Enemigos")))
            Debug.LogWarning("[Brecha] Usa Brecha > 7 Configurar capa Enemigos, guarda y vuelve a compilar para limitar la mira a los objetivos.");
        var c=Object.FindFirstObjectByType<ARCameraManager>();
        var driver=c ? c.GetComponent<TrackedPoseDriver>() : null;
        var fondo=c ? c.GetComponent<ARCameraBackground>() : null;
        var cam=c ? c.GetComponent<Camera>() : null;
        Exigir(c && c.enabled && cam && cam.enabled && c.CompareTag("MainCamera") && fondo && fondo.enabled &&
            driver && driver.enabled && TieneEntrada(driver.positionInput.action,"devicePosition") &&
            TieneEntrada(driver.rotationInput.action,"deviceRotation"),
            "Revisa Main Camera, AR Camera Background y las entradas de posición y rotación de Tracked Pose Driver.");
        var sesiones=Object.FindObjectsByType<ARSession>(FindObjectsSortMode.None);
        var entradas=Object.FindObjectsByType<ARInputManager>(FindObjectsSortMode.None);
        Exigir(sesiones.Length==1 && sesiones[0].enabled && entradas.Length==1 && entradas[0].enabled &&
            Object.FindObjectsByType<ARCameraManager>(FindObjectsSortMode.None).Length==1,
            "Revisa que AR Session, AR Input Manager y AR Camera Manager estén activos y sin duplicar.");
        var origen=p.imageManager.GetComponent<Unity.XR.CoreUtils.XROrigin>();
        Exigir(origen && origen.enabled && origen.Camera==cam &&
            (origen.transform.lossyScale-Vector3.one).sqrMagnitude<.000001f,
            "Asigna la cámara de RA a XR Origin y deja su escala en (1, 1, 1).");
        Exigir(!p.imageManager.transform.IsChildOf(c.transform) && c.transform.IsChildOf(p.imageManager.transform),
            "La cámara y el gestor de imágenes deben compartir el XR Origin de Brecha.");
        return p;
    }

    [MenuItem("Brecha/6 Comprobar fijación 2.1")]
    public static void ProbarFijacion()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)
            throw new System.InvalidOperationException("Sal del modo Play para ejecutar la comprobación.");
        ProbarGeometria(RevisarPortal().portalPrefab);
    }

    static void ProbarGeometria(GameObject prefab)
    {
        Exigir(prefab && prefab.GetComponent<EnemySpawner>(),"Falta el prefab Portal en Generado.");
        Exigir(!prefab.GetComponent<Orbita>() && !prefab.GetComponent<Animator>() &&
            !prefab.GetComponent<Rigidbody>(),"La raíz del portal debe estar libre de movimiento.");
        Exigir(PortalPlacer.ProbarPlantilla(),
            "Revisa PlantillaPortal.bytes y PatronBrecha.bytes en Assets/Resources. Vuelve a extraer el parche completo.");
        var sala=new ReferenciaFija();
        var pared=new Vector3(0,0,.74f);
        var origen=new Pose(Vector3.zero,Quaternion.identity);
        sala.Iniciar(pared,origen);
        sala.Avanzar(origen,true,true,.01f,true,Quaternion.identity);
        var saltoAR=new Pose(Vector3.right*13.4f,Quaternion.Euler(0,97,0));
        sala.Avanzar(saltoAR,true,true,.06f,true,Quaternion.identity);
        Exigir(sala.Protegida && sala.Vista.position==Vector3.zero &&
            Quaternion.Angle(sala.Vista.rotation,Quaternion.identity)<.1f,
            "Un salto de posición o giro de AR desplazó la vista.");
        var nueva=pared+Vector3.right*.24f;
        Exigir(!sala.Observar(nueva,.07f) && sala.Vista.position==Vector3.zero,
            "Una lectura óptica aislada movió la referencia.");
        Exigir(sala.Observar(nueva,.12f) && sala.Centro==pared &&
            Vector3.Distance(sala.Vista.position+nueva,pared)<.0001f,
            "No se recuperó el centro del dibujo en el segundo cuadro.");
        Pose ajuste=sala.Origen(saltoAR);
        Exigir(Vector3.Distance(ajuste.position+ajuste.rotation*saltoAR.position,
            sala.Vista.position)<.0001f,"Error al corregir la pose del XR Origin.");
        sala.Avanzar(origen,true,true,.16f,true,Quaternion.Euler(0,30,0));
        Exigir(Quaternion.Angle(sala.Vista.rotation,Quaternion.Euler(0,30,0))<.1f &&
            sala.Centro==pared,"El giro del móvil desplazó el centro.");
        var temporal=EditorSceneManager.NewPreviewScene();
        try
        {
            var movil=new Pose(Vector3.zero,Quaternion.identity);
            var centro=new Vector3(0,0,.65f);
            // Un dato erróneo al comienzo, durante o al final no debe bastar.
            foreach(int pico in new[]{0,1,9,29})
            {
                var salto=new FijacionUnica();
                for(int i=0;i<30;i++)
                    Exigir(!salto.Medir(centro,Vector3.right*(i==pico ? .045f : 0f),i*.03f),
                        "Un único salto de posición abrió el portal.");
            }
            var deriva=new FijacionUnica();
            for(int i=0;i<500;i++)
                Exigir(!deriva.Medir(centro,Vector3.right*(i*.0001f),i*.03f),
                    "Se acumuló la deriva lenta como desplazamiento.");
            var barrido=new FijacionUnica();
            for(int i=0;i<60;i++)
                barrido.Medir(centro,Vector3.right*(.03f*Mathf.Sin(i*.16f)),i*.03f);
            Exigir(barrido.Fijada,"Falló el barrido de 6 cm de un lado a otro.");
            var fija=new FijacionUnica();
            for(int i=0;i<30;i++)
            {
                movil.rotation=Quaternion.Euler(0,2f*i,0);
                Exigir(!fija.Medir(centro,movil.position,i*.03f),
                    "Un giro sin traslación bastó para confirmar la posición.");
            }
            fija.Interrumpir();
            for(int i=0;i<35;i++)
            {
                movil.position=Vector3.right*(i*.005f);
                Exigir(!fija.Medir(centro+movil.position,movil.position,1f+i*.03f),
                    "Se aceptó un punto que viajaba con la cámara.");
            }
            fija.Interrumpir();
            movil.rotation=Quaternion.identity;
            int aperturas=0;
            for(int i=0;i<30;i++)
            {
                movil.position=Vector3.right*(i*.005f);
                if(fija.Medir(centro,movil.position,3f+i*.03f))aperturas++;
            }
            Exigir(fija.Fijada && aperturas==1 && fija.Centro==centro,
                "Debe fijarse una sola vez sobre el póster estable.");
            var portal=((GameObject)PrefabUtility.InstantiatePrefab(prefab,temporal)).transform;
            portal.SetPositionAndRotation(fija.Lugar.position,fija.Lugar.rotation);
            var sp=portal.GetComponent<EnemySpawner>();
            Exigir(sp.puntoSalida && sp.nucleo && sp.puntoSalida.IsChildOf(portal) &&
                sp.nucleo.transform.IsChildOf(portal),"Revisa la salida y el núcleo del prefab.");
            Vector3 sitio=portal.position, salida=sp.puntoSalida.position, nucleo=sp.nucleo.transform.position;
            Quaternion giro=portal.rotation;
            Exigir(!portal.parent && (sitio-centro-portal.forward*PortalPlacer.Separacion).sqrMagnitude<1e-8f,
                "La colocación inicial del portal es incorrecta.");
            movil.position=Vector3.zero;
            float previa=Vector3.Distance(movil.position,sitio);
            for(int i=1;i<=100;i++)
            {
                movil.position=Vector3.back*(i*.013f);
                // Datos posteriores falsos, pérdida de imagen y redetección.
                if(i%5==0)fija.Interrumpir();
                if(fija.Medir(movil.position+Vector3.forward*.5f,movil.position,5f+i*.03f))
                    aperturas++;
                float actual=Vector3.Distance(movil.position,fija.Lugar.position);
                Exigir(actual>previa+.012f && fija.Lugar.position==sitio &&
                    fija.Lugar.rotation==giro && fija.Centro==centro,"El portal acompaña el retroceso.");
                previa=actual;
            }
            movil.rotation=Quaternion.Euler(0,180,0);
            Exigir(Vector3.Dot(movil.rotation*Vector3.forward,sitio-movil.position)<0,
                "El portal no quedó detrás del observador al girar.");
            movil.rotation=Quaternion.identity;
            fija.Interrumpir();
            for(int i=0;i<50;i++)
            {
                movil.position=Vector3.right*(i*.005f);
                if(fija.Medir(centro+Vector3.right,movil.position,9f+i*.03f))aperturas++;
            }
            Exigir(aperturas==1 && fija.Lugar.position==sitio && fija.Lugar.rotation==giro &&
                portal.position==sitio && sp.puntoSalida.position==salida &&
                sp.nucleo.transform.position==nucleo && !portal.parent,
                "Se desplazó o se volvió a abrir el portal.");
            Debug.Log("[Brecha 2.1] Fijación única superada. Plantilla y recuperación correctas. Falta validar el seguimiento real en Android.");
        }
        finally { EditorSceneManager.ClosePreviewScene(temporal); }
    }
}
