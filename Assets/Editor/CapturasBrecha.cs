using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.UI;
using Object=UnityEngine.Object;

// Vistas de evidencia, generadas desde los assets del proyecto en una escena desechable.
// No se guarda ninguna modificación en los prefabs ni en la escena de juego.
public static class CapturasBrecha
{
    const int W=1920,H=1080;
    static Camera cam;
    static Canvas lienzo;
    static readonly Color menta=new Color32(92,255,194,255);
    static readonly Color azul=new Color32(125,214,255,255);
    static readonly Color gris=new Color32(166,191,219,255);

    public static void Generar()
    {
        if(!Application.isBatchMode) throw new InvalidOperationException("Ejecutar en batch fuera de Play.");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        cam=new GameObject("Vista").AddComponent<Camera>();
        cam.transform.position=new Vector3(0,0,-4);
        cam.clearFlags=CameraClearFlags.SolidColor;
        cam.backgroundColor=new Color32(7,19,38,255);
        cam.orthographic=true;
        cam.orthographicSize=.69f;
        cam.aspect=16f/9f;
        cam.enabled=false;
        cam.nearClipPlane=.01f;
        var rt=RenderTexture.GetTemporary(W,H,24,RenderTextureFormat.ARGB32);
        var previa=RenderTexture.active;
        cam.targetTexture=rt;
        var luz=new GameObject("Luz").AddComponent<Light>();
        luz.type=LightType.Directional;
        luz.intensity=.95f;
        luz.transform.rotation=Quaternion.Euler(36,-30,0);
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight=Color.gray;
        Directory.CreateDirectory("Evidencias");
        try
        {
            var lib=AssetDatabase.LoadAssetAtPath<XRReferenceImageLibrary>("Assets/Generado/Posters.asset");
            if(!Verificar.BibliotecaCorrecta(lib)) throw new InvalidOperationException("Biblioteca");
            Encabezado("02","Biblioteca de imágenes","Posters.asset");
            for(int i=0;i<lib.count;i++)
            {
                var item=lib[i];
                string ruta=AssetDatabase.GUIDToAssetPath(item.textureGuid.ToString("N"));
                var textura=AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
                if(!textura) throw new InvalidOperationException(ruta);
                int x=510+i*900;
                Foto(textura,x,542,824,582);
                Texto(item.name,x,183,800,38,menta);
                Texto(item.size.x.ToString("F3")+" m   ×   "+item.size.y.ToString("F4")+" m",x,898,800,32,Color.white);
                Texto(ruta,x,954,850,26,gris);
            }
            Guardar("EV2_Biblioteca");
            var portal=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Generado/Portal.prefab");
            var sp=portal.GetComponent<EnemySpawner>();
            Encabezado("03","Portal y núcleo","Portal.prefab");
            var modelo=(GameObject)PrefabUtility.InstantiatePrefab(portal);
            modelo.transform.SetPositionAndRotation(new Vector3(-.585f,-.046f,0),Quaternion.Euler(0,165,0));
            var nucleo=sp.nucleo;
            Texto("Portal   /   EnemySpawner",1390,256,905,43,menta);
            Texto("Salida a "+sp.puntoSalida.localPosition.z.ToString("F2")+" m   ·   "+sp.oleadas.Count+" oleadas   ·   "+sp.prefabsEnemigos.Length+" prefabs",1390,331,905,29,Color.white);
            Texto("Nucleo   /   "+nucleo.GetType().Name,1390,486,905,43,menta);
            Texto(nucleo.modeloNucleo.name+"   ·   "+nucleo.vidaMaxima+" de vida   ·   "+nucleo.colisionador.GetType().Name,1390,563,905,29,Color.white);
            Texto("Capa "+LayerMask.LayerToName(nucleo.colisionador.gameObject.layer),1390,635,905,29,gris);
            Texto("Fase final",1390,780,905,43,menta);
            Texto("Refuerzos cada "+sp.intervaloRefuerzos+" s hasta destruir el núcleo",1390,861,905,31,Color.white);
            Guardar("EV3_Portal");
            Object.DestroyImmediate(modelo);
            Encabezado("04","Prefabs de enemigos","5 modelos");
            var tipos=sp.prefabsEnemigos;
            var division=tipos[3].GetComponent<SplitOnDeath>();
            cam.orthographicSize=.73f;
            var modelos=new GameObject[5];
            for(int i=0;i<5;i++)
            {
                var tipo=i<4 ? tipos[i] : division.prefabHijo;
                var obj=modelos[i]=(GameObject)PrefabUtility.InstantiatePrefab(tipo.gameObject);
                int x=220+370*i;
                obj.transform.SetPositionAndRotation(cam.ScreenToWorldPoint(new Vector3(x,H-422,4)),Quaternion.Euler(5,163,0));
                Texto(tipo.name+".prefab",x,680,366,31,menta);
                Texto(tipo.GetType().Name,x,747,362,28,azul);
                Texto(tipo.vida+" HP   /   "+tipo.puntos+" pts",x,824,360,28,Color.white);
                Texto(tipo.velocidad.ToString("F2")+" m/s",x,881,360,28,Color.white);
                if(i==3) Texto("SplitOnDeath  × "+division.cantidad,x,952,360,25,gris);
                if(i==4) Texto("Hija del acorazado",x,952,360,25,gris);
            }
            Guardar("EV4_Enemigos");
            foreach(var obj in modelos) Object.DestroyImmediate(obj);
            if(File.Exists("Logs/Ensayo/HUD.png"))
            {
                Encabezado("05","Canvas y paneles de partida","Modo Play");
                int i=0;
                foreach(string nombre in new[]{"HUD","Nucleo","Victoria","Derrota"})
                {
                    var tex=new Texture2D(2,2);
                    tex.LoadImage(File.ReadAllBytes("Logs/Ensayo/"+nombre+".png"));
                    int y=i<2?351:806;
                    Foto(tex,506+(i%2)*908,y,Mathf.RoundToInt(416f*tex.width/tex.height),416);
                    i++;
                }
                Guardar("EV5_Canvas");
            }
        }
        finally
        {
            RenderTexture.active=previa;
            cam.targetTexture=null;
            RenderTexture.ReleaseTemporary(rt);
        }
    }

    static RectTransform Caja(int x,int y,int ancho,int alto)
    {
        var r=new GameObject("Dato",typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(lienzo.transform,false);
        r.anchoredPosition=new Vector2(x-W/2,H/2-y);
        r.sizeDelta=new Vector2(ancho,alto);
        return r;
    }

    static void Texto(string s,int x,int y,int ancho,int tam,Color color)
    {
        var t=Caja(x,y,ancho,Mathf.RoundToInt(tam*1.65f)).gameObject.AddComponent<Text>();
        t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontStyle=FontStyle.Bold;
        t.fontSize=t.resizeTextMaxSize=tam;
        t.resizeTextForBestFit=true;
        t.resizeTextMinSize=16;
        t.alignment=TextAnchor.MiddleCenter;
        t.color=color;
        t.text=s;
    }

    static void Foto(Texture2D t,int x,int y,int w,int h)
    {
        var f=Caja(x,y,w,h).gameObject.AddComponent<RawImage>();
        f.texture=t;
    }

    static void Encabezado(string numero,string titulo,string asset)
    {
        lienzo=new GameObject("Vista de evidencia",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();
        lienzo.renderMode=RenderMode.ScreenSpaceCamera;
        lienzo.worldCamera=cam;
        lienzo.planeDistance=.5f;
        Texto("EV"+numero+"   /   BRECHA AR",240,63,418,32,menta);
        Texto(titulo,960,63,960,48,Color.white);
        Texto(asset,1674,63,450,31,azul);
        Caja(960,113,1780,3).gameObject.AddComponent<Image>().color=new Color32(44,86,115,255);
        Texto(numero=="05"?"UNITY    /    ENSAYO DE ESCRITORIO CON LA ESCENA BRECHA":"UNITY    /    VISTA DE RECURSOS   +   ASSETS / GENERADO",960,1045,1800,22,gris);
    }

    static void Guardar(string nombre)
    {
        Canvas.ForceUpdateCanvases();
        cam.Render();
        RenderTexture.active=cam.targetTexture;
        var tex=new Texture2D(W,H,TextureFormat.RGB24,false);
        tex.ReadPixels(new Rect(0,0,W,H),0,0);
        tex.Apply();
        File.WriteAllBytes("Evidencias/"+nombre+".png",tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(lienzo.gameObject);
        Debug.Log("[Captura] "+nombre);
    }
}
