// RechargeStation.cs · Proyecto «Brecha AR» · AR Foundation 6
// C2: segundo póster de la sala. Si el jugador lo mantiene en el centro de
// la pantalla durante «tiempoParaRecargar» segundos, recarga la munición.

using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class RechargeStation : MonoBehaviour
{
    [SerializeField] public ARTrackedImageManager imageManager;
    [Tooltip("Name del póster de la estación en la Reference Image Library")]
    [SerializeField] public string nombreImagen = "PosterEstacion";
    [SerializeField] public PlayerWeapon arma;
    [SerializeField] public float tiempoParaRecargar = 1f;   // s enfocando
    [SerializeField] public float enfriamiento = 4f;         // s entre recargas
    [Tooltip("Holograma opcional que aparece sobre el póster")]
    [SerializeField] public GameObject hologramaPrefab;

    private ARTrackedImage estacion;
    private GameObject holograma;
    private Camera camara;
    private float tiempoEnfocando;
    private float disponibleEn;
    public float Espera => Mathf.Max(0, disponibleEn - Time.time);

    private void Start() { camara = Camera.main; }

    private void OnEnable()
    {
        if (imageManager != null) imageManager.trackablesChanged.AddListener(OnCambios);
    }

    private void OnDisable()
    {
        if (imageManager != null) imageManager.trackablesChanged.RemoveListener(OnCambios);
        Desvincular();
    }

    private void Desvincular()
    {
        estacion = null;
        if (holograma) Destroy(holograma);
        holograma = null;
        CancelarCarga();
    }

    private void CancelarCarga()
    {
        tiempoEnfocando = 0;
        if (GameManager.Instance) GameManager.Instance.MostrarRecarga(0);
    }

    private void OnApplicationPause(bool pausa) { if (pausa) CancelarCarga(); }

    private void OnCambios(ARTrackablesChangedEventArgs<ARTrackedImage> args)
    {
        foreach (ARTrackedImage image in args.added) Registrar(image);
        foreach (ARTrackedImage image in args.updated) Registrar(image);
        foreach (var par in args.removed)
            if (estacion != null && par.Key == estacion.trackableId) Desvincular();
    }

    private void Registrar(ARTrackedImage image)
    {
        if (image.referenceImage.name != nombreImagen) return;  // solo SU póster
        if (estacion != image) Desvincular();
        estacion = image;
        if (holograma == null && hologramaPrefab != null)
            holograma = Instantiate(hologramaPrefab, image.transform, false);
    }

    private void Update()
    {
        bool enfocada = GameManager.Instance.Jugando && estacion != null && estacion.isActiveAndEnabled
                        && estacion.trackingState == TrackingState.Tracking
                        && EnElCentro(estacion.transform.position);
#if UNITY_EDITOR
        if (Ensayo.activo) enfocada = GameManager.Instance.Jugando && EnElCentro(new Vector3(2,0,0));
#endif
        if (holograma && holograma.activeSelf != enfocada) holograma.SetActive(enfocada);

        GameManager.Instance.Interfaz.Estacion(enfocada, Espera, arma && arma.CargadorLleno);

        if (!enfocada || Time.time < disponibleEn || arma == null || arma.CargadorLleno)
        {
            CancelarCarga();
            return;
        }

        // Si el cuadro cruza el fin de la espera, contar únicamente la fracción
        // posterior. Mantener la mira durante los 4 s no adelanta el siguiente segundo.
        tiempoEnfocando += Mathf.Min(Time.deltaTime, Time.time - disponibleEn);
        GameManager.Instance.MostrarRecarga(tiempoEnfocando / tiempoParaRecargar);
        if (tiempoEnfocando >= tiempoParaRecargar)
        {
            arma.RecargarCompleto();
            GameManager.Instance.Mensaje("¡Munición recargada!");
            disponibleEn = Time.time + enfriamiento;
            tiempoEnfocando = 0f;
        }
    }

    // ¿El póster está cerca del centro de la pantalla?
    private bool EnElCentro(Vector3 puntoMundo)
    {
        Vector3 v = camara.WorldToViewportPoint(puntoMundo);
        return v.z > 0f && v.x > 0.36f && v.x < 0.64f && v.y > 0.36f && v.y < 0.64f;
    }
}
