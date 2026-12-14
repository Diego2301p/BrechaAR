using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public enum GameState { Escaneando, Jugando, Victoria, Derrota }

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Jugador")]
    [SerializeField] public int vidaMaxima = 5;

    [Header("Textos (uGUI)")]
    [SerializeField] public Text textoVida;
    [SerializeField] public Text textoPuntaje;
    [SerializeField] public Text textoOleada;
    [SerializeField] public Text textoMunicion;
    [SerializeField] public Text textoMensaje;

    [Header("Barras (Image tipo Filled)")]
    [SerializeField] public Image barraRecarga;        // progreso en la estación
    [SerializeField] public GameObject panelNucleo;     // contenedor de la barra
    [SerializeField] public Image barraNucleo;         // vida del núcleo

    [Header("Paneles")]
    [SerializeField] public GameObject hud;
    [SerializeField] public GameObject panelVictoria;
    [SerializeField] public GameObject panelDerrota;

    public GameState Estado { get; private set; } = GameState.Escaneando;
    public bool Jugando => Estado == GameState.Jugando;
    public int Puntaje => puntaje;

    // Otros scripts pueden reaccionar al daño (destello, vibración…).
    public event Action AlRecibirDanio;

    public GameObject inicio;
    public Text resumen;
    public bool Listo { get; private set; }
    public void Entrar()
    {
        if (Listo) return;
        inicio.SetActive(false);
        Listo = true;
        Mensaje("Centra el póster del portal");
    }
    private int vida;
    private int puntaje;
    private const int UmbralRecarga = 3;
    private bool avisoRecarga;
    private Color colorContador;
    private Vector2 tamanoContador;

    public int Vida => vida;
    public InterfazSector Interfaz { get; private set; }
    private float ocultarAviso;

    private void Awake()
    {
        Instance = this;
        Interfaz = gameObject.AddComponent<InterfazSector>();
        Interfaz.Preparar(this);
    }

    private void Update()
    {
        if (Jugando && ocultarAviso > 0 && Time.time >= ocultarAviso)
        {
            ocultarAviso = 0;
            textoMensaje.transform.parent.gameObject.SetActive(false);
        }
    }

    private void Start()
    {
        vida = vidaMaxima;
        if (hud != null) hud.SetActive(false);
        if (panelVictoria != null) panelVictoria.SetActive(false);
        if (panelDerrota != null) panelDerrota.SetActive(false);
        MostrarRecarga(0f);
        MostrarNucleo(0f);
        Mensaje("Apunta al póster del portal");
        ActualizarHUD();
    }

    // PortalPlacer → cuando aparece el portal.
    public void IniciarPartida(EnemySpawner spawner)
    {
        if (Estado != GameState.Escaneando) return;
        Estado = GameState.Jugando;
        if (hud != null) hud.SetActive(true);
        if (spawner != null) spawner.Comenzar();
        else Debug.LogWarning("El Prefab del portal no tiene EnemySpawner.");
        Mensaje("Portal abierto · Toma distancia para defenderte");
    }

    public void MostrarOleada(int numero, int total)
    {
        if (textoOleada != null) textoOleada.text = "Oleada " + numero + "/" + total;
        Mensaje(numero == total ? "¡Oleada final!" : "Oleada " + numero);
    }

    public void MostrarMunicion(int actual, int maxima)
    {
        bool poca = actual <= UmbralRecarga && actual < maxima;
        if (textoMunicion != null)
        {
            // El contador queda visible aunque otro mensaje anuncie la oleada o el núcleo.
            if (poca && !avisoRecarga)
            {
                colorContador = textoMunicion.color;
                tamanoContador = textoMunicion.rectTransform.sizeDelta;
                textoMunicion.rectTransform.sizeDelta = new Vector2(tamanoContador.x, 62f);
            }
            if (poca)
                textoMunicion.color = actual == 0 ? new Color(1f, .43f, .39f) : new Color(1f, .83f, .26f);
            else if (avisoRecarga)
            {
                textoMunicion.color = colorContador;
                textoMunicion.rectTransform.sizeDelta = tamanoContador;
            }
            textoMunicion.text = actual + " / " + maxima + (poca ? "\nRECARGA EN-03" : "\nCARGAS");
            avisoRecarga = poca;
        }
        if (actual == 0) Mensaje("Sin munición · Recarga en EN-03");
        else if (poca) Mensaje((actual == 1 ? "Queda 1 carga" : "Quedan " + actual + " cargas") +
                                " · Recarga en EN-03");
    }

    public void MostrarRecarga(float progreso)          // 0 = oculta
    {
        if (barraRecarga == null) return;
        if (barraRecarga.gameObject.activeSelf != (progreso > 0f))
            barraRecarga.gameObject.SetActive(progreso > 0f);
        barraRecarga.fillAmount = Mathf.Clamp01(progreso);
    }

    public void MostrarNucleo(float vidaRelativa)       // 0 = oculta
    {
        if (panelNucleo != null) panelNucleo.SetActive(vidaRelativa > 0f);
        if (barraNucleo != null) barraNucleo.fillAmount = Mathf.Clamp01(vidaRelativa);
    }

    public void SumarPuntos(int puntos)
    {
        if (!Jugando) return;
        puntaje += puntos;
        Interfaz.Puntos(puntos);
        ActualizarHUD();
    }

    public void RecibirDanio(int danio)
    {
        if (!Jugando) return;
        vida = Mathf.Max(0, vida - danio);
        ActualizarHUD();
        if (AlRecibirDanio != null) AlRecibirDanio();
        if (vida == 0) Terminar(false);
    }

    // PortalCore → cuando el núcleo es destruido.
    public void GanarPartida()
    {
        if (Jugando) Terminar(true);
    }

    private void Terminar(bool gano)
    {
        Estado = gano ? GameState.Victoria : GameState.Derrota;
        GetComponent<HighScore>().Guardar();
        resumen.text = puntaje + " PTS";
        foreach (var e in FindObjectsByType<Enemy>(FindObjectsSortMode.None)) Destroy(e.gameObject);
        foreach (var p in FindObjectsByType<EnemySpawner>(FindObjectsSortMode.None)) Destroy(p.gameObject);
        if (hud != null) hud.SetActive(false);
        if (panelVictoria != null) panelVictoria.SetActive(gano);
        if (panelDerrota != null) panelDerrota.SetActive(!gano);
        MostrarNucleo(0f);
        Mensaje(gano ? "¡Brecha cerrada!" : "La brecha te superó");
    }

    public void Reiniciar()                              // botón Reiniciar
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void Mensaje(string texto)
    {
        if (!textoMensaje) return;
        textoMensaje.text = texto;
        textoMensaje.transform.parent.gameObject.SetActive(Jugando || Estado == GameState.Escaneando);
        ocultarAviso = Jugando ? Time.time + 2.6f : 0;
    }

    private void ActualizarHUD()
    {
        if (textoVida != null) textoVida.text = "VIDA   " + vida + " / " + vidaMaxima;
        if (textoPuntaje != null) textoPuntaje.text = puntaje + " PTS";
        Interfaz.Vidas(vida);
    }
}
