// SplitOnDeath.cs · Desafío ★★ «Enemigo que se divide»
// Al morir, el enemigo se divide en enemigos más pequeños, que el
// EnemySpawner cuenta como parte de la oleada.

using UnityEngine;

[RequireComponent(typeof(Enemy))]
public class SplitOnDeath : MonoBehaviour
{
    [SerializeField] public Enemy prefabHijo;            // versión pequeña
    [SerializeField] public int cantidad = 2;
    [SerializeField] public float separacion = 0.25f;    // m

    private void Awake() { GetComponent<Enemy>().AlMorir += Dividir; }

    private void Dividir(Enemy padre)
    {
        if (prefabHijo == null || padre.Spawner == null) return;
        for (int i = 0; i < cantidad; i++)
        {
            float desplazamiento = (i - (cantidad - 1) / 2f) * separacion;
            Vector3 posicion = padre.transform.position + padre.transform.right * desplazamiento;
            Enemy hijo = Instantiate(prefabHijo, posicion, padre.transform.rotation);
            padre.Spawner.RegistrarEnemigo(hijo, 1f);
        }
    }
}
