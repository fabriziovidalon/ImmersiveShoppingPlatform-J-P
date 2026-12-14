using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("Configuración de audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip musicaGeneral;

    [Header("Escenas donde suena")]
    [Tooltip("Nombres exactos de las escenas donde debe sonar esta música (por ejemplo Tienda y Caja). " +
             "En cualquier otra escena se pausa")]
    [SerializeField] private string[] escenasConMusica;
    [Tooltip("Activado: al volver a una de sus escenas continúa desde donde se quedó. " +
             "Desactivado: empieza desde el principio")]
    [SerializeField] private bool continuarDondeSeQuedo = true;
    [Tooltip("Segundos que tarda en subir o bajar el volumen al cambiar de escena")]
    [SerializeField] private float duracionFade = 0.4f;

    private float volumenBase;
    private bool esDuplicado;
    private bool escenaPermiteMusica;   // la escena actual está en la lista
    private bool pausadaManual;         // alguien llamó a PausarMusica
    private bool enPausa;               // el AudioSource está pausado (para continuar y no reiniciar)
    private Coroutine fade;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            esDuplicado = true;
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // Mantener el objeto entre escena.
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);

        // Configurar reproducción
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (musicaGeneral == null) musicaGeneral = audioSource.clip;

        audioSource.Stop();
        audioSource.clip = musicaGeneral;
        audioSource.loop = true;
        audioSource.playOnAwake = false;

        volumenBase = audioSource.volume;
        audioSource.volume = 0f;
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
        if (!esDuplicado) Aplicar(SceneManager.GetActiveScene().name);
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
        if (musicaGeneral == null) return;

        bool permite = EstaEnLista(nombreEscena);
        if (permite == escenaPermiteMusica) return;   // no cambia nada (por ejemplo, Tienda -> Caja)
        escenaPermiteMusica = permite;

        if (pausadaManual) return;                    // si alguien la pausó a mano, se respeta
        IniciarFade(permite);
    }

    private bool EstaEnLista(string nombreEscena)
    {
        if (escenasConMusica == null) return false;
        foreach (string s in escenasConMusica)
            if (s == nombreEscena) return true;
        return false;
    }

    private void IniciarFade(bool entrar)
    {
        if (fade != null) StopCoroutine(fade);
        fade = StartCoroutine(Fade(entrar));
    }

    private IEnumerator Fade(bool entrar)
    {
        if (entrar && !audioSource.isPlaying)
        {
            if (continuarDondeSeQuedo && enPausa)
            {
                audioSource.UnPause();           // continúa donde se quedó
            }
            else
            {
                audioSource.Stop();
                audioSource.time = 0f;
                audioSource.Play();              // empieza desde el principio
            }
            enPausa = false;
        }

        float inicio = audioSource.volume;
        float destino = entrar ? volumenBase : 0f;
        float duracion = Mathf.Max(0.01f, duracionFade);
        float t = 0f;

        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / duracion;   // funciona aunque el juego esté en pausa
            audioSource.volume = Mathf.Lerp(inicio, destino, t);
            yield return null;
        }
        audioSource.volume = destino;

        if (!entrar)
        {
            if (continuarDondeSeQuedo)
            {
                audioSource.Pause();             // guarda el punto exacto
                enPausa = true;
            }
            else
            {
                audioSource.Stop();
                enPausa = false;
            }
        }

        fade = null;
    }

    public void CambiarVolumen(float volumen)
    {
        volumenBase = Mathf.Clamp01(volumen);
        if (escenaPermiteMusica && !pausadaManual && fade == null)
            audioSource.volume = volumenBase;
    }

    public void PausarMusica()
    {
        pausadaManual = true;
        if (fade != null) { StopCoroutine(fade); fade = null; }
        audioSource.Pause();
        enPausa = true;
    }

    public void ReanudarMusica()
    {
        pausadaManual = false;
        if (!escenaPermiteMusica) return;        // en esta escena no debe sonar

        if (enPausa)
        {
            audioSource.UnPause();
            audioSource.volume = volumenBase;
            enPausa = false;
        }
        else if (!audioSource.isPlaying)
        {
            IniciarFade(true);
        }
    }

    public void DetenerMusica()
    {
        pausadaManual = true;
        if (fade != null) { StopCoroutine(fade); fade = null; }
        audioSource.Stop();
        enPausa = false;
    }
}
