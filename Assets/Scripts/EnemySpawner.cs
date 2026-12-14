// EnemySpawner.cs · Proyecto «Brecha AR»
// C3: oleadas desde el portal. Al terminar la última, activa el núcleo (C6)
// y sigue enviando refuerzos mientras el núcleo resista.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Oleada
{
    public int cantidad = 5;                  // enemigos de la oleada
    public float intervalo = 3f;              // segundos entre enemigos
    public float multiplicadorVelocidad = 1f; // 1 = velocidad base
}

public class EnemySpawner : MonoBehaviour
{
    [SerializeField] public Enemy[] prefabsEnemigos;     // al menos 2 tipos (C4)
    [SerializeField] public Transform puntoSalida;
    // Los prefabs anteriores guardaban una pausa de 3 s en el Inspector.
    // Separar los tiempos para que la pausa nueva también rija en esas copias.
    private const float EsperaInicial = 3f;
    private const float DescansoEntreOleadas = 5f;
    private const float VelocidadOleadaTres = 1.4f;
    [SerializeField] public List<Oleada> oleadas = new List<Oleada>
    {
        new Oleada { cantidad = 5,  intervalo = 3f,   multiplicadorVelocidad = 1f },
        new Oleada { cantidad = 8,  intervalo = 2.5f, multiplicadorVelocidad = 1.2f },
        new Oleada { cantidad = 12, intervalo = 2f,   multiplicadorVelocidad = VelocidadOleadaTres },
    };

    [Header("Fase final")]
    [SerializeField] public PortalCore nucleo;           // hijo del portal
    [SerializeField] public float intervaloRefuerzos = 4f;

    // Los enemigos comparten las correcciones de la sala sin heredar el giro de los aros.
    public Transform ReferenciaSala { get; set; }

    private readonly List<Enemy> vivos = new List<Enemy>();
    private int enviados, previstos, numero;
    private Camera vista;
    private float siguiente;
    private bool iniciado, enDescanso;
    private static readonly int[] TiposFinales = {3,1,2,0,1,2};

    // Presenta el avance sin tapar los avisos de munición o recarga.
    private void Update()
    {
        if (!iniciado || enDescanso || !GameManager.Instance.Jugando || Time.time < siguiente) return;
        siguiente = Time.time + .15f;
        vivos.RemoveAll(e => e == null);
        var texto = GameManager.Instance.textoOleada;
        if (texto == null) return;
        bool final = nucleo && nucleo.Activo;
        string fase = final ? "REACTOR" : $"Oleada {numero}/{oleadas.Count}";
        string detalle = final ? $"Núcleo {nucleo.VidaRestante}/{nucleo.vidaMaxima}" :
            $"Salieron {enviados}/{previstos} · Vivos {vivos.Count}";
        if (vista && (final || vivos.Count > 0))
        {
            Vector3 centro = final ? nucleo.transform.position : vivos[0].transform.position;
            Vector3 v = vista.WorldToViewportPoint(centro);
            if (v.z < 0 || v.x < 0 || v.x > 1 || v.y < 0 || v.y > 1)
            {
                Vector3 local = vista.transform.InverseTransformPoint(centro);
                string giro = local.z > 0 && v.x >= 0 && v.x <= 1 ?
                    (local.y > 0 ? "arriba" : "abajo") : (local.x < 0 ? "izquierda" : "derecha");
                detalle = (final ? "Núcleo" : $"Vivos {vivos.Count}") + " · " + giro;
            }
        }
        texto.text = fase + "\n" + detalle;
    }

    public void Comenzar()
    {
        if (iniciado) return;
        // Un prefab creado con la prueba anterior puede conservar el factor 0,5.
        // Recuperar el original también en esa copia, sin regenerar el portal.
        if (oleadas.Count >= 3 && oleadas[2].multiplicadorVelocidad == 0.5f)
            oleadas[2].multiplicadorVelocidad = VelocidadOleadaTres;
        iniciado = true;
        vista = Camera.main;
        var t = GameManager.Instance.textoOleada;
        if (t) { t.rectTransform.sizeDelta = new Vector2(284,66); t.resizeTextMaxSize = 23; }
        StartCoroutine(EjecutarOleadas());
    }

    private IEnumerator EjecutarOleadas()
    {
        for (int i = 0; i < oleadas.Count; i++)
        {
            numero = i + 1;
            previstos = oleadas[i].cantidad;
            enviados = 0;
            GameManager.Instance.MostrarOleada(numero, oleadas.Count);
            if (i == 0) yield return new WaitForSeconds(EsperaInicial);

            for (int n = 0; n < oleadas[i].cantidad; n++)
            {
                if (!GameManager.Instance.Jugando) yield break;
                Crear(oleadas[i].multiplicadorVelocidad, i == 0 ? 0 : i == 1 ? n % 3 : TiposFinales[n % 6]);
                enviados++;
                if (enviados < previstos) yield return new WaitForSeconds(oleadas[i].intervalo);
            }
            while (vivos.Count > 0 && GameManager.Instance.Jugando)
            {
                vivos.RemoveAll(e => e == null);
                yield return null;
            }
            if (!GameManager.Instance.Jugando) yield break;

            // Solo entre oleadas, después de eliminar también a las crías.
            // Se detiene la aparición de enemigos, pero EN-03 sigue activa.
            if (i + 1 < oleadas.Count)
            {
                enDescanso = true;
                float fin = Time.time + DescansoEntreOleadas;
                int ultimoSegundo = 0;
                var texto = GameManager.Instance.textoOleada;
                GameManager.Instance.Mensaje($"¡Oleada {numero} superada!");
                // Habilitar el cargador de la siguiente oleada antes de recargar.
                var arma = GameManager.Instance.GetComponent<PlayerWeapon>();
                if (!arma) arma = Object.FindFirstObjectByType<PlayerWeapon>();
                if (arma) arma.PrepararOleada(numero + 1);
                while (Time.time < fin && GameManager.Instance.Jugando)
                {
                    int faltan = Mathf.CeilToInt(fin - Time.time);
                    if (texto && faltan != ultimoSegundo)
                    {
                        texto.text = $"Oleada {numero + 1} en {faltan} s\nRecarga en EN-03";
                        ultimoSegundo = faltan;
                    }
                    yield return null;
                }
                enDescanso = false;
                if (!GameManager.Instance.Jugando) yield break;
                siguiente = 0f;
            }
        }

        if (nucleo == null) { Debug.LogError("Falta núcleo"); yield break; }

        // Fase final: el núcleo aparece y llegan refuerzos mientras resista.
        nucleo.Activar();
        float multiplicadorFinal = oleadas.Count > 0 ? oleadas[oleadas.Count - 1].multiplicadorVelocidad : 1f;
        while (nucleo.Activo && GameManager.Instance.Jugando)
        {
            yield return new WaitForSeconds(intervaloRefuerzos);
            if (nucleo.Activo && GameManager.Instance.Jugando) Crear(multiplicadorFinal, 1);
        }
    }

    private void Crear(float multiplicador, int tipo)
    {
        if (prefabsEnemigos == null || prefabsEnemigos.Length == 0) return;
        Transform salida = puntoSalida != null ? puntoSalida : transform;
        Enemy prefab = prefabsEnemigos[tipo];
        RegistrarEnemigo(Instantiate(prefab, salida.position, salida.rotation), multiplicador);
    }

    // También lo usan scripts de desafío que crean enemigos (p. ej. SplitOnDeath).
    public void RegistrarEnemigo(Enemy enemigo, float multiplicador)
    {
        if (ReferenciaSala) enemigo.transform.SetParent(ReferenciaSala, true);
        enemigo.Configurar(this, multiplicador);
        vivos.Add(enemigo);
    }

    public void EnemigoEliminado(Enemy enemigo) { vivos.Remove(enemigo); }
}
