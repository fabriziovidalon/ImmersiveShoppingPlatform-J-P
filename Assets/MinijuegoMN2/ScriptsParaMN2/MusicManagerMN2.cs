using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MusicManagerMN2 : MonoBehaviour
{
    private static MusicManagerMN2 instancia;

    [Header("Escenas donde suena")]
    [Tooltip("Nombres exactos de las escenas del minijuego donde debe sonar (menú, juego, Win, GameOver...). " +
             "En cualquier otra escena se pausa")]
    [SerializeField] private string[] escenasConMusica;
    [Tooltip("Activado: al volver a sus escenas continúa donde se quedó. Desactivado: empieza desde el principio")]
    [SerializeField] private bool continuarDondeSeQuedo = false;
    [Tooltip("Segundos que tarda en subir o bajar el volumen al cambiar de escena")]
    [SerializeField] private float duracionFade = 0.4f;

    private AudioSource audioSource;
    private float volumenBase;
    private bool esDuplicado;
    private bool debeSonar;     // la escena actual está en la lista
    private bool enPausa;       // pausada por este script
    private Coroutine fade;

    private void Awake()
    {
        if (instancia != null)
        {
            esDuplicado = true;
            Destroy(gameObject);
            return;
        }

        instancia = this;

        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            Debug.LogError("MusicManagerMN2: este objeto necesita un AudioSource con la música.", this);
            enabled = false;
            return;
        }

        audioSource.loop = true;
        audioSource.playOnAwake = false;
        volumenBase = audioSource.volume;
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
        if (esDuplicado || audioSource == null) return;

        audioSource.Stop();
        audioSource.volume = 0f;
        Aplicar(SceneManager.GetActiveScene().name);
    }

    private void OnDestroy()
    {
        if (instancia == this) instancia = null;
    }

    private void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        if (modo == LoadSceneMode.Single) Aplicar(escena.name);
    }

    private void Aplicar(string nombreEscena)
    {
        if (audioSource == null || audioSource.clip == null) return;

        bool permite = EstaEnLista(nombreEscena);
        if (permite == debeSonar) return;
        debeSonar = permite;

        if (fade != null) StopCoroutine(fade);
        fade = StartCoroutine(Fade(permite));
    }

    private bool EstaEnLista(string nombreEscena)
    {
        if (escenasConMusica == null) return false;
        foreach (string s in escenasConMusica)
            if (s == nombreEscena) return true;
        return false;
    }

    private IEnumerator Fade(bool entrar)
    {
        if (entrar && !audioSource.isPlaying)
        {
            if (continuarDondeSeQuedo && enPausa)
            {
                audioSource.UnPause();
            }
            else
            {
                audioSource.Stop();
                audioSource.time = 0f;
                audioSource.Play();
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
                audioSource.Pause();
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
}