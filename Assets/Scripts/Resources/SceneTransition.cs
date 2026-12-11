using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(AudioSource))]
public class SceneTransition : MonoBehaviour
{
    public enum EnterFrom { Right, Left, Top, Bottom }

    public static SceneTransition Instance { get; private set; }

    [Header("Imagen")]
    [Tooltip("Imagen que cubre la pantalla (se estira para llenarla). Si está vacía se usa un color liso")]
    [SerializeField] private Sprite coverSprite;
    [SerializeField] private Color coverColor = Color.black;

    [Header("Sonido")]
    [Tooltip("Suena al empezar a cubrir y al empezar a descubrir")]
    [SerializeField] private AudioClip transitionSound;
    [SerializeField, Range(0f, 1f)] private float volume = 1f;

    [Header("Animación")]
    [Tooltip("De qué lado entra la imagen")]
    [SerializeField] private EnterFrom enterFrom = EnterFrom.Right;
    [Tooltip("Desactivado: la imagen sigue su camino y sale por el lado contrario. " +
             "Activado: se devuelve por donde entró")]
    [SerializeField] private bool exitBackwards = false;
    [SerializeField] private float coverDuration = 0.5f;
    [SerializeField] private float uncoverDuration = 0.5f;
    [Tooltip("Tiempo mínimo (segundos) que la pantalla queda tapada, aunque la escena cargue rápido")]
    [SerializeField] private float minCoveredTime = 0.2f;
    [SerializeField] private AnimationCurve curve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    private AudioSource source;
    private RectTransform panel;
    private bool busy;

    public static bool IsBusy => Instance != null && Instance.busy;

    // Creación automática al iniciar el juego
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void AutoCreate()
    {
        if (Instance != null) return;

        // Busca el prefab "SceneTransition" en cualquier carpeta Resources
        SceneTransition prefab = Resources.Load<SceneTransition>("SceneTransition");
        if (prefab != null) Instantiate(prefab);
    }

    public static void Load(string sceneName)
    {
        if (Instance == null) { SceneManager.LoadScene(sceneName); return; }
        Instance.Begin(() => SceneManager.LoadSceneAsync(sceneName));
    }

    public static void Load(int buildIndex)
    {
        if (Instance == null) { SceneManager.LoadScene(buildIndex); return; }
        Instance.Begin(() => SceneManager.LoadSceneAsync(buildIndex));
    }

    // Ciclo de vida
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);   // evita duplicados
            return;
        }
        Instance = this;

        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);

        source = GetComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;

        BuildUI();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // Crea el Canvas y la imagen por código
    private void BuildUI()
    {
        var canvasGo = new GameObject("TransitionCanvas");
        canvasGo.transform.SetParent(transform, false);

        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;                     // por encima de todo
        canvasGo.AddComponent<GraphicRaycaster>();     // bloquea los clics mientras dura

        var panelGo = new GameObject("Cover", typeof(RectTransform), typeof(Image));
        panel = panelGo.GetComponent<RectTransform>();
        panel.SetParent(canvasGo.transform, false);
        panel.anchorMin = Vector2.zero;
        panel.anchorMax = Vector2.one;
        panel.offsetMin = panel.offsetMax = Vector2.zero;

        var image = panelGo.GetComponent<Image>();
        image.sprite = coverSprite;
        image.color = coverSprite != null ? Color.white : coverColor;
        image.preserveAspect = false;
        image.raycastTarget = true;

        panelGo.SetActive(false);
    }

    private void Begin(Func<AsyncOperation> loader)
    {
        if (busy) return;   // ignora llamadas mientras ya hay una transición
        StartCoroutine(Run(loader));
    }

    private IEnumerator Run(Func<AsyncOperation> loader)
    {
        busy = true;
        Time.timeScale = 1f;   // por si la escena de origen dejó el juego en pausa

        Vector2 size = new Vector2(Screen.width, Screen.height);
        Vector2 dir = EnterDirection();
        Vector2 startPos = Vector2.Scale(dir, size);                 // fuera de la pantalla
        Vector2 endPos = exitBackwards ? startPos : -startPos;       // adónde se va al descubrir

        panel.gameObject.SetActive(true);
        panel.anchoredPosition = startPos;

        // 1) CUBRIR
        PlaySound();
        yield return Slide(startPos, Vector2.zero, coverDuration);

        // 2) CARGAR la escena por detrás (la pantalla ya está tapada)
        AsyncOperation op = loader();
        while (op != null && !op.isDone) yield return null;

        // Espera unos frames para que la escena nueva ejecute su Awake/Start
        yield return null;
        yield return null;
        yield return new WaitForSecondsRealtime(minCoveredTime);

        // 3) DESCUBRIR
        PlaySound();
        yield return Slide(Vector2.zero, endPos, uncoverDuration);

        panel.gameObject.SetActive(false);
        busy = false;
    }

    private IEnumerator Slide(Vector2 from, Vector2 to, float duration)
    {
        duration = Mathf.Max(0.01f, duration);
        float t = 0f;

        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / duration;   // funciona aunque el juego esté en pausa
            panel.anchoredPosition = Vector2.LerpUnclamped(from, to, curve.Evaluate(Mathf.Clamp01(t)));
            yield return null;
        }
        panel.anchoredPosition = to;
    }

    private Vector2 EnterDirection()
    {
        switch (enterFrom)
        {
            case EnterFrom.Left: return Vector2.left;
            case EnterFrom.Top: return Vector2.up;
            case EnterFrom.Bottom: return Vector2.down;
            default: return Vector2.right;
        }
    }

    private void PlaySound()
    {
        if (transitionSound != null) source.PlayOneShot(transitionSound, volume);
    }
}