// Brecha AR · C1. La escena de juego es la referencia fija. Se convierte
// el espacio de la sesión al de la escena, sin escribir en Portal ni en
// la pose local de la cámara que administra TrackedPoseDriver.
using UnityEngine;

public sealed class ReferenciaFija
{
    public Vector3 Centro { get; private set; }
    public Pose Vista { get; private set; }
    public bool Protegida { get; private set; }
    public bool ConGiro { get; private set; }
    public bool Confirmando { get; private set; }
    public float UltimoPapel { get; private set; } = -100f;
    Pose anterior;
    bool baseValida,conAncla,conSensor;
    float tiempo,instante;
    Quaternion sensorAnterior;
    Vector3 pendiente,normalInicial;
    float giroPendiente,tiempoGiro;
    bool comprobarGiro;

    public void Iniciar(Vector3 centro,Pose vista)
    {
        Centro=centro;
        normalInicial=centro-vista.position;
        normalInicial.y=0;
        normalInicial=normalInicial.normalized;
        Vista=vista;
        Protegida=false;
        Interrumpir();
    }

    public void Interrumpir()
    {
        baseValida=conSensor=ConGiro=Confirmando=comprobarGiro=false;
        UltimoPapel=-100f;
    }

    static bool Valida(Quaternion q)
    {
        float t=Quaternion.Dot(q,q);
        return t>.96f && t<1.04f;
    }

    // Deltas entre lecturas tomadas en la MISMA base. Nunca sustituir
    // el giro de la sala por el giro absoluto de un ancla que se relocalizó.
    public void Avanzar(Pose relativa,bool anclada,bool sesion,float ahora,
                        bool sensor,Quaternion actitud)
    {
        bool dato=sesion && relativa.position.sqrMagnitude<1e6f && Valida(relativa.rotation);
        sensor &= Valida(actitud);
        float dt=ahora-tiempo;
        bool lapso=dt>0f && dt<.3f;
        bool continua=dato && baseValida && anclada==conAncla && lapso;
        Pose nueva=Vista;
        Quaternion delta=Quaternion.identity;
        float maxGrados=4f+470f*dt;
        bool giroValido=false;
        ConGiro=sensor && conSensor && lapso;
        if(ConGiro)
        {
            delta=Quaternion.Inverse(sensorAnterior)*actitud;
            giroValido=Quaternion.Angle(Quaternion.identity,delta)<=maxGrados;
            if(!giroValido) ConGiro=false;
        }
        if(!giroValido && continua)
        {
            delta=Quaternion.Inverse(anterior.rotation)*relativa.rotation;
            giroValido=Quaternion.Angle(Quaternion.identity,delta)<=maxGrados;
        }
        if(giroValido)nueva.rotation=(Vista.rotation*delta).normalized;
        if(continua && anclada && !Protegida)
        {
            Vector3 paso=relativa.position-anterior.position;
            float maxPaso=.008f+dt*1.65f;
            Quaternion giroAR=Quaternion.Inverse(anterior.rotation)*relativa.rotation;
            // Un giro no autoriza aplicar metros de traslación. Una vez
            // detectada la deriva, solo la imagen vuelve a medir traslación.
            if(paso.sqrMagnitude>maxPaso*maxPaso || !giroValido ||
               (ConGiro && Quaternion.Angle(giroAR,delta)>5f+80f*dt))
                Proteger();
            else nueva.position+=Vista.rotation*(Quaternion.Inverse(anterior.rotation)*paso);
        }
        tiempo=ahora;
        conAncla=anclada;
        baseValida=dato;
        anterior=relativa;
        conSensor=sensor;
        sensorAnterior=actitud;
        Vista=nueva;
        if(Confirmando && (!lapso || ahora-instante>.32f))Confirmando=false;
    }

    void Proteger()
    {
        Protegida=true;
    }

    // Observación de la impresión en metros y ejes ópticos. La homografía
    // ya se validó contra la plantilla. Un salto grande debe repetirse en
    // dos imágenes, incluso si ARCore cambia de base entre ambas.
    // Una orientación de la sala imposible puede sobrevivir a una pausa
    // o a un cambio de base. Solo recalibrar yaw ante dos planos fiables
    // y concordantes. El aro nunca se orienta hacia la cámara en cada cuadro.
    void VerificarGiro(Vector3 normal,float ahora)
    {
        if(!(normal.sqrMagnitude>.98f && normal.sqrMagnitude<1.02f))return;
        Vector3 n=Vista.rotation*normal;
        if(Mathf.Abs(n.y)>.4f)return;
        n.y=0;
        float error=Vector3.SignedAngle(n,normalInicial,Vector3.up);
        if(Mathf.Abs(error)<43f){comprobarGiro=false;return;}
        if(!comprobarGiro || ahora-tiempoGiro>.3f || ahora<=tiempoGiro ||
           Mathf.Abs(Mathf.DeltaAngle(error,giroPendiente))>14f)
        {
            giroPendiente=error;
            tiempoGiro=ahora;
            comprobarGiro=true;
            return;
        }
        var q=Quaternion.AngleAxis(error,Vector3.up);
        Vista=new Pose(Centro+q*(Vista.position-Centro),(q*Vista.rotation).normalized);
        comprobarGiro=false;
        Proteger();
    }
    public bool Observar(Vector3 lente,float ahora,Vector3 normal=default)
    {
        if(!(lente.z>.18f && lente.z<4.5f && lente.sqrMagnitude<36f &&
             ahora>UltimoPapel && !float.IsInfinity(ahora)))return false;
        Vector3 rayo=Vista.rotation*lente;
        Vector3 previo=Centro-Vista.position;
        float error=(previo-rayo).sqrMagnitude;
        float umbral=.065f+.055f*lente.z;
        if(error>umbral*umbral)
        {
            float dt=ahora-instante;
            if(Confirmando && dt>=0f && dt<.012f)return false;
            float tolerancia=.045f+.045f*lente.z+2.6f*dt;
            if(!Confirmando || dt>.32f || dt<0f ||
               (pendiente-rayo).sqrMagnitude>tolerancia*tolerancia)
            {
                Confirmando=true;
                pendiente=rayo;
                instante=ahora;
                return false;
            }
            Proteger();
        }
        else if(ahora-UltimoPapel<.16f)
        {
            // Suavizar solo la distancia, sobre el rayo del cuadro ACTUAL.
            // No filtrar x/y en el mundo, pues ese retardo arrastra el aro.
            Vector3 dir=rayo.normalized;
            float df=Vector3.Dot(previo-rayo,dir);
            Vector3 lateral=previo-rayo-dir*df;
            if(lateral.sqrMagnitude>.035f*.035f && !Protegida)Proteger();
            float banda=.004f+.009f*lente.z;
            float peso=Mathf.Abs(df)<banda ? .74f : .18f;
            rayo+=dir*(df*peso);
        }
        Vista=new Pose(Centro-rayo,Vista.rotation);
        VerificarGiro(normal,ahora);
        Confirmando=false;
        UltimoPapel=ahora;
        return true;
    }

    public static Pose EnBase(Transform baseAR,Transform camara)
    {
        return new Pose(baseAR.InverseTransformPoint(camara.position),
                        Quaternion.Inverse(baseAR.rotation)*camara.rotation);
    }

    // Vista = origen * camaraLocal. Se resuelve de forma absoluta para
    // no sumar dos veces la corrección de la sesión.
    public Pose Origen(Pose camaraLocal)
    {
        Quaternion q=(Vista.rotation*Quaternion.Inverse(camaraLocal.rotation)).normalized;
        return new Pose(Vista.position-q*camaraLocal.position,q);
    }
}

// Rotación relativa del teléfono. No requiere cámara adicional ni brújula.
// El proyecto se compila en LandscapeLeft, con la cámara trasera.
internal sealed class GiroDeJuego
{
#if UNITY_ANDROID && !UNITY_EDITOR
    UnityEngine.InputSystem.AttitudeSensor dispositivo;
    bool propio;
    double marca;
    float ultimo=-100;
#endif
    public void Abrir()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if(dispositivo!=null && dispositivo.added && dispositivo.enabled)return;
        try
        {
            dispositivo=UnityEngine.InputSystem.InputSystem.GetDevice<UnityEngine.InputSystem.Android.AndroidGameRotationVector>();
            if(dispositivo==null)
                dispositivo=UnityEngine.InputSystem.InputSystem.GetDevice<UnityEngine.InputSystem.Android.AndroidRotationVector>();
            if(dispositivo==null)return;
            propio=!dispositivo.enabled;
            if(propio)UnityEngine.InputSystem.InputSystem.EnableDevice(dispositivo);
            marca=dispositivo.lastUpdateTime;
            ultimo=-100;
        }
        catch(System.Exception e)
        {
            Debug.LogWarning("[Brecha] Giro alternativo no disponible. "+e.Message);
            Cerrar();
        }
#endif
    }
    public void Cerrar()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if(propio && dispositivo!=null && dispositivo.added && dispositivo.enabled)
            UnityEngine.InputSystem.InputSystem.DisableDevice(dispositivo);
        propio=false;
        dispositivo=null;
        ultimo=-100;
#endif
    }

    // Vector de rotación de Android en los ejes naturales del teléfono.
    // Primero se pasa de vertical a LandscapeLeft y luego se invierte Z
    // para pasar de los ejes diestros del sensor a los de Unity.
    public static bool Convertir(Quaternion q,out Quaternion salida)
    {
        salida=Quaternion.identity;
        float xyz=q.x*q.x+q.y*q.y+q.z*q.z;
        if(!(xyz<=1.002f && Mathf.Abs(q.w)<=1.002f))return false;
        if(xyz+q.w*q.w<.98f)
        {
            if(q.w!=0 || xyz<.000001f)return false;
            q.w=Mathf.Sqrt(Mathf.Max(0f,1f-xyz));
        }
        if(Quaternion.Dot(q,q)>1.02f)return false;
        Quaternion s=q.normalized*new Quaternion(0,0,-.70710678f,.70710678f);
        salida=new Quaternion(-s.x,-s.y,s.z,s.w);
        return true;
    }

    public bool Leer(float ahora,out Quaternion valor)
    {
        valor=Quaternion.identity;
#if UNITY_ANDROID && !UNITY_EDITOR
        if(dispositivo==null || !dispositivo.added || !dispositivo.enabled)return false;
        double t=dispositivo.lastUpdateTime;
        if(t!=marca){marca=t;ultimo=ahora;}
        if(ahora-ultimo>.16f)return false;
        return Convertir(dispositivo.attitude.ReadUnprocessedValue(),out valor);
#else
        return false;
#endif
    }
}
