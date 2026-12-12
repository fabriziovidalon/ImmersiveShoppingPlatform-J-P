using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(Rigidbody))]
public class CartFollower : MonoBehaviour
{
    private enum State { Following, Parked }

    [Header("Referencias")]
    [Tooltip("El Player. Si está vacío lo busca solo")]
    [SerializeField] private Transform player;
    [Tooltip("Objeto vacío en la parte TRASERA del carrito. Sirve para saber hacia dónde está el frente")]
    [SerializeField] private Transform handle;
    [Tooltip("Actívalo si el carrito avanza de espaldas")]
    [SerializeField] private bool invertFront = false;

    [Header("Seguir al jugador")]
    [Tooltip("Distancia a la que el carrito se queda del jugador")]
    [SerializeField] private float followDistance = 2.2f;
    [Tooltip("Cuánto te puedes alejar de esa distancia antes de que el carrito vuelva a moverse")]
    [SerializeField] private float tolerance = 0.6f;
    [Tooltip("Si te acercas más que esto, el carrito se aparta un poco")]
    [SerializeField] private float minDistance = 1.4f;
    [Tooltip("Debe ser mayor que la velocidad de tu jugador para que te alcance")]
    [SerializeField] private float maxSpeed = 5.5f;
    [Tooltip("Qué tan rápido arranca y frena (más bajo = más suave para los productos)")]
    [SerializeField] private float acceleration = 12f;
    [SerializeField] private float turnSpeed = 6f;

    [Header("Estacionar en la caja")]
    [Tooltip("Si está vacío lo busca solo")]
    [SerializeField] private CashierZone cashierZone;
    [Tooltip("El carrito se estaciona si está en la zona y tú estás a menos de esta distancia")]
    [SerializeField] private float parkWhenPlayerWithin = 4.5f;
    [Tooltip("Si te alejas más que esto, el carrito sale de la zona y te sigue otra vez")]
    [SerializeField] private float leaveWhenPlayerFartherThan = 6.5f;
    [Tooltip("Velocidad con la que se coloca en su sitio al estacionarse")]
    [SerializeField] private float parkSpeed = 2.5f;

    [Header("Obstáculos (solo si no hay NavMesh)")]
    [SerializeField] private bool blockByObstacles = true;
    [SerializeField] private LayerMask obstacleMask = ~0;

    [Header("Desatascar")]
    [Tooltip("Segundos intentando avanzar sin moverse antes de probar otra salida")]
    [SerializeField] private float stuckTime = 0.8f;

    private const float Skin = 0.02f;
    private const float StepHeight = 0.2f;
    private const float RepathInterval = 0.25f;

    private Rigidbody rb;
    private NavMeshAgent agent;
    private Collider[] cartColliders;
    private readonly RaycastHit[] hits = new RaycastHit[16];

    private State state = State.Following;
    private Vector3 velocity;
    private bool chasing;
    private float nextRepathTime;

    // Desatascar
    private Vector3 lastPosition;
    private float stuckTimer;
    private float escapeUntil;
    private Vector3 escapeDirection;
    private int escapeSide = 1;

    public bool IsParked => state == State.Parked;

    private bool UsingAgent => agent != null && agent.enabled && agent.isOnNavMesh;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        if (player == null)
        {
            var fpc = FindFirstObjectByType<FirstPersonController>();
            if (fpc != null) player = fpc.transform;
        }
        if (cashierZone == null) cashierZone = FindFirstObjectByType<CashierZone>();

        if (player == null || handle == null)
        {
            Debug.LogError("CartFollower: asigna el Player y el Handle (marcador trasero).", this);
            enabled = false;
            return;
        }

        // El NavMeshAgent solo calcula la ruta; el movimiento lo hace este script
        agent = GetComponent<NavMeshAgent>();
        if (agent != null)
        {
            agent.updatePosition = false;
            agent.updateRotation = false;
        }

        // El jugador puede atravesar el carrito: así nunca se queda atascado contra él
        cartColliders = GetComponentsInChildren<Collider>();
        Collider playerCollider = player.GetComponent<Collider>();
        if (playerCollider != null)
            foreach (var c in cartColliders)
                if (c != null) Physics.IgnoreCollision(c, playerCollider, true);

        lastPosition = rb.position;
    }

    // Decide el estado.
    private void Update()
    {
        if (cashierZone == null) return;

        float playerDistance = FlatDistance(player.position, rb.position);

        if (state == State.Following)
        {
            if (cashierZone.Contains(rb.position) && playerDistance <= parkWhenPlayerWithin)
                EnterPark();
        }
        else if (playerDistance > leaveWhenPlayerFartherThan)
        {
            LeavePark();
        }
    }

    private void EnterPark()
    {
        state = State.Parked;
        chasing = false;
        stuckTimer = 0f;
        if (UsingAgent) agent.ResetPath();
    }

    private void LeavePark()
    {
        state = State.Following;
        chasing = false;
        stuckTimer = 0f;
        if (UsingAgent) agent.nextPosition = rb.position;
    }

    // Movimiento
    private void FixedUpdate()
    {
        Vector3 targetVelocity;
        Vector3 faceDirection = Vector3.zero;

        if (state == State.Parked)
        {
            Vector3 delta = cashierZone.ParkPosition - rb.position;
            delta.y = 0f;
            targetVelocity = delta.magnitude > 0.03f
                ? Vector3.ClampMagnitude(delta * 4f, parkSpeed)
                : Vector3.zero;
            faceDirection = cashierZone.ParkForward;
        }
        else
        {
            EnsureAgentOnNavMesh();
            targetVelocity = ComputeFollowVelocity();
            CheckStuck(targetVelocity);

            // Maniobra de escape: unos instantes hacia un lado para salir de una esquina
            if (Time.time < escapeUntil) targetVelocity = escapeDirection * (maxSpeed * 0.6f);
        }

        velocity = Vector3.MoveTowards(velocity, targetVelocity, acceleration * Time.fixedDeltaTime);

        Vector3 move = velocity * Time.fixedDeltaTime;
        if (state == State.Following && blockByObstacles && !UsingAgent)
            move = LimitByObstacles(move);
        if (move.sqrMagnitude > 0f) rb.MovePosition(rb.position + move);

        // Mientras se mueve, el frente mira hacia donde avanza
        if (state == State.Following && velocity.sqrMagnitude > 0.04f)
            faceDirection = new Vector3(velocity.x, 0f, velocity.z);

        if (faceDirection.sqrMagnitude > 0.0001f) RotateFront(faceDirection.normalized);
    }

    private Vector3 ComputeFollowVelocity()
    {
        Vector3 fromPlayer = rb.position - player.position;
        fromPlayer.y = 0f;
        float distance = fromPlayer.magnitude;

        Vector3 dir = distance > 0.01f ? fromPlayer / distance : -FlatForward(player);
        Vector3 target = player.position + dir * followDistance;   // el punto ideal junto al jugador
        target.y = rb.position.y;

        // Histéresis: empieza a moverse si se aleja o se acerca demasiado, y para al llegar
        if (!chasing)
        {
            if (distance > followDistance + tolerance || distance < minDistance) chasing = true;
        }
        else if (Mathf.Abs(distance - followDistance) < 0.15f)
        {
            chasing = false;
        }

        if (!chasing) return Vector3.zero;

        Vector3 delta = target - rb.position;
        delta.y = 0f;
        float remaining = delta.magnitude;
        Vector3 moveDir = remaining > 0.001f ? delta / remaining : Vector3.zero;

        if (UsingAgent)
        {
            agent.nextPosition = rb.position;   // le dice al agente dónde está realmente el carrito
            if (Time.time >= nextRepathTime)
            {
                agent.SetDestination(target);
                nextRepathTime = Time.time + RepathInterval;
            }

            Vector3 steer = agent.steeringTarget - rb.position;
            steer.y = 0f;
            if (!agent.pathPending && steer.sqrMagnitude > 0.0001f) moveDir = steer.normalized;
        }

        float speed = Mathf.Min(maxSpeed, remaining * 4f);
        return moveDir * speed;
    }

    // Si el agente quedó fuera del NavMesh (por un empujón o un roce), lo vuelve a colocar
    private void EnsureAgentOnNavMesh()
    {
        if (agent == null || !agent.enabled || agent.isOnNavMesh) return;

        if (NavMesh.SamplePosition(rb.position, out NavMeshHit hit, 1.5f, NavMesh.AllAreas))
        {
            Vector3 keep = transform.position;
            agent.Warp(hit.position);
            transform.position = keep;
            agent.nextPosition = hit.position;
        }
    }

    // Otra salida si quiere avanzar pero no se mueve.
    private void CheckStuck(Vector3 targetVelocity)
    {
        float moved = (rb.position - lastPosition).magnitude;
        lastPosition = rb.position;

        bool wantsToMove = chasing && targetVelocity.magnitude > 0.5f && Time.time >= escapeUntil;
        bool notMoving = moved / Time.fixedDeltaTime < 0.15f;

        if (wantsToMove && notMoving) stuckTimer += Time.fixedDeltaTime;
        else stuckTimer = 0f;

        if (stuckTimer < stuckTime) return;
        stuckTimer = 0f;

        if (UsingAgent)
        {
            agent.ResetPath();
            agent.nextPosition = rb.position;
            nextRepathTime = 0f;
        }
        else
        {
            Vector3 toTarget = player.position - rb.position;
            toTarget.y = 0f;
            escapeSide = -escapeSide;
            escapeDirection = Vector3.Cross(Vector3.up, toTarget.normalized) * escapeSide;
            escapeUntil = Time.time + 0.6f;
        }
    }

    // Gira solo sobre el eje vertical para que el frente mire hacia 'desiredDir'.
    private void RotateFront(Vector3 desiredDir)
    {
        Vector3 front = rb.position - handle.position;   // del manubrio (atrás) hacia el centro = frente
        front.y = 0f;
        if (invertFront) front = -front;
        if (front.sqrMagnitude < 0.0001f) return;

        float diff = Vector3.SignedAngle(front, desiredDir, Vector3.up);
        Quaternion targetRot = Quaternion.AngleAxis(diff, Vector3.up) * rb.rotation;
        rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRot, turnSpeed * Time.fixedDeltaTime));
    }

    // Obstáculos (sin NavMesh).
    private Vector3 LimitByObstacles(Vector3 move)
    {
        float dist = move.magnitude;
        if (dist < 0.0001f) return move;
        Vector3 dir = move / dist;

        Bounds b = GetCartBounds();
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

            if (Vector3.Dot(hits[i].normal, dir) > -0.05f) continue;

            if (hits[i].distance < best)
            {
                best = hits[i].distance;
                bestNormal = hits[i].normal;
            }
        }

        if (best == float.MaxValue) return move;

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

    private static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }

    private static Vector3 FlatForward(Transform t)
    {
        Vector3 f = t.forward;
        f.y = 0f;
        return f.sqrMagnitude > 0.0001f ? f.normalized : Vector3.forward;
    }
}