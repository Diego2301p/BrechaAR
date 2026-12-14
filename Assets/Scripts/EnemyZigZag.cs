// EnemyZigZag.cs · Desafío ★★ «Enemigo volador en zigzag»
// Hereda de Enemy y solo cambia cómo se mueve: avanza hacia el jugador
// oscilando de lado a lado y de arriba abajo. Úsalo EN LUGAR de Enemy.

using UnityEngine;

public class EnemyZigZag : Enemy
{
    [SerializeField] public float amplitud = 0.16f;     // m hacia los lados
    [SerializeField] public float frecuencia = 2.5f;   // oscilaciones/s
    [SerializeField] public float amplitudVertical = 0.055f;

    private float fase;

    protected override void Start()
    {
        base.Start();
        fase = Random.Range(0f, 6.28f);                // cada uno distinto
    }

    protected override void Mover(Vector3 destino)
    {
        Vector3 haciaJugador = (destino - transform.position).normalized;
        Vector3 lateral = Vector3.Cross(Vector3.up, haciaJugador).normalized;
        float t = Time.time * frecuencia + fase;

        // Velocidad = avance + oscilación lateral + oscilación vertical
        Vector3 vel = haciaJugador * velocidad
                    + lateral * (Mathf.Cos(t) * amplitud * frecuencia)
                    + Vector3.up * (Mathf.Cos(2f * t) * amplitudVertical * frecuencia);
        transform.position += vel * Time.deltaTime;
    }
}
