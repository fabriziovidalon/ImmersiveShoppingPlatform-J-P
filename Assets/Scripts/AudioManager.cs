using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [System.Serializable]
    public class Pista
    {
        [Tooltip("Solo para identificarla en el Inspector (por ejemplo 'Tienda' o 'Minijuego')")]
        public string nombre = "Pista";
        public AudioClip clip;
        [Range(0f, 1f)] public float volumen = 0.6f;
        [Tooltip("Nombres exactos de las escenas donde suena esta pista (como en Build Profiles)")]
        public string[] escenas;
        [Tooltip("Activado: al volver a sus escenas continúa donde se quedó. Desactivado: empieza desde el principio")]
        public bool continuarDondeSeQuedo = true;
    }

    [Header("Pistas")]
    [SerializeField] private Pista[] pistas;

    [Header("Opciones")]
    [Range(0f, 1f)][SerializeField] private float volumenGeneral = 1f;
    [Tooltip("Segundos que tarda en subir o bajar el volumen al cambiar de escena")]
    [SerializeField] private float duracionFade = 0.4f;
    [Tooltip("Escribe en la Console qué pista suena en cada escena (útil para revisar)")]
    [SerializeField] private bool mostrarLogs = true;

    // Estado de cada pista mientras se juega
    private class Estado
    {
        public Pista pista;
        public AudioSource source;
        public bool debeSonar;
        public bool enPausa;
        public Coroutine fade;
    }

    private Estado[] estados;
    private bool esDuplicado;
    private bool pausadaManual;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            esDuplicado = true;
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // Mantener el objeto entre escenas.
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);

        int n = pistas != null ? pistas.Length : 0;
        estados = new Estado[n];
        for (int i = 0; i < n; i++)
        {
            var go = new GameObject("Pista_" + pistas[i].nombre);
            go.transform.SetParent(transform, false);

            var src = go.AddComponent<AudioSource>();
            src.clip = pistas[i].clip;
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.volume = 0f;

            estados[i] = new Estado { pista = pistas[i], source = src };
        }
    }

    private void OnEnable()
    {
        if (!esDuplicado) SceneManager.sceneLoaded += AlCargarEscena;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= AlCargarEscena;
    }

    private void Start()
    {
        if (esDuplicado) return;
        AvisarEscenasInvalidas();
        Aplicar(SceneManager.GetActiveScene().name);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        if (modo == LoadSceneMode.Single) Aplicar(escena.name);
    }

    // Música según la escena
    private void Aplicar(string nombreEscena)
    {
        if (mostrarLogs) Debug.Log("AudioManager: escena '" + nombreEscena + "' -> " + DescribirPistas(nombreEscena));

        foreach (var e in estados)
        {
            if (e.pista.clip == null) continue;

            bool permite = EstaEnLista(e.pista, nombreEscena);
            if (permite == e.debeSonar) continue;
            e.debeSonar = permite;

            if (pausadaManual) continue;
            IniciarFade(e, permite);
        }
    }

    private static bool EstaEnLista(Pista p, string nombreEscena)
    {
        if (p.escenas == null) return false;
        foreach (string s in p.escenas)
            if (s == nombreEscena) return true;
        return false;
    }

    private string DescribirPistas(string nombreEscena)
    {
        string suenan = "";
        foreach (var e in estados)
            if (EstaEnLista(e.pista, nombreEscena)) suenan += "'" + e.pista.nombre + "' ";
        return suenan.Length > 0 ? "suena " + suenan : "silencio (ninguna pista asignada)";
    }

    // Avisa si en alguna lista hay una escena mal escrita o que no está en Build Profiles
    private void AvisarEscenasInvalidas()
    {
        foreach (var e in estados)
        {
            if (e.pista.escenas == null) continue;
            foreach (string s in e.pista.escenas)
                if (!Application.CanStreamedLevelBeLoaded(s))
                    Debug.LogWarning("AudioManager: la escena '" + s + "' de la pista '" + e.pista.nombre +
                                     "' no existe o no está en Build Profiles. Revisa el nombre.", this);
        }
    }

    private void IniciarFade(Estado e, bool entrar)
    {
        if (e.fade != null) StopCoroutine(e.fade);
        e.fade = StartCoroutine(Fade(e, entrar));
    }

    private IEnumerator Fade(Estado e, bool entrar)
    {
        if (entrar && !e.source.isPlaying)
        {
            if (e.pista.continuarDondeSeQuedo && e.enPausa)
            {
                e.source.UnPause();              // continúa donde se quedó
            }
            else
            {
                e.source.Stop();
                e.source.time = 0f;
                e.source.Play();                 // empieza desde el principio
            }
            e.enPausa = false;
        }

        float inicio = e.source.volume;
        float destino = entrar ? e.pista.volumen * volumenGeneral : 0f;
        float duracion = Mathf.Max(0.01f, duracionFade);
        float t = 0f;

        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / duracion;
            e.source.volume = Mathf.Lerp(inicio, destino, t);
            yield return null;
        }
        e.source.volume = destino;

        if (!entrar)
        {
            if (e.pista.continuarDondeSeQuedo)
            {
                e.source.Pause();
                e.enPausa = true;
            }
            else
            {
                e.source.Stop();
                e.enPausa = false;
            }
        }

        e.fade = null;
    }

    // Métodos de control
    public void CambiarVolumen(float volumen)
    {
        volumenGeneral = Mathf.Clamp01(volumen);

        foreach (var e in estados)
            if (e.debeSonar && !pausadaManual && e.fade == null)
                e.source.volume = e.pista.volumen * volumenGeneral;
    }

    public void PausarMusica()
    {
        pausadaManual = true;
        foreach (var e in estados)
        {
            if (e.fade != null) { StopCoroutine(e.fade); e.fade = null; }
            if (e.source.isPlaying) { e.source.Pause(); e.enPausa = true; }
        }
    }

    public void ReanudarMusica()
    {
        pausadaManual = false;
        foreach (var e in estados)
        {
            if (!e.debeSonar) continue;

            if (e.enPausa)
            {
                e.source.UnPause();
                e.source.volume = e.pista.volumen * volumenGeneral;
                e.enPausa = false;
            }
            else if (!e.source.isPlaying)
            {
                IniciarFade(e, true);
            }
        }
    }

    public void DetenerMusica()
    {
        pausadaManual = true;
        foreach (var e in estados)
        {
            if (e.fade != null) { StopCoroutine(e.fade); e.fade = null; }
            e.source.Stop();
            e.enPausa = false;
        }
    }
}