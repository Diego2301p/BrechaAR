// DamageFlash.cs · Proyecto «Brecha AR»
// C8: destello rojo en pantalla cada vez que el jugador recibe daño.
// Requiere una Image a pantalla completa (color rojo, alfa 0, sin Raycast Target).

using UnityEngine;
using UnityEngine.UI;

public class DamageFlash : MonoBehaviour
{
    [SerializeField] public Image destello;
    [SerializeField] public float alfaMaximo = 0.45f;
    [SerializeField] public float duracion = 0.35f;

    private float restante;
    private AudioSource fuente;
    private AudioClip alarma;

    private void Start()
    {
        GameManager.Instance.AlRecibirDanio += Destellar;
        FijarAlfa(0f);
        fuente = GetComponent<AudioSource>();
        // Aviso grave breve, distinto del impacto y de la recarga.
        const int hz=22050;
        var muestras=new float[hz/5];
        for(int i=0;i<muestras.Length;i++)
        {
            float t=(float)i/hz;
            muestras[i]=.34f*Mathf.Sin(2*Mathf.PI*t*(185-300*t))*Mathf.Min(1,300*t)*(1-5*t);
        }
        alarma=AudioClip.Create("Alerta de daño",muestras.Length,1,hz,false);
        alarma.SetData(muestras,0);
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null) GameManager.Instance.AlRecibirDanio -= Destellar;
        if(alarma) Destroy(alarma);
    }

    private void Destellar()
    {
        restante = duracion;
        if(fuente && alarma) fuente.PlayOneShot(alarma);
    }

    private void Update()
    {
        if (restante <= 0f) return;
        restante -= Time.deltaTime;
        FijarAlfa(alfaMaximo * Mathf.Clamp01(restante / duracion));
    }

    private void FijarAlfa(float alfa)
    {
        if (destello == null) return;
        Color c = destello.color;
        c.a = alfa;
        destello.color = c;
    }
}
