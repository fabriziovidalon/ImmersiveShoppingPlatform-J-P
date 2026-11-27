using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(AudioSource))]
public class DragAudio : MonoBehaviour
{
    private static DragAudio instance;

    [Header("Referencias")]
    [SerializeField] private Camera cam;
    [Tooltip("Pon el mismo valor que en DragManager")]
    [SerializeField] private LayerMask draggableMask = ~0;
    [Tooltip("Pon el mismo valor que en DragManager")]
    [SerializeField] private float maxGrabDistance = 5f;

    [Header("Sonidos")]
    [SerializeField] private AudioClip grabClip;
    [Tooltip("Se reproduce al soltar el objeto lejos de una zona válida")]
    [SerializeField] private AudioClip wrongDropClip;
    [SerializeField, Range(0f, 1f)] private float volume = 1f;
    [Tooltip("Tiempo mínimo (segundos) entre dos reproducciones del mismo sonido")]
    [SerializeField] private float minInterval = 0.1f;

    private AudioSource source;
    private Draggable held;
    private Vector3 lastPosition;
    private float lastGrabTime = -10f;
    private float lastWrongTime = -10f;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Debug.LogWarning("DragAudio duplicado en '" + name + "': se desactiva. " +
                             "Debe existir una sola copia, en la cámara.", this);
            enabled = false;
            return;
        }
        instance = this;

        if (cam == null) cam = Camera.main;
        source = GetComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f; // sonido 2D
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void Update()
    {
        if (held == null)
        {
            if (PressedThisFrame() && Cursor.lockState == CursorLockMode.Locked) TryGrab();
        }
        else if (ReleasedThisFrame())
        {
            // Si al soltar no había ninguna zona válida cerca, es un lugar incorrecto
            if (DropZone.FindClosest(lastPosition, held) == null)
                Play(wrongDropClip, ref lastWrongTime);
            held = null;
        }
        else
        {
            lastPosition = held.transform.position; // posición justo antes de soltar
        }
    }

    private void TryGrab()
    {
        Ray ray = cam.ScreenPointToRay(PointerPosition());
        if (!Physics.Raycast(ray, out RaycastHit hit, maxGrabDistance, draggableMask)) return;

        Draggable d = hit.collider.GetComponentInParent<Draggable>();
        if (d == null || !d.CanBeMoved) return;

        held = d;
        lastPosition = d.transform.position;
        Play(grabClip, ref lastGrabTime);
    }

    private void Play(AudioClip clip, ref float lastTime)
    {
        if (clip == null || Time.unscaledTime - lastTime < minInterval) return;
        lastTime = Time.unscaledTime;
        source.PlayOneShot(clip, volume);
    }

    private bool PressedThisFrame()
    {
#if ENABLE_INPUT_SYSTEM
        return Pointer.current != null && Pointer.current.press.wasPressedThisFrame;
#else
        return Input.GetMouseButtonDown(0);
#endif
    }

    private bool ReleasedThisFrame()
    {
#if ENABLE_INPUT_SYSTEM
        return Pointer.current != null && Pointer.current.press.wasReleasedThisFrame;
#else
        return Input.GetMouseButtonUp(0);
#endif
    }

    private Vector2 PointerPosition()
    {
        // Con el cursor bloqueado, se apunta con el centro de la pantalla (mira)
        if (Cursor.lockState == CursorLockMode.Locked)
            return new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

#if ENABLE_INPUT_SYSTEM
        return Pointer.current != null ? Pointer.current.position.ReadValue() : Vector2.zero;
#else
        return Input.mousePosition;
#endif
    }
}