using UnityEngine;
public class Orbita : MonoBehaviour
{
    public Vector3 giro;
    public float pulso;
    Vector3 escala;
    void Awake() { escala=transform.localScale; }
    void Update()
    {
        transform.Rotate(giro*Time.deltaTime);
        if(pulso>0) transform.localScale=escala*(1+pulso*Mathf.Sin(5*Time.time));
    }
}
