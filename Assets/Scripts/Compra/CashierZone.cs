using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class CashierZone : MonoBehaviour
{
    [Header("Referencias")]
    [Tooltip("El objeto raíz del carrito. Si está vacío lo busca solo")]
    [SerializeField] private Transform cart;
    [Tooltip("Tamaño de la zona en metros (X, Y, Z). Gira junto con este objeto")]
    [SerializeField] private Vector3 zoneSize = new Vector3(3f, 2f, 3f);
    [Tooltip("Dónde se estaciona el carrito (su centro va a este punto). Gira el punto para elegir " +
             "hacia dónde mira el carrito. Si está vacío usa el centro de la zona")]
    [SerializeField] private Transform parkPoint;
    [Tooltip("El jugador debe estar a menos de esta distancia del punto de estacionamiento para ver los mensajes y pagar")]
    [SerializeField] private float interactDistance = 5f;

    [Header("Indicador (opcional)")]
    [Tooltip("Un objeto visible en el suelo (por ejemplo un plano) que cambia de color")]
    [SerializeField] private Renderer indicator;
    [SerializeField] private Color idleColor = new Color(1f, 0.3f, 0.3f, 1f);
    [SerializeField] private Color activeColor = new Color(0.2f, 1f, 0.3f, 1f);

    [Header("Mensajes con imagen (opcional)")]
    [Tooltip("Imagen (o cualquier objeto) que se muestra cuando puedes pulsar E para pagar")]
    [SerializeField] private GameObject readyHint;
    [Tooltip("Imagen (o cualquier objeto) que se muestra cuando el carrito está vacío")]
    [SerializeField] private GameObject emptyHint;

    [Header("Escena")]
    [Tooltip("Nombre exacto de la escena de la caja (debe estar en Build Profiles)")]
    [SerializeField] private string cashierScene = "Caja";

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"); // URP / HDRP
    private static readonly int ColorId = Shader.PropertyToID("_Color");         // Built-in

    private MaterialPropertyBlock block;
    private CartFollower follower;
    private Transform player;
    private int lastIndicatorState = -1;
    private bool loading;

    // Posición donde se estaciona el carrito.
    public Vector3 ParkPosition => parkPoint != null ? parkPoint.position : transform.position;

    // Dirección (horizontal) hacia donde debe mirar el carrito al estacionarse.
    public Vector3 ParkForward
    {
        get
        {
            Vector3 f = (parkPoint != null ? parkPoint : transform).forward;
            f.y = 0f;
            return f.sqrMagnitude > 0.0001f ? f.normalized : Vector3.forward;
        }
    }

    private void Awake()
    {
        block = new MaterialPropertyBlock();

        follower = FindFirstObjectByType<CartFollower>();
        if (cart == null && follower != null) cart = follower.transform;
        if (cart == null) Debug.LogWarning("CashierZone: asigna el carrito.", this);

        var fpc = FindFirstObjectByType<FirstPersonController>();
        if (fpc != null) player = fpc.transform;

        MakeNonBlocking(readyHint);
        MakeNonBlocking(emptyHint);
        SetHints(false, false);
    }

    private void Update()
    {
        // El carrito cuenta como "en la caja" solo cuando está ESTACIONADO
        // (si no hay CartFollower, se usa la posición del carrito dentro de la zona)
        bool parked = follower != null
            ? follower.IsParked
            : (cart != null && Contains(cart.position));

        bool playerNear = player == null
            || Vector3.Distance(player.position, ParkPosition) <= interactDistance;

        bool hasItems = ShoppingData.TotalItems > 0;
        bool active = parked && playerNear;

        SetIndicator(parked && hasItems);
        SetHints(active && hasItems, active && !hasItems);

        if (active && hasItems && !loading
            && Cursor.lockState == CursorLockMode.Locked && EPressedThisFrame())
        {
            loading = true;
            Time.timeScale = 1f;
            SceneTransition.Load(cashierScene);
        }
    }

    public bool Contains(Vector3 worldPos)
    {
        Vector3 local = Quaternion.Inverse(transform.rotation) * (worldPos - transform.position);
        Vector3 half = zoneSize * 0.5f;
        return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z;
    }

    private void SetHints(bool ready, bool empty)
    {
        if (readyHint != null && readyHint.activeSelf != ready) readyHint.SetActive(ready);
        if (emptyHint != null && emptyHint.activeSelf != empty) emptyHint.SetActive(empty);
    }

    private static void MakeNonBlocking(GameObject go)
    {
        if (go == null) return;
        foreach (var g in go.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
    }

    private void SetIndicator(bool active)
    {
        if (indicator == null) return;

        int state = active ? 1 : 0;
        if (state == lastIndicatorState) return;   // solo cambia el color cuando hace falta
        lastIndicatorState = state;

        Color c = active ? activeColor : idleColor;
        indicator.GetPropertyBlock(block);
        block.SetColor(BaseColorId, c);
        block.SetColor(ColorId, c);
        indicator.SetPropertyBlock(block);
    }

    private bool EPressedThisFrame()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.E);
#endif
    }

    private void OnDrawGizmos()
    {
        Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
        Gizmos.color = new Color(0f, 0.8f, 1f, 0.12f);
        Gizmos.DrawCube(Vector3.zero, zoneSize);
        Gizmos.color = new Color(0f, 0.8f, 1f, 0.8f);
        Gizmos.DrawWireCube(Vector3.zero, zoneSize);
        Gizmos.matrix = Matrix4x4.identity;

        // Punto de estacionamiento: esfera + flecha hacia donde mirará el carrito
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(ParkPosition, 0.2f);
        Gizmos.DrawRay(ParkPosition, ParkForward * 0.8f);
    }
}