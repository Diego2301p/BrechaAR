using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Events;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.ARSubsystems;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Unity.XR.CoreUtils;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem.XR;

public static class Montaje
{
    const string D="Assets/Generado/";
    const string escena=D+"Brecha.unity";
    const BuildTargetGroup android=BuildTargetGroup.Android;
    [InitializeOnLoadMethod]
    static void Inicio(){ EditorApplication.delayCall+=PrimeraVez; }
    static void PrimeraVez(){
        if(Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(escena)) return;
        if(EditorApplication.isUpdating || EditorApplication.isCompiling){ EditorApplication.delayCall+=PrimeraVez; return; }
        Crear();
    }
    [MenuItem("Brecha/1 Generar escena y prefabs")]
    public static void Crear(){
        if(EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if(File.Exists(escena) && !EditorUtility.DisplayDialog("Regenerar","Se reemplazarán la escena y los recursos de Generado.","Continuar","Cancelar")) return;
        if(!AssetDatabase.IsValidFolder("Assets/Generado")) AssetDatabase.CreateFolder("Assets","Generado");
        var s=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var lib=Biblioteca();
        var sesion=new GameObject("AR Session",typeof(ARSession),typeof(ARInputManager));
        var root=new GameObject("XR Origin");
        var offset=Nodo("Camera Offset",root.transform);
        var cam=Nodo("Main Camera",offset.transform).gameObject.AddComponent<Camera>();
        cam.tag="MainCamera";cam.nearClipPlane=.025f;cam.farClipPlane=40;
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=C("091629");
        cam.gameObject.AddComponent<AudioListener>();
        cam.gameObject.AddComponent<ARCameraManager>();
        cam.gameObject.AddComponent<ARCameraBackground>();
        var driver=cam.gameObject.AddComponent<TrackedPoseDriver>();
        driver.ignoreTrackingState=true;
        driver.positionInput=new InputActionProperty(new InputAction("Posicion",InputActionType.Value,"<HandheldARInputDevice>/devicePosition"));
        driver.rotationInput=new InputActionProperty(new InputAction("Rotacion",InputActionType.Value,"<HandheldARInputDevice>/deviceRotation"));
        var origin=root.AddComponent<XROrigin>();
        origin.Camera=cam;origin.CameraFloorOffsetObject=offset.gameObject;origin.CameraYOffset=0;
        var im=root.AddComponent<ARTrackedImageManager>();
        root.AddComponent<ARAnchorManager>();
        var datos=new SerializedObject(im);
        var biblioteca=datos.FindProperty("m_SerializedLibrary");
        if(biblioteca!=null){biblioteca.objectReferenceValue=lib;datos.ApplyModifiedPropertiesWithoutUndo();}
        else im.referenceLibrary=lib;
        var sys=new GameObject("GameSystems");
        var gm=sys.AddComponent<GameManager>();gm.vidaMaxima=8;
        var pp=sys.AddComponent<PortalPlacer>();pp.imageManager=im;
        var rs=sys.AddComponent<RechargeStation>();rs.imageManager=im;
        var pw=sys.AddComponent<PlayerWeapon>();rs.arma=pw;pw.camara=cam;
        pw.audioSource=sys.AddComponent<AudioSource>();
        pw.sonidoDisparo=Clip("Pulso");pw.sonidoRecarga=Clip("Carga");pw.sonidoVacio=Clip("Vacio");pw.impactoFX=Clip("Impacto");
        Arte(pp,rs,pw,cam);
        Interfaz(gm,pw,sys.AddComponent<DamageFlash>(),sys.AddComponent<HighScore>());
        var sim=sys.AddComponent<Ensayo>();sim.sesion=sesion;sim.vista=cam.transform;sim.portal=pp;sim.arma=pw;sim.celda=rs.hologramaPrefab;
        var ev=new GameObject("EventSystem",typeof(EventSystem)).AddComponent<InputSystemUIInputModule>();
        ev.AssignDefaultActions();
        EditorSceneManager.SaveScene(s,escena);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(escena,true)};
        AssetDatabase.SaveAssets();
        Configurar();
    }
    [MenuItem("Brecha/2 Configurar Android y ARCore")]
    public static void Configurar(){
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
        PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android,false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,new[]{GraphicsDeviceType.OpenGLES3});
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android,"cl.diegoahumada.brechaar");
        XRGeneralSettingsPerBuildTarget xr;
        if(!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey,out xr) || !xr){
            xr=AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(D+"XR.asset");
            if(!xr){xr=ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();AssetDatabase.CreateAsset(xr,D+"XR.asset");}
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey,xr,true);
        }
        if(!xr.HasSettingsForBuildTarget(android)) xr.CreateDefaultSettingsForBuildTarget(android);
        if(!xr.HasManagerSettingsForBuildTarget(android)) xr.CreateDefaultManagerSettingsForBuildTarget(android);
        var m=xr.ManagerSettingsForBuildTarget(android);
        var general=xr.SettingsForBuildTarget(android);
        var settings=new SerializedObject(general);
        var inicioXR=settings.FindProperty("m_InitManagerOnStart");
        if(inicioXR!=null){inicioXR.boolValue=true;settings.ApplyModifiedPropertiesWithoutUndo();}
        if(!XRPackageMetadataStore.AssignLoader(m,"UnityEngine.XR.ARCore.ARCoreLoader",android) && m.activeLoaders.Count==0)
            Debug.LogWarning("Activa ARCore en XR Plug-in Management > Android.");
        EditorUtility.SetDirty(m);EditorUtility.SetDirty(general);EditorUtility.SetDirty(xr);AssetDatabase.SaveAssets();
    }
    static XRReferenceImageLibrary Biblioteca(){
        var lib=AssetDatabase.LoadAssetAtPath<XRReferenceImageLibrary>(D+"Posters.asset");
        if(!lib){lib=ScriptableObject.CreateInstance<XRReferenceImageLibrary>();AssetDatabase.CreateAsset(lib,D+"Posters.asset");}
        while(lib.count>0) lib.RemoveAt(0);
        foreach(string nombre in new[]{"PosterPortal","PosterEstacion"}){
            string path="Assets/Posters/"+nombre+".jpg";
            var imp=(TextureImporter)AssetImporter.GetAtPath(path);
            imp.npotScale=TextureImporterNPOTScale.None;imp.textureCompression=TextureImporterCompression.Uncompressed;
            imp.isReadable=true;imp.SaveAndReimport();
            int i=lib.count;lib.Add();lib.SetTexture(i,AssetDatabase.LoadAssetAtPath<Texture2D>(path),false);
            lib.SetName(i,nombre);lib.SetSpecifySize(i,true);lib.SetSize(i,CompilarBrecha.TamanoImpreso);
        }
        EditorUtility.SetDirty(lib);AssetDatabase.SaveAssets();return lib;
    }
    static AudioClip Clip(string n)=>AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/"+n+".wav");
    static Color C(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}
    static Transform Nodo(string n,Transform p=null){
        var t=new GameObject(n).transform;t.SetParent(p,false);return t;
    }
    static Material Mat(string n,string hex){
        var path=D+n+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(m,path);}
        var tex=new Texture2D(64,64);
        for(int y=0;y<64;y++)for(int x=0;x<64;x++){
            float k=(y%16==0 || x%32==0)?.72f:.93f+.07f*Mathf.Sin(.3f*y);
            tex.SetPixel(x,y,new Color(k,k,k));
        }
        tex.Apply();File.WriteAllBytes(D+n+".png",tex.EncodeToPNG());Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(D+n+".png");m.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(D+n+".png");
        m.color=C(hex);m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",C(hex)*.47f);EditorUtility.SetDirty(m);return m;
    }
    static Transform Pieza(Transform p,Material m,float x,float y,float z,float w,float h,float d,bool esfera=false){
        var g=GameObject.CreatePrimitive(esfera?PrimitiveType.Sphere:PrimitiveType.Cube);
        Object.DestroyImmediate(g.GetComponent<Collider>());g.name=m.name;
        g.GetComponent<Renderer>().sharedMaterial=m;
        var t=g.transform;t.SetParent(p,false);t.localPosition=new Vector3(x,y,z);t.localScale=new Vector3(w,h,d);return t;
    }
    static void Animar(Transform t,float giro,float pulso=0){
        var a=t.gameObject.AddComponent<Orbita>();a.giro=Vector3.forward*giro;a.pulso=pulso;
    }
    static void Aro(Transform p,Material m,float r,float vel,int num){
        var a=Nodo("Anillo",p);Animar(a,vel);
        for(int i=0;i<num;i++){
            float u=i*2*Mathf.PI/num;
            Pieza(a,m,r*Mathf.Cos(u),r*Mathf.Sin(u),0,.035f,5.3f*r/num,.033f).localRotation=Quaternion.Euler(0,0,360f*i/num);
        }
    }
    static GameObject Guardar(Transform t){
        var g=PrefabUtility.SaveAsPrefabAsset(t.gameObject,D+t.name+".prefab");Object.DestroyImmediate(t.gameObject);return g;
    }
    // La pauta reserva una capa para los colliders de los enemigos y el
    // reactor. Nunca renombrar una capa en uso al actualizar un proyecto.
    static int ObtenerCapa()
    {
        int existente=LayerMask.NameToLayer("Enemigos");
        if(existente>=0)return existente;
        var ajustes=AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if(ajustes!=null && ajustes.Length>0 && ajustes[0])
        {
            var tags=new SerializedObject(ajustes[0]);
            var capas=tags.FindProperty("layers");
            if(capas!=null)
            {
                int libre=-1;
                for(int i=8;i<capas.arraySize && i<32;i++)
                {
                    string nombre=capas.GetArrayElementAtIndex(i).stringValue;
                    if(nombre=="Enemigos")return i;
                    if(libre<0 && string.IsNullOrEmpty(nombre))libre=i;
                }
                if(libre>=0)
                {
                    capas.GetArrayElementAtIndex(libre).stringValue="Enemigos";
                    tags.ApplyModifiedProperties();
                    AssetDatabase.SaveAssets();
                    return libre;
                }
            }
        }
        Debug.LogWarning("[Brecha] Crea una capa de usuario Enemigos en Tags and Layers y usa Brecha > 7.");
        return -1;
    }

    [MenuItem("Brecha/7 Configurar capa Enemigos")]
    public static void ConfigurarObjetivos()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode ||
           UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=escena)
        {
            Debug.LogError("[Brecha] Abre Assets/Generado/Brecha.unity y sal de Play.");
            return;
        }
        var p=Object.FindFirstObjectByType<PortalPlacer>();
        var arma=Object.FindFirstObjectByType<PlayerWeapon>();
        var sp=p && p.portalPrefab ? p.portalPrefab.GetComponent<EnemySpawner>() : null;
        if(!arma || !Verificar.Enemigos(sp) || !sp.nucleo || !sp.nucleo.colisionador)
        {
            Debug.LogError("[Brecha] Revisa primero el montaje con Brecha > 3.");
            return;
        }
        var tipos=sp.prefabsEnemigos;
        var cria=tipos[3].GetComponent<SplitOnDeath>().prefabHijo;
        var objetivos=new[]{tipos[0].GetComponent<Collider>(),tipos[1].GetComponent<Collider>(),
            tipos[2].GetComponent<Collider>(),tipos[3].GetComponent<Collider>(),
            cria.GetComponent<Collider>(),sp.nucleo.colisionador};
        foreach(var objetivo in objetivos)
        {
            if(!objetivo || !PrefabUtility.IsPartOfPrefabAsset(objetivo) ||
               !AssetDatabase.GetAssetPath(objetivo.transform.root.gameObject).StartsWith(D,System.StringComparison.Ordinal))
            {
                Debug.LogError("[Brecha] Revisa los colliders. Solo se actualizan los prefabs de Assets/Generado.");
                return;
            }
        }
        int capa=ObtenerCapa();
        if(capa<0)return;
        foreach(var objetivo in objetivos)
        {
            var go=objetivo.gameObject;
            if(go.layer==capa)continue;
            go.layer=capa;
            EditorUtility.SetDirty(go);
            PrefabUtility.SavePrefabAsset(go.transform.root.gameObject,out bool guardado);
            if(!guardado)throw new System.InvalidOperationException("No se pudo guardar la capa de "+go.name);
        }
        if(arma.capasObjetivo.value!=(1<<capa))
        {
            Undo.RecordObject(arma,"Asignar la capa Enemigos");
            arma.capasObjetivo=1<<capa;
            EditorSceneManager.MarkSceneDirty(arma.gameObject.scene);
        }
        if(!Verificar.Capas(sp,arma,capa))
            throw new System.InvalidOperationException("No se conservó la capa de los objetivos. Comprueba Console.");
        Debug.Log("[Brecha] Capa Enemigos configurada en los cuatro tipos, las crías, el núcleo y la mira. Guarda la escena.");
    }

    static void Arte(PortalPlacer pp,RechargeStation rs,PlayerWeapon pw,Camera cam){
        var metal=Mat("Grafito","233556");var verde=Mat("Iones","54FFBA");var azul=Mat("Hielo","44DFFF");
        var rojo=Mat("Coral","FF514D");var lila=Mat("Nebulosa","9863FF");var oro=Mat("Solar","FFB32F");
        var luz=Mat("Luz","F5FFFF");
        var sol=Nodo("Luz orbital").gameObject.AddComponent<Light>();sol.type=LightType.Directional;sol.transform.rotation=Quaternion.Euler(40,-35,0);
        RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=Color.gray;
        var spark=Nodo("Destello");
        Pieza(spark,luz,0,0,0,.04f,.04f,.04f,true);
        for(int i=0;i<4;i++) Pieza(spark,verde,0,0,0,.14f,.006f,.008f).localRotation=Quaternion.Euler(0,0,45*i);
        pw.chispa=Guardar(spark);
        var gun=Nodo("Emisor",cam.transform);pw.modeloArma=gun;
        gun.localPosition=new Vector3(.068f,-.065f,.16f);gun.localRotation=Quaternion.Euler(-7,-10,0);
        Pieza(gun,metal,0,0,0,.056f,.052f,.15f);
        Pieza(gun,verde,0,.028f,0,.018f,.007f,.12f);
        Pieza(gun,azul,0,0,.075f,.043f,.043f,.033f,true);
        for(int i=0;i<4;i++) Pieza(gun,azul,-.029f,0,.024f*i-.045f,.004f,.023f,.01f);
        var cell=Nodo("Celda");var face=Nodo("Bateria",cell);
        face.localRotation=Quaternion.Euler(90,0,0);face.localPosition=Vector3.up*.04f;
        Pieza(face,metal,0,0,0,.18f,.09f,.025f);
        for(int i=-2;i<=2;i++) Pieza(face,verde,i*.032f,0,0,.023f,.065f,.03f);
        Pieza(face,verde,.096f,0,0,.01f,.035f,.02f);Animar(face,0,.06f);rs.hologramaPrefab=Guardar(cell);
        int capa=ObtenerCapa();
        if(capa>=0)pw.capasObjetivo=1<<capa;
        var tipos=new Enemy[5];
        for(int i=4;i>=0;i--){
            var t=Nodo(new[]{"Explorador","Dron","Medusa","Acorazado","Cria"}[i]);
            var e=i==2?(Enemy)t.gameObject.AddComponent<EnemyZigZag>():t.gameObject.AddComponent<Enemy>();
            e.vida=new[]{2,1,1,4,1}[i];e.puntos=new[]{10,15,20,30,5}[i];e.velocidad=new[]{.35f,.6f,.4f,.25f,.35f}[i];
            if(capa>=0)t.gameObject.layer=capa;
            t.gameObject.AddComponent<SphereCollider>().radius=new[]{.15f,.15f,.15f,.21f,.105f}[i];
            var v=Nodo("Cuerpo",t);Animar(v,0,.045f);
            if(i==4)v.localScale=Vector3.one*.65f;
            if(i==1){
                Pieza(v,metal,0,0,0,.37f,.09f,.27f,true);Pieza(v,oro,0,0,0,.31f,.12f,.21f,true);
                Pieza(v,azul,0,.06f,0,.15f,.13f,.15f,true);
            }else if(i==2){
                Pieza(v,lila,0,.055f,0,.26f,.19f,.23f,true);
                for(int j=-2;j<=2;j++)Pieza(v,azul,j*.042f,-.06f,0,.018f,.19f-.03f*Mathf.Abs(j),.019f,true);
            }else{
                var piel=i==3?rojo:verde;
                Pieza(v,piel,0,.035f,0,.25f,.21f,.2f,true);Pieza(v,metal,0,-.078f,0,.16f,.15f,.14f,true);
                foreach(int j in new[]{-1,1}){
                    Pieza(v,metal,j*.051f,.04f,.086f,.082f,.055f,.04f,true).localRotation=Quaternion.Euler(0,0,20*j);
                    Pieza(v,piel,j*.11f,-.073f,0,.052f,.105f,.06f,true);
                    if(i==3)Pieza(v,oro,j*.145f,-.02f,0,.102f,.14f,.19f);
                }
                if(i==3)t.gameObject.AddComponent<SplitOnDeath>().prefabHijo=tipos[4];
            }
            tipos[i]=Guardar(t).GetComponent<Enemy>();
        }
        var p=Nodo("Portal");var sp=p.gameObject.AddComponent<EnemySpawner>();
        sp.prefabsEnemigos=new[]{tipos[0],tipos[1],tipos[2],tipos[3]};
        sp.puntoSalida=Nodo("Salida",p);sp.puntoSalida.localPosition=Vector3.forward*.21f;
        Pieza(p,metal,0,0,0,.79f,.79f,.045f,true);
        Aro(p,azul,.405f,26,24);Aro(p,lila,.35f,-42,16);
        var reactor=Nodo("Nucleo",p);reactor.localPosition=Vector3.forward*.09f;
        var core=reactor.gameObject.AddComponent<PortalCore>();sp.nucleo=core;
        if(capa>=0)reactor.gameObject.layer=capa;
        var col=reactor.gameObject.AddComponent<SphereCollider>();col.radius=.23f;core.colisionador=col;
        var mod=Nodo("Reactor",reactor);core.modeloNucleo=mod.gameObject;
        Pieza(mod,rojo,0,0,0,.38f,.38f,.23f,true);Aro(mod,oro,.215f,80,10);Animar(mod,0,.08f);
        pp.portalPrefab=Guardar(p);
    }
    static RectTransform Caja(Transform p,string n,float x,float y,float w,float h){
        var r=(RectTransform)new GameObject(n,typeof(RectTransform)).transform;
        r.SetParent(p,false);r.anchorMin=r.anchorMax=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);return r;
    }
    static Image Fondo(Transform p,string n,float x,float y,float w,float h,string hex){
        var r=Caja(p,n,x,y,w,h);
        if(w==0){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;}
        var a=r.gameObject.AddComponent<Image>();a.color=C(hex);a.raycastTarget=false;return a;
    }
    static Text Texto(Transform p,string n,float x,float y,float w,int tam,string hex="F2FBFF"){
        var r=Caja(p,n,x,y,w,tam*1.6f);
        var t=r.gameObject.AddComponent<Text>();t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize=tam;t.fontStyle=FontStyle.Bold;t.alignment=TextAnchor.MiddleCenter;t.color=C(hex);t.text=n;
        t.raycastTarget=false;t.resizeTextForBestFit=true;t.resizeTextMinSize=12;t.resizeTextMaxSize=tam;
        var sombra=r.gameObject.AddComponent<Shadow>();sombra.effectColor=C("041124B0");
        return t;
    }
    static void Boton(Transform p,string n,float x,float y,UnityEngine.Events.UnityAction accion){
        var a=Fondo(p,n,x,y,226,84,"4EFFBC");a.raycastTarget=true;
        var b=a.gameObject.AddComponent<Button>();b.targetGraphic=a;
        Texto(a.transform,n,.5f,.5f,209,25,"082139");
        UnityEventTools.AddPersistentListener(b.onClick,accion);
    }
    static Image Barra(Transform p,string n,float y,float ancho,string color){
        var baseB=Fondo(p,n,.5f,y,ancho,16,"142041");
        var img=Fondo(baseB.transform,"Progreso",.5f,.5f,ancho,16,color);
        img.sprite=AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        img.type=Image.Type.Filled;img.fillMethod=Image.FillMethod.Horizontal;img.fillOrigin=0;
        return img;
    }
    static void Interfaz(GameManager g, PlayerWeapon pw, DamageFlash flash, HighScore hs){
        var cv=new GameObject("Canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        cv.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
        var sc=cv.GetComponent<CanvasScaler>();sc.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution=new Vector2(1280,720);sc.matchWidthOrHeight=.45f;
        var c=cv.transform;
        var hud=Fondo(c,"HUD",0,0,0,0,"00000000").transform;g.hud=hud.gameObject;
        var top=Fondo(hud,"Estado",.5f,.927f,1010,70,"081629F2").transform;
        g.textoVida=Texto(top,"Vida",.12f,.5f,192,28,"5AFFBC");
        g.textoOleada=Texto(top,"Oleada",.36f,.5f,232,27);
        g.textoPuntaje=Texto(top,"Puntaje",.625f,.5f,260,27);
        g.textoMunicion=Texto(top,"12 / 12",.885f,.5f,200,30,"63E9FF");
        Fondo(hud,"Mira H",.5f,.5f,28,4,"FFFFFF");
        Fondo(hud,"Mira V",.5f,.5f,4,28,"FFFFFF");
        Fondo(hud,"Centro",.5f,.5f,5,5,"172544");
        Boton(hud,"DISPARAR",.835f,.16f,pw.Disparar);
        g.barraRecarga=Barra(hud,"Recarga",.41f,260,"57FFBA");
        g.barraRecarga.transform.parent.gameObject.AddComponent<BarraVisible>().relleno=g.barraRecarga;
        g.panelNucleo=Fondo(hud,"Panel núcleo",.5f,.808f,426,68,"081629EE").gameObject;
        Texto(g.panelNucleo.transform,"REACTOR",.5f,.72f,320,21);
        g.barraNucleo=Barra(g.panelNucleo.transform,"Resistencia",.25f,386,"FF594C");
        flash.destello=Fondo(c,"Daño",0,0,0,0,"FF223000");
        var aviso=Fondo(c,"Avisos",.5f,.075f,548,60,"081629E8");
        g.textoMensaje=Texto(aviso.transform,"Centra el portal",.5f,.5f,522,23);
        foreach(bool win in new[]{true,false}){
            var panel=Fondo(c,win?"Victoria":"Derrota",0,0,0,0,"061326F8").transform;
            Texto(panel,win?"BRECHA SELLADA":"SEÑAL PERDIDA",.5f,.74f,910,58,win?"52FFB9":"FF836D");
            Boton(panel,"REINICIAR",.5f,.235f,g.Reiniciar);
            if(win)g.panelVictoria=panel.gameObject;else g.panelDerrota=panel.gameObject;
            panel.gameObject.SetActive(false);
        }
        g.resumen=Texto(c,"",.5f,.565f,660,42);
        hs.textoRecord=Texto(c,"",.5f,.452f,600,28,"69DBFF");
        var inicio=Fondo(c,"Instrucciones",0,0,0,0,"071429FA").transform;
        g.inicio=inicio.gameObject;
        Texto(inicio,"S E C T O R    /    0 3",.5f,.862f,630,24,"55FFC1");
        Texto(inicio,"BRECHA  AR",.5f,.728f,940,78);
        Texto(inicio,"01     Centra el póster del portal para iniciar la invasión.",.5f,.56f,930,28);
        Texto(inicio,"02     Apunta con la mira y pulsa DISPARAR. Tienes 12 cargas.",.5f,.477f,970,28);
        Texto(inicio,"03     Centra EN-03 durante un segundo para recargar.",.5f,.394f,930,28);
        Texto(inicio,"Supera tres oleadas y destruye el reactor.",.5f,.302f,880,25,"64DAFF");
        Boton(inicio,"EMPEZAR",.5f,.155f,g.Entrar);
    }
}
