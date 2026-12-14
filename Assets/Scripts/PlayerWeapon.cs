// PlayerWeapon.cs · Proyecto «Brecha AR»
// C5: disparo desde la mira (centro de la pantalla) con cadencia y
// munición limitada. Se recarga en la estación (RechargeStation).

using UnityEngine;

public class PlayerWeapon : MonoBehaviour
{
    [SerializeField] public Camera camara;
    [SerializeField] public int danio = 1;
    [SerializeField] public float alcance = 15f;
    [SerializeField] public float cadencia = 0.25f;        // s entre disparos
    [SerializeField] public int municionMaxima = 12;       // capacidad inicial
    [Header("Cargas adicionales al pasar de oleada")]
    [SerializeField] private int extraOleada2 = 2;
    [SerializeField] private int extraOleada3 = 5;
    [SerializeField] public LayerMask capasObjetivo = ~0;  // capa «Enemigos»

    [Header("Efectos (opcionales)")]
    [SerializeField] public Transform modeloArma;          // hijo de Main Camera
    [SerializeField] public float retroceso = 0.02f;
    [SerializeField] public ParticleSystem fogonazo;
    [SerializeField] public AudioSource audioSource;
    [SerializeField] public AudioClip sonidoDisparo;
    [SerializeField] public AudioClip sonidoVacio;
    [SerializeField] public AudioClip sonidoRecarga;

    public AudioClip impactoFX;
    public GameObject chispa;
    private int municion;
    private float proximoDisparo;
    private Vector3 posicionArma;

    public int CapacidadActual { get; private set; }
    public int Municion => municion;
    public bool CargadorLleno => municion == CapacidadActual;

    private void Start()
    {
        if (camara == null) camara = Camera.main;
        if (modeloArma != null) posicionArma = modeloArma.localPosition;
        CapacidadActual = Mathf.Max(1, municionMaxima);
        municion = CapacidadActual;
        GameManager.Instance.MostrarMunicion(municion, CapacidadActual);
    }

    // Se amplía al iniciar el descanso. Solo EN-03 llena el espacio nuevo.
    public void PrepararOleada(int numero)
    {
        if (!GameManager.Instance.Jugando || numero < 2 || numero > 3) return;
        // Calcular desde la base evita sumar dos veces la misma mejora.
        int objetivo = Mathf.Max(1, municionMaxima) + Mathf.Max(0, extraOleada2);
        if (numero == 3) objetivo += Mathf.Max(0, extraOleada3);
        if (objetivo <= CapacidadActual) return;
        CapacidadActual = objetivo;
        GameManager.Instance.MostrarMunicion(municion, CapacidadActual);
    }

    private void Update()
    {
        if (modeloArma != null)
            modeloArma.localPosition = Vector3.Lerp(modeloArma.localPosition, posicionArma, 10f * Time.deltaTime);
    }

    // Botón «Disparar» → On Click
    public void Disparar()
    {
        if (!GameManager.Instance.Jugando || Time.time < proximoDisparo) return;
        proximoDisparo = Time.time + cadencia;

        if (municion <= 0)
        {
            Sonar(sonidoVacio);
            GameManager.Instance.Mensaje("¡Sin munición! Busca la estación");
            return;
        }
        municion--;
        var pulso=Instantiate(chispa, modeloArma.TransformPoint(new Vector3(0,0,.095f)),camara.transform.rotation,camara.transform);
        pulso.transform.localScale=Vector3.one*.52f;
        Destroy(pulso,.07f);
        GameManager.Instance.MostrarMunicion(municion, CapacidadActual);

        if (fogonazo != null) fogonazo.Play();
        Sonar(sonidoDisparo);
        if (modeloArma != null) modeloArma.localPosition = posicionArma - Vector3.forward * retroceso;

        Ray rayo = camara.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        if (Physics.Raycast(rayo, out RaycastHit impacto, alcance, capasObjetivo, QueryTriggerInteraction.Ignore))
        {
            Enemy enemigo = impacto.collider.GetComponentInParent<Enemy>();
            PortalCore nucleo = enemigo ? null : impacto.collider.GetComponentInParent<PortalCore>();
            if (!enemigo && (!nucleo || !nucleo.Activo)) return;
            GameManager.Instance.Interfaz.Acierto();
            Sonar(impactoFX);
            Destroy(Instantiate(chispa,impacto.point,Quaternion.identity),.14f);
            if (enemigo) enemigo.RecibirDisparo(danio, impacto.point);
            else nucleo.RecibirDisparo(danio, impacto.point);
        }
    }

    // RechargeStation → al completar la recarga.
    public void RecargarCompleto()
    {
        municion = CapacidadActual;
        GameManager.Instance.MostrarMunicion(municion, CapacidadActual);
        Sonar(sonidoRecarga);
    }

    private void Sonar(AudioClip clip)
    {
        if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);
    }
}
