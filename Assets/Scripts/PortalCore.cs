// PortalCore.cs · Proyecto «Brecha AR»
// C6: núcleo del portal. Aparece tras la última oleada; al destruirlo se
// cierra la brecha y se gana la partida. Va como hijo del Prefab Portal,
// con un Collider en la capa «Enemigos».

using UnityEngine;

public class PortalCore : MonoBehaviour
{
    private const int MultiplicadorImpacto = 2;
    [SerializeField] public int vidaMaxima = 30;
    [SerializeField] public GameObject modeloNucleo;      // se oculta hasta activarse
    [SerializeField] public Collider colisionador;
    [SerializeField] public GameObject efectoImpacto;
    [SerializeField] public GameObject efectoDestruccion;

    private int vida;
    public int VidaRestante => Mathf.Max(0, vida);
    public bool Activo { get; private set; }

    private void Awake() { Mostrar(false); }

    // EnemySpawner → al terminar la última oleada.
    public void Activar()
    {
        vida = vidaMaxima;
        Activo = true;
        Mostrar(true);
        GameManager.Instance.MostrarNucleo(1f);
        GameManager.Instance.Mensaje("¡Destruye el núcleo para cerrar la brecha!");
    }

    // PlayerWeapon → cuando el disparo acierta en el núcleo.
    public void RecibirDisparo(int cantidad, Vector3 punto)
    {
        if (!Activo || cantidad <= 0) return;
        // Solo el núcleo expuesto recibe daño doble. Los refuerzos conservan el daño normal.
        vida = Mathf.Max(0, vida - cantidad * MultiplicadorImpacto);
        if (efectoImpacto != null) Destroy(Instantiate(efectoImpacto, punto, Quaternion.identity), 2f);
        GameManager.Instance.MostrarNucleo((float)vida / vidaMaxima);
        if (vida > 0) return;

        Activo = false;
        if (efectoDestruccion != null)
            Destroy(Instantiate(efectoDestruccion, transform.position, Quaternion.identity), 4f);
        Mostrar(false);
        GameManager.Instance.GanarPartida();
    }

    private void Mostrar(bool visible)
    {
        if (modeloNucleo != null) modeloNucleo.SetActive(visible);
        if (colisionador != null) colisionador.enabled = visible;
    }
}
