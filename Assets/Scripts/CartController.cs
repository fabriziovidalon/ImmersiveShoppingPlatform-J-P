using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Rigidbody))]
public class CartController : MonoBehaviour
{
    [Header("Referencias")]
    [Tooltip("El Player (el objeto que gira y camina). Si está vacío lo busca solo")]
    [SerializeField] private Transform player;
    [SerializeField] private Camera cam;
    [Tooltip("Manubrio: objeto hijo con un collider (puede ser Trigger)")]
    [SerializeField] private Transform handle;

    [Header("Agarrar")]
    [Tooltip("Distancia máxima desde la que puedes agarrar el manubrio")]
    [SerializeField] private float handleReach = 2f;
    [Tooltip("Distancia entre tú y el manubrio mientras empujas")]
    [SerializeField] private float gripDistance = 0.7f;

    [Header("Movimiento")]
    [Tooltip("Debe ser mayor que la velocidad de tu jugador para que te siga el paso")]
    [SerializeField] private float maxSpeed = 6f;
    [Tooltip("Qué tan rápido arranca y frena (más bajo = más suave para los productos)")]
    [SerializeField] private float acceleration = 15f;
    [Tooltip("Qué tan fuerte intenta mantener su posición respecto a ti")]
    [SerializeField] private float followGain = 8f;
    [SerializeField] private float turnSpeed = 8f;

    [Header("Obstáculos")]
    [Tooltip("El carrito se detiene al chocar con paredes y muebles")]
    [SerializeField] private bool blockByObstacles = true;
    [SerializeField] private LayerMask obstacleMask = ~0;

    private const float Skin = 0.02f;        // margen de seguridad contra paredes
    private const float StepHeight = 0.2f;   // altura mínima de lo que cuenta como obstáculo

    private Rigidbody rb;
    private Collider playerCollider;
    private Collider[] cartColliders;
    private readonly RaycastHit[] hits = new RaycastHit[16];

    private bool attached;
    private float backLength;   // distancia horizontal del centro del carrito al manubrio
    private Vector3 velocity;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        if (cam == null) cam = Camera.main;
        if (player == null)
        {
            var fpc = FindFirstObjectByType<FirstPersonController>();
            if (fpc != null) player = fpc.transform;
        }

        if (player == null || handle == null)
        {
            Debug.LogError("CartController: asigna el Player y el Handle (manubrio).", this);
            enabled = false;
            return;
        }

        playerCollider = player.GetComponent<Collider>();
        cartColliders = GetComponentsInChildren<Collider>();
    }

    private void Update()
    {
        // Con el cursor libre (pausa/tutorial) se suelta el carrito
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            Detach();
            return;
        }

        if (attached)
        {
            if (!PointerHeld()) Detach();
        }
        else if (PointerPressedThisFrame() && AimingAtHandle())
        {
            Attach();
        }
    }

    private void FixedUpdate()
    {
        Vector3 targetVelocity = Vector3.zero;

        if (attached)
        {
            Vector3 fwd = player.forward;
            fwd.y = 0f;
            fwd.Normalize();

            // Giro: el manubrio apunta hacia el jugador (solo sobre el eje vertical,
            // conservando la inclinación original del modelo)
            Vector3 back = handle.position - rb.position;
            back.y = 0f;
            if (back.sqrMagnitude > 0.0001f)
            {
                float diff = Vector3.SignedAngle(back, -fwd, Vector3.up);
                Quaternion targetRot = Quaternion.AngleAxis(diff, Vector3.up) * rb.rotation;
                rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRot, turnSpeed * Time.fixedDeltaTime));
            }

            // Posición: el manubrio queda a 'gripDistance' delante del jugador (se ignora la altura)
            Vector3 desired = player.position + fwd * (backLength + gripDistance);
            Vector3 delta = desired - rb.position;
            delta.y = 0f;
            targetVelocity = Vector3.ClampMagnitude(delta * followGain, maxSpeed);
        }

        velocity = Vector3.MoveTowards(velocity, targetVelocity, acceleration * Time.fixedDeltaTime);
        if (velocity.sqrMagnitude < 0.00001f) return;

        Vector3 move = velocity * Time.fixedDeltaTime;
        if (blockByObstacles) move = LimitByObstacles(move);

        rb.MovePosition(rb.position + move);
    }

    // Recorta el movimiento si hay una pared o mueble delante
    private Vector3 LimitByObstacles(Vector3 move)
    {
        float dist = move.magnitude;
        if (dist < 0.0001f) return move;
        Vector3 dir = move / dist;

        Bounds b = GetCartBounds();
        // Caja un poco elevada para no detectar el suelo ni desniveles pequeños
        Vector3 half = new Vector3(b.extents.x * 0.95f,
                                   Mathf.Max(0.05f, b.extents.y - StepHeight * 0.5f),
                                   b.extents.z * 0.95f);
        Vector3 center = b.center + Vector3.up * (StepHeight * 0.5f);

        int n = Physics.BoxCastNonAlloc(center, half, dir, hits, Quaternion.identity,
                                        dist + Skin, obstacleMask, QueryTriggerInteraction.Ignore);

        float best = float.MaxValue;
        Vector3 bestNormal = Vector3.zero;

        for (int i = 0; i < n; i++)
        {
            Collider c = hits[i].collider;
            if (c.transform.IsChildOf(transform)) continue;                  // el propio carrito
            if (c.transform.IsChildOf(player)) continue;                     // el jugador
            if (c.GetComponentInParent<Draggable>() != null) continue;       // productos
            if (hits[i].normal.y > 0.7f) continue;                           // suelo

            if (hits[i].distance < best)
            {
                best = hits[i].distance;
                bestNormal = hits[i].normal;
            }
        }

        if (best == float.MaxValue) return move;

        // Frena contra el obstáculo y deja que se deslice a lo largo de la pared
        velocity = Vector3.ProjectOnPlane(velocity, bestNormal);
        velocity.y = 0f;
        return dir * Mathf.Min(Mathf.Max(0f, best - Skin), dist);
    }

    private Bounds GetCartBounds()
    {
        bool found = false;
        Bounds b = new Bounds(rb.position, Vector3.one * 0.5f);

        foreach (var c in cartColliders)
        {
            if (c == null || c.isTrigger || !c.enabled) continue;
            if (!found) { b = c.bounds; found = true; }
            else b.Encapsulate(c.bounds);
        }
        return b;
    }

    private void Attach()
    {
        attached = true;
        // Distancia (horizontal) del centro del carrito al manubrio
        Vector3 back = handle.position - rb.position;
        back.y = 0f;
        backLength = back.magnitude;
        SetIgnorePlayerCollision(true);   // jugador y carrito no se estorban mientras empujas
    }

    private void Detach()
    {
        if (!attached) return;
        attached = false;
        SetIgnorePlayerCollision(false);
    }

    private void SetIgnorePlayerCollision(bool ignore)
    {
        if (playerCollider == null) return;
        foreach (var c in cartColliders)
            if (c != null) Physics.IgnoreCollision(c, playerCollider, ignore);
    }

    private bool AimingAtHandle()
    {
        if (cam == null) return false;

        Ray ray = cam.ScreenPointToRay(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
        if (!Physics.Raycast(ray, out RaycastHit hit, handleReach, ~0, QueryTriggerInteraction.Collide))
            return false;

        return hit.collider.transform.IsChildOf(handle);
    }

    private bool PointerPressedThisFrame()
    {
#if ENABLE_INPUT_SYSTEM
        return Pointer.current != null && Pointer.current.press.wasPressedThisFrame;
#else
        return Input.GetMouseButtonDown(0);
#endif
    }

    private bool PointerHeld()
    {
#if ENABLE_INPUT_SYSTEM
        return Pointer.current != null && Pointer.current.press.isPressed;
#else
        return Input.GetMouseButton(0);
#endif
    }
}