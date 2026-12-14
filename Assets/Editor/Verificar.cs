using UnityEditor;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEditor.XR.Management;
public static class Verificar
{
    // Admitir el área impresa con márgenes, el formato A4 completo o
    // anchos medidos por separado en las dos referencias originales.
    public static bool MedidaValida(XRReferenceImage imagen)
    {
        Vector2 s=imagen.size;
        return imagen.specifySize && s.x>.04f && s.x<=3f && s.y>0f &&
            Mathf.Abs(s.y/s.x-848f/1200f)<.01f;
    }

    // La biblioteca puede tener dos nombres correctos y las fotografías
    // intercambiadas. Comparar los GUID de la biblioteca y los dos JPG.
    static bool ImagenCorrecta(XRReferenceImage imagen,string nombre)
    {
        if(imagen.name!=nombre || !MedidaValida(imagen))return false;
        string ruta="Assets/Posters/"+nombre+".jpg";
        return System.Guid.TryParse(AssetDatabase.AssetPathToGUID(ruta),out var original) &&
               original!=System.Guid.Empty && imagen.textureGuid==original;
    }

    public static bool BibliotecaCorrecta(XRReferenceImageLibrary lib)
    {
        return lib && lib.count==2 && ImagenCorrecta(lib[0],"PosterPortal")
            && ImagenCorrecta(lib[1],"PosterEstacion");
    }

    public static bool Conexiones(PortalPlacer p,RechargeStation r,XRReferenceImageLibrary lib)
    {
        return lib && p && r && p.imageManager && p.imageManager==r.imageManager &&
            (p.imageManager.referenceLibrary as XRReferenceImageLibrary)==lib &&
            p.nombreImagen=="PosterPortal" && r.nombreImagen=="PosterEstacion" &&
            !p.imageManager.trackedImagePrefab;
    }

    public static bool Enemigos(EnemySpawner sp)
    {
        var tipos=sp ? sp.prefabsEnemigos : null;
        if(tipos==null || tipos.Length!=4 || !tipos[0] || !tipos[1] ||
           !tipos[2] || !(tipos[2] is EnemyZigZag) || !tipos[3])return false;
        var division=tipos[3].GetComponent<SplitOnDeath>();
        return division && division.prefabHijo;
    }

    public static bool Capas(EnemySpawner sp,PlayerWeapon arma,int capa)
    {
        if(capa<0 || !arma || arma.capasObjetivo.value!=(1<<capa) ||
           !Enemigos(sp) || !sp.nucleo || !sp.nucleo.colisionador ||
           sp.nucleo.colisionador.gameObject.layer!=capa)return false;
        foreach(var tipo in sp.prefabsEnemigos)
            if(!tipo.GetComponent<Collider>() || tipo.gameObject.layer!=capa)return false;
        var cria=sp.prefabsEnemigos[3].GetComponent<SplitOnDeath>().prefabHijo;
        return cria.GetComponent<Collider>() && cria.gameObject.layer==capa;
    }

    static int errores;
    static void Probar(bool ok,string nombre){
        if(!ok){errores++;Debug.LogError("Revisar "+nombre);}
    }
    [MenuItem("Brecha/3 Revisar montaje")]
    public static void Revisar(){
        errores=0;
        var lib=AssetDatabase.LoadAssetAtPath<XRReferenceImageLibrary>("Assets/Generado/Posters.asset");
        Probar(BibliotecaCorrecta(lib),"fotografías, nombres y medidas de la biblioteca");
        var p=Object.FindFirstObjectByType<PortalPlacer>();
        var r=Object.FindFirstObjectByType<RechargeStation>();
        Probar(Conexiones(p,r,lib) && r.arma && r.hologramaPrefab,
            "conexiones de pósters. Deja Tracked Image Prefab en None");
        var sp=p && p.portalPrefab?p.portalPrefab.GetComponent<EnemySpawner>():null;
        Probar(sp && sp.oleadas!=null && sp.oleadas.Count==3 && sp.nucleo && sp.nucleo.colisionador && sp.nucleo.modeloNucleo,"portal y reactor");
        Probar(Enemigos(sp),"enemigos y desafíos");
        var g=Object.FindFirstObjectByType<GameManager>();
        Probar(g && g.panelVictoria && g.panelDerrota && g.barraRecarga && g.barraNucleo && g.inicio &&
            g.resumen && g.GetComponent<HighScore>() && g.GetComponent<HighScore>().textoRecord,"Canvas");
        var w=Object.FindFirstObjectByType<PlayerWeapon>();
        Probar(w && w.camara && w.modeloArma && w.chispa && w.sonidoDisparo && w.impactoFX && w.sonidoRecarga && w.sonidoVacio,"emisor y audio");
        Probar(Capas(sp,w,LayerMask.NameToLayer("Enemigos")),
            "la capa de los objetivos. Usa Brecha > 7 Configurar capa Enemigos y guarda la escena");
        var xr=XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);
        bool ar=false;
        if(xr && xr.Manager) foreach(var loader in xr.Manager.activeLoaders) if(loader && loader.GetType().Name=="ARCoreLoader") ar=true;
        Probar(ar,"ARCore en Android");
        if (Application.isBatchMode) { if(errores>0) throw new System.InvalidOperationException("Fallos en montaje: "+errores); return; }
        EditorUtility.DisplayDialog("Brecha AR",errores==0?"Referencias correctas. Falta comprobar la partida en Android.":"Revisiones pendientes: "+errores+". Consulta Console.","Aceptar");
    }
}
