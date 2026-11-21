using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class DragManager : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Camera cam;
    [SerializeField] private LayerMask draggableMask = ~0;

    [Header("Agarrar")]
    [Tooltip("Alcance máximo para agarrar un objeto")]
    [SerializeField] private float maxGrabDistance = 5f;

    [Header("Sostener (estilo R.E.P.O.)")]
    [Tooltip("Distancia mínima y máxima a la que flota el objeto frente a la cámara")]
    [SerializeField] private float minHoldDistance = 1.2f;
    [SerializeField] private float maxHoldDistance = 4f;
    [Tooltip("Cuánto se acerca/aleja con cada 'click' de la rueda del mouse")]
    [SerializeField] private float scrollStep = 0.25f;
    [Tooltip("Qué tan rápido sigue a la mira (más bajo = más suave y pesado)")]
    [SerializeField] private float followSpeed = 15f;
    [Tooltip("El objeto gira junto con la cámara, manteniendo la misma cara hacia ti")]
    [SerializeField] private bool rotateWithCamera = true;

    [Header("Soltar")]
    [Tooltip("Si se suelta lejos de cualquier zona, vuelve a su posición inicial")]
    [SerializeField] private bool returnToStartIfNoZone = true;

    private Draggable current;
    private float holdDistance;
    private float grabCamYaw;
    private Quaternion grabRotation;

    private void Awake()
    {
        if (cam == null) cam = Camera.main;
    }

    private void Update()
    {
        if (current == null)
        {
            if (PressedThisFrame()) TryStartDrag();
        }
        else if (ReleasedThisFrame()) EndDrag();
        else UpdateDrag();
    }

    private void TryStartDrag()
    {
        Ray ray = cam.ScreenPointToRay(PointerPosition());
        if (!Physics.Raycast(ray, out RaycastHit hit, maxGrabDistance, draggableMask)) return;

        Draggable d = hit.collider.GetComponentInParent<Draggable>();
        if (d == null || !d.CanBeMoved) return;

        current = d;
        current.OnDragStart();

        // Se sostiene a la distancia a la que estaba al agarrarlo
        float dist = Vector3.Distance(cam.transform.position, current.transform.position);
        holdDistance = Mathf.Clamp(dist, minHoldDistance, maxHoldDistance);

        grabCamYaw = cam.transform.eulerAngles.y;
        grabRotation = current.transform.rotation;
    }

    private void UpdateDrag()
    {
        // Rueda del mouse: acercar / alejar
        float scroll = ReadScroll();
        if (scroll != 0f)
            holdDistance = Mathf.Clamp(holdDistance + scroll * scrollStep, minHoldDistance, maxHoldDistance);

        // Punto frente a la mira, a la distancia de sostén
        Ray ray = cam.ScreenPointToRay(PointerPosition());
        Vector3 targetPos = ray.GetPoint(holdDistance);

        // Suavizado independiente de los FPS
        float k = 1f - Mathf.Exp(-followSpeed * Time.deltaTime);

        Transform t = current.transform;
        t.position = Vector3.Lerp(t.position, targetPos, k);

        if (rotateWithCamera)
        {
            float yawDelta = cam.transform.eulerAngles.y - grabCamYaw;
            Quaternion targetRot = Quaternion.AngleAxis(yawDelta, Vector3.up) * grabRotation;
            t.rotation = Quaternion.Slerp(t.rotation, targetRot, k);
        }

        // Solo consulta zonas si el highlight depende de estar sobre una
        if (current.HighlightOnlyOverZone)
            current.SetHighlight(DropZone.FindClosest(t.position, current) != null);
    }

    private void EndDrag()
    {
        DropZone zone = DropZone.FindClosest(current.transform.position, current);

        if (zone != null) current.SnapTo(zone);
        else if (returnToStartIfNoZone) current.ReturnToStart();
        else current.OnDragEnd();

        current = null;
    }

    private float ReadScroll()
    {
#if ENABLE_INPUT_SYSTEM
        float s = Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f;
#else
        float s = Input.mouseScrollDelta.y;
#endif
        return Mathf.Abs(s) > 0.01f ? Mathf.Sign(s) : 0f;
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