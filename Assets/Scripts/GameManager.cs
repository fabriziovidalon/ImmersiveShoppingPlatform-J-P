using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Tooltip("Al liberar el cursor (Escape) el juego se pausa")]
    [SerializeField] private bool pauseTimeWhenCursorFree = true;

    public bool IsPaused { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start() => SetPaused(false);

    private void Update()
    {
        if (EscapePressed())
            SetPaused(!IsPaused);
        // Si el editor liberó el cursor por su cuenta, un clic lo vuelve a bloquear
        else if (!IsPaused && Cursor.lockState != CursorLockMode.Locked && ClickPressed())
            SetPaused(false);
    }

    // true = cursor libre y visible (pausa). false = cursor bloqueado en el centro.
    public void SetPaused(bool paused)
    {
        IsPaused = paused;
        Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = paused;
        if (pauseTimeWhenCursorFree) Time.timeScale = paused ? 0f : 1f;
    }

    private void OnDestroy()
    {
        if (Instance == this) Time.timeScale = 1f;
    }

    private bool EscapePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    private bool ClickPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
        return Input.GetMouseButtonDown(0);
#endif
    }
}