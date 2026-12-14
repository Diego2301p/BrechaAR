// HighScore.cs · Desafío ★ «Récord de puntaje»
// Guarda el mejor puntaje en el teléfono (PlayerPrefs) y lo muestra en los
// paneles de fin. Llama a Guardar() desde un evento o desde GameManager.

using UnityEngine.UI;
using UnityEngine;

public class HighScore : MonoBehaviour
{
    [SerializeField] public Text textoRecord;
#if UNITY_EDITOR
    // Aislar los ensayos automatizados del récord personal del editor.
    private static string Clave => Application.isBatchMode ? "BrechaAR_Prueba_Record" : "BrechaAR_Record";
#else
    private const string Clave = "BrechaAR_Record";
#endif

    private void Start() { textoRecord.text = ""; }

    public void Guardar()
    {
        int record = PlayerPrefs.GetInt(Clave, 0);
        int puntaje = GameManager.Instance.Puntaje;
        if (puntaje > record)
        {
            record = puntaje;
            PlayerPrefs.SetInt(Clave, record);
            PlayerPrefs.Save();
        }
        Mostrar(record);
    }

    private void Mostrar(int record)
    {
        if (textoRecord != null) textoRecord.text = "Récord: " + record;
    }
}
