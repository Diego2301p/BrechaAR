using System;
using System.IO;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Media;
using Object=UnityEngine.Object;

// -batchmode -buildTarget Android -executeMethod PruebaBrecha.Ejecutar (sin -quit).
// El teclado, las poses y el reloj son simulados. Los scripts, eventos, física y escenas son los del juego.
public static class PruebaBrecha
{
    const string Llave="Brecha.PruebaEnCurso";
    const string Record="BrechaAR_Prueba_Record";
    static IEnumerator pasos;
    static int cuadro=-1, controles;
    static double limite;
    static string error;
    static bool grabar;
    static MediaEncoder video, desafios;
    static Text marca;
    static string leyenda;
    static Texture2D fotograma;
    static string Directorio=>Path.GetFullPath("Logs/Ensayo");

    public static void Ejecutar()
    {
        if(!Application.isBatchMode) throw new InvalidOperationException("Usar Unity en modo batch.");
        EditorSceneManager.OpenScene("Assets/Generado/Brecha.unity");
        Verificar.Revisar();
        CompilarBrecha.ProbarFijacion();
        Directory.CreateDirectory(Directorio);
        SessionState.SetBool("Brecha.Grabar",Array.Exists(Environment.GetCommandLineArgs(),x=>x=="-grabarEnsayo"));
        SessionState.SetBool(Llave,true);
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void Cargar()
    {
        if (!Application.isBatchMode || !SessionState.GetBool(Llave,false)) return;
        limite=EditorApplication.timeSinceStartup+180;
        grabar=SessionState.GetBool("Brecha.Grabar",false);
        EditorApplication.update+=Paso;
        Application.logMessageReceived+=RevisarLog;
    }

    static void RevisarLog(string s,string traza,LogType tipo)
    {
        if(tipo==LogType.Error || tipo==LogType.Exception || tipo==LogType.Assert)
            error=s+"\n"+traza;
    }

    static void Paso()
    {
        try
        {
            if(error!=null) throw new InvalidOperationException(error);
            if(EditorApplication.timeSinceStartup>limite) throw new TimeoutException("Tiempo del ensayo agotado");
            if(!EditorApplication.isPlaying || Time.frameCount==cuadro || Time.frameCount<4) return;
            cuadro=Time.frameCount;
            if(pasos==null) pasos=Jugar();
            if(!pasos.MoveNext()) Finalizar(0);
            else if(video!=null || (desafios!=null && leyenda!=null)) Captura(null,1440);
        }
        catch(Exception e)
        {
            Debug.LogException(e);
            Finalizar(1);
        }
    }

    static void Finalizar(int codigo)
    {
        Application.logMessageReceived-=RevisarLog;
        video?.Dispose();
        desafios?.Dispose();
        SessionState.EraseBool(Llave);
        EditorApplication.update-=Paso;
        PlayerPrefs.DeleteKey(Record);
        PlayerPrefs.Save();
        Time.captureDeltaTime=0;
        EditorApplication.Exit(codigo);
    }

    static void Exigir(bool ok,string texto)
    {
        if(!ok) throw new InvalidOperationException("Ensayo: "+texto);
        controles++;
    }

    static void Pulsar(GameObject raiz,string nombre)
    {
        var boton=raiz.transform.Find(nombre).GetComponent<Button>();
        Exigir(boton.isActiveAndEnabled && boton.IsInteractable() && boton.targetGraphic.raycastTarget,
            "Botón inactivo "+nombre);
        boton.onClick.Invoke();
    }

    static MediaEncoder AbrirVideo(string nombre)
    {
        return new MediaEncoder(Path.Combine(Directorio,nombre+".mp4"),new VideoTrackAttributes
        {
            frameRate=new MediaRational(24),width=1440,height=720,
            includeAlpha=false,bitRateMode=VideoBitrateMode.High
        });
    }

    static void Rotulo(Canvas cv)
    {
        if(!marca)
        {
            var tr=new GameObject("Rótulo de ensayo",typeof(RectTransform)).GetComponent<RectTransform>();
            tr.SetParent(cv.transform,false);
            tr.anchorMin=tr.anchorMax=new Vector2(.139f,.075f);
            tr.sizeDelta=new Vector2(340,76);
            marca=tr.gameObject.AddComponent<Text>();
            marca.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            marca.fontStyle=FontStyle.Bold;
            marca.fontSize=19;
            marca.alignment=TextAnchor.MiddleCenter;
            marca.raycastTarget=false;
            marca.color=new Color32(99,222,241,255);
        }
        marca.gameObject.SetActive(true);
        marca.text="ENSAYO EN UNITY\n"+(leyenda ?? "Cámara simulada");
    }

    static void Captura(string nombre,int ancho=1600)
    {
        var cam=Camera.main;
        var cv=GameManager.Instance.hud.GetComponentInParent<Canvas>(true);
        var rt=RenderTexture.GetTemporary(ancho,720,24,RenderTextureFormat.ARGB32);
        var previo=RenderTexture.active;
        var vieja=cam.targetTexture;
        float plano=cv.planeDistance;
        var modo=cv.renderMode;
        try
        {
            cam.targetTexture=rt;
            cv.renderMode=RenderMode.ScreenSpaceCamera;
            cv.worldCamera=cam;
            cv.planeDistance=.032f;
            if(nombre==null) Rotulo(cv);
            Canvas.ForceUpdateCanvases();
            if(nombre=="Inicio") Exigir(cv.GetComponentInChildren<InsigniaSector>().canvasRenderer.GetMesh().vertexCount>0,"Insignia sin geometría");
            cam.Render();
            RenderTexture.active=rt;
            if(nombre==null && !fotograma) fotograma=new Texture2D(ancho,720,TextureFormat.RGBA32,false);
            var pix=nombre==null ? fotograma : new Texture2D(ancho,720,TextureFormat.RGB24,false);
            pix.ReadPixels(new Rect(0,0,ancho,720),0,0);
            if(nombre!=null)
            {
                File.WriteAllBytes(Path.Combine(Directorio,nombre+".png"),pix.EncodeToPNG());
                Object.Destroy(pix);
            }
            else
            {
                if(video!=null && !video.AddFrame(pix)) throw new Exception("Fotograma de ensayo");
                if(leyenda!=null && desafios!=null && !desafios.AddFrame(pix)) throw new Exception("Fotograma de desafíos");
                marca.gameObject.SetActive(false);
            }
        }
        finally
        {
            RenderTexture.active=previo;
            cam.targetTexture=vieja;
            cv.renderMode=modo;
            cv.worldCamera=null;
            cv.planeDistance=plano;
            RenderTexture.ReleaseTemporary(rt);
            Canvas.ForceUpdateCanvases();
        }
    }

    static IEnumerator Jugar()
    {
        PlayerPrefs.DeleteKey(Record);
        Time.captureDeltaTime=1f/24f;
        yield return null;
        int max=0;
        for(int partida=1;partida<=3;partida++)
        {
            var g=GameManager.Instance;
            var e=g.GetComponent<Ensayo>();
            e.enabled=false;
            var w=e.arma;
            var r=g.GetComponent<RechargeStation>();
            var cam=e.vista;
            var frente=Quaternion.identity;
            var estacion=Quaternion.Euler(0,90,0);
            Exigir(g.Estado==GameState.Escaneando && !g.Listo && g.inicio.activeSelf && !g.hud.activeSelf,"Inicio");
            Exigir(g.Vida==8 && g.Puntaje==0 && w.Municion==12 && w.CargadorLleno,"Estado inicial");
            if(partida==1) Captura("Inicio");
            if(grabar && partida==2)
            {
                desafios=AbrirVideo("EV8_Desafios_Unity");
                video=AbrirVideo("Partida_simulada");
                leyenda="Instrucciones";
                for(int n=0;n<85;n++) yield return null;
                leyenda=null;
            }
            Pulsar(g.inicio,"EMPEZAR");
            e.Abrir();
            e.Abrir();
            yield return null;
            var sp=Object.FindFirstObjectByType<EnemySpawner>();
            Exigir(sp && Object.FindObjectsByType<EnemySpawner>(FindObjectsSortMode.None).Length==1,"Portal único en ensayo");
            Exigir(g.Jugando && g.hud.activeSelf && !sp.nucleo.Activo && !sp.nucleo.colisionador.enabled,"Fase inicial");
            Exigir(!g.GetComponent<DamageFlash>().destello.raycastTarget && w.modeloArma.IsChildOf(cam),"Entrada");
            Debug.Log("[Ensayo] Partida "+partida+" iniciada.");
            if(partida==1)
            {
                if(grabar) video=AbrirVideo("Recarga_simulada");
                cam.rotation=Quaternion.Euler(0,-80,0);
                Pulsar(g.hud,"DISPARAR");
                Pulsar(g.hud,"DISPARAR");
                Exigir(w.Municion==11 && g.Puntaje==0,"Cadencia y fallo");
                for(int n=0;n<150 && w.Municion>0;n++) {w.Disparar();yield return null;}
                Exigir(w.Municion==0 && g.textoMunicion.text.Contains("EN-03"),"Aviso de cargador agotado");
                cam.rotation=frente;
                for(int n=0;n<30;n++) { w.Disparar();yield return null; }
                Exigir(w.Municion==0 && !g.barraRecarga.gameObject.activeSelf,"El portal no debe recargar");
                cam.rotation=estacion;
                for(int n=0;n<13;n++) yield return null;
                Exigir(g.barraRecarga.fillAmount>.35f && g.barraRecarga.fillAmount<.75f && w.Municion==0,"Recarga parcial");
                Captura("Recarga");
                cam.rotation=frente;
                yield return null;
                yield return null;
                Exigir(g.barraRecarga.fillAmount==0,"Interrupción");
                cam.rotation=estacion;
                for(int n=0;n<20;n++) yield return null;
                Exigir(w.Municion==0,"No anticipar recarga");
                for(int n=0;n<8;n++) yield return null;
                Exigir(w.Municion==12 && r.Espera>3.5f,"Carga completa y enfriamiento");
                w.Disparar();
                for(int n=0;n<30;n++) yield return null;
                Exigir(w.Municion==11 && g.barraRecarga.fillAmount==0,"No recargar durante la espera");
                Captura("Espera");
                if(grabar) { video.Dispose();video=null; }
                cam.rotation=frente;
                bool destello=false;
                for(int n=0;n<750 && g.Jugando;n++)
                {
                    if(g.GetComponent<DamageFlash>().destello.color.a>0) destello=true;
                    yield return null;
                }
                Exigir(destello && g.Vida==0 && g.Estado==GameState.Derrota && g.panelDerrota.activeSelf,"Daño y derrota");
                Captura("Derrota");
                Debug.Log("[Ensayo] Acierto negativo, cadencia, vacío, recarga parcial, interrupción, espera, daño y derrota correctos.");
            }
            else
            {
                bool zigzag=false,division=false,refuerzo=false,barra=false,oleada2=false,oleada3=false,vista=false;
                float inicio=Time.time;
                int cargas=0;
                bool recargando=false, capturoNucleo=false;
                float lateral=0, hasta=0, momentoNucleo=0;
                bool medusaVista=false, criasVistas=false, puntosVistos=false;
                for(int n=0;n<4200 && g.Jugando;n++)
                {
                    var enemigos=Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None);
                    if(w.CapacidadActual==14) oleada2=true;
                    if(w.CapacidadActual==19) oleada3=true;
                    Enemy objetivo=null;
                    float cerca=100;
                    foreach(var enemigo in enemigos)
                    {
                        if(enemigo is EnemyZigZag) zigzag=true;
                        if(enemigo.name.StartsWith("Cria")) division=true;
                        float d=Vector3.Distance(cam.position,enemigo.transform.position);
                        if(d<cerca) { cerca=d; objetivo=enemigo; }
                    }
                    if(sp.nucleo.Activo)
                    {
                        if(momentoNucleo==0) momentoNucleo=Time.time;
                        if(enemigos.Length>0) refuerzo=true;
                        if(sp.nucleo.VidaRestante<30 && g.barraNucleo.fillAmount>0 && g.barraNucleo.fillAmount<1) barra=true;
                    }
                    if(!vista && objetivo && cerca<1.9f && partida==2)
                    {
                        Captura("HUD",1280);
                        vista=true;
                    }
                    if(partida==2)
                    {
                        if(leyenda!=null && Time.time>hasta) leyenda=null;
                        if(!puntosVistos && g.Puntaje>0)
                        {
                            puntosVistos=true;
                            Exigir(g.hud.transform.Find("Puntos flotantes").gameObject.activeSelf,"Puntos flotantes");
                            leyenda="Puntos flotantes"; hasta=Time.time+1.1f;
                            Captura("Puntos");
                        }
                        if(!medusaVista && objetivo is EnemyZigZag)
                        {
                            medusaVista=true; leyenda="Medusa en zigzag"; hasta=Time.time+2.45f;
                        }
                        if(!criasVistas && objetivo && objetivo.GetComponent<SplitOnDeath>())
                        {
                            criasVistas=true; leyenda="División del acorazado"; hasta=Time.time+3.05f;
                        }
                        if(leyenda=="Medusa en zigzag" && objetivo is EnemyZigZag && Time.time<hasta-.5f)
                        {
                            lateral=Mathf.Max(lateral,Mathf.Abs(objetivo.transform.position.x));
                            cam.rotation=frente;
                            yield return null;
                            continue;
                        }
                        if(leyenda=="División del acorazado" && division && Time.time<hasta-1.1f)
                        {
                            cam.rotation=frente;
                            yield return null;
                            continue;
                        }
                    }
                    if(w.Municion==0 || (!objetivo && !sp.nucleo.Activo && !w.CargadorLleno &&
                        g.textoOleada.text.Contains("EN-03") && r.Espera<=0)) recargando=true;
                    if(recargando && w.CargadorLleno) { recargando=false;cargas++; }
                    if(recargando) cam.rotation=estacion;
                    else if(objetivo && (vista || partida==3))
                    {
                        cam.rotation=Quaternion.LookRotation(objetivo.transform.position-cam.position);
                        w.Disparar();
                    }
                    else
                    {
                        cam.rotation=frente;
                        if(sp.nucleo.Activo && refuerzo && (partida!=2 || Time.time-momentoNucleo>8.3f))
                        {
                            if(partida==2 && sp.nucleo.VidaRestante==22 && !capturoNucleo) { Captura("Nucleo"); capturoNucleo=true; }
                            w.Disparar();
                        }
                    }
                    yield return null;
                }
                Exigir(oleada2 && oleada3 && zigzag && division,"Avance y desafíos");
                if(partida==2) Exigir(lateral>.04f && criasVistas && puntosVistos,"Movimiento lateral y puntos");
                Exigir(refuerzo && barra && cargas>0,"Núcleo, refuerzos y recargas");
                Exigir(g.Estado==GameState.Victoria && g.panelVictoria.activeSelf && g.Puntaje>0,"Victoria tras el núcleo");
                if(partida==2) Captura("Victoria");
                Debug.Log($"[Ensayo] Victoria {partida}. Puntos {g.Puntaje}, vida {g.Vida}, recargas {cargas}, tiempo simulado {Time.time-inicio:F1} s. Zigzag, crías, refuerzos y barra comprobados.");
            }
            max=Math.Max(max,g.Puntaje);
            Exigir(PlayerPrefs.GetInt(Record,0)==max && g.GetComponent<HighScore>().textoRecord.text.Contains(max.ToString()),"Récord");
            if(grabar && partida>1)
            {
                leyenda=partida==2 ? "Récord guardado" : "Récord después de reiniciar";
                for(int n=0;n<57;n++) yield return null;
                leyenda=null;
                if(video!=null) { video.Dispose();video=null; }
                if(partida==3) { desafios.Dispose();desafios=null; }
            }
            Pulsar(g.panelVictoria.activeSelf ? g.panelVictoria : g.panelDerrota,"REINICIAR");
            for(int n=0;n<5;n++)yield return null;
            Exigir(GameManager.Instance!=g && !GameManager.Instance.Listo && GameManager.Instance.inicio.activeSelf &&
                GameManager.Instance.Vida==8 && !Object.FindFirstObjectByType<EnemySpawner>(),"Reinicio limpio");
        }
        Debug.Log("[Ensayo] OK · "+controles+" controles · 3 partidas seguidas, 3 reinicios. Simulación en Unity, sin cámara física.");
    }
}
