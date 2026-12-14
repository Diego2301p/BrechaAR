using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif
[DefaultExecutionOrder(-1000)]
public class Ensayo : MonoBehaviour
{
#if UNITY_EDITOR
    public static bool activo;
    public GameObject sesion;
    public PortalPlacer portal;
    public PlayerWeapon arma;
    public Transform vista;
    public GameObject celda;
    float yaw,pitch;
    bool abierto;
    void Awake()
    {
        activo=true;
        sesion.SetActive(false);
        portal.imageManager.enabled=false;
        vista.GetComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>().enabled=false;
        vista.GetComponent<UnityEngine.XR.ARFoundation.ARCameraManager>().enabled=false;
        vista.GetComponent<UnityEngine.XR.ARFoundation.ARCameraBackground>().enabled=false;
        Instantiate(celda,new Vector3(2,0,0),Quaternion.Euler(0,0,90));
    }
    public void Abrir()
    {
        if (abierto || !GameManager.Instance.Listo) return;
        abierto=true;
        var p=Instantiate(portal.portalPrefab,new Vector3(0,0,2.4f),Quaternion.Euler(0,180,0));
        GameManager.Instance.IniciarPartida(p.GetComponent<EnemySpawner>());
    }
    void Update()
    {
        var k=Keyboard.current;
        if(k==null || !GameManager.Instance.Listo) return;
        if(k.pKey.wasPressedThisFrame) Abrir();
        if(k.eKey.isPressed){yaw=90;pitch=0;}
        else if(k.qKey.isPressed){yaw=pitch=0;}
        else{
            yaw+=(k.rightArrowKey.ReadValue()-k.leftArrowKey.ReadValue())*45*Time.deltaTime;
            pitch=Mathf.Clamp(pitch+(k.downArrowKey.ReadValue()-k.upArrowKey.ReadValue())*45*Time.deltaTime,-80,80);
        }
        vista.localRotation=Quaternion.Euler(pitch,yaw,0);
        if(k.spaceKey.isPressed) arma.Disparar();
    }
#endif
}
