using UnityEngine;
using UnityEngine.UI;
public class BarraVisible : MonoBehaviour
{
    public Image relleno;
    void LateUpdate(){GetComponent<Image>().enabled=relleno.gameObject.activeSelf;}
}
