using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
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

    [Header("Indicador (opcional)")]
    [Tooltip("Un objeto visible en el suelo (por ejemplo un plano) que cambia de color")]
    [SerializeField] private Renderer indicator;
    [SerializeField] private Color idleColor = new Color(1f, 0.3f, 0.3f, 1f);
    [SerializeField] private Color activeColor = new Color(0.2f, 1f, 0.3f, 1f);

    [Header("Mensaje (opcional)")]
    [SerializeField] private GameObject hintRoot;
    [SerializeField] private TMP_Text hintText;
    [SerializeField] private string readyMessage = "Presiona E para pagar";
    [SerializeField] private string emptyMessage = "Tu carrito está vacío";

    [Header("Escena")]
    [Tooltip("Nombre exacto de la escena de la caja (debe estar en Build Profiles)")]
    [SerializeField] private string cashierScene = "Caja";

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"); // URP / HDRP
    private static readonly int ColorId = Shader.PropertyToID("_Color");         // Built-in

    private MaterialPropertyBlock block;
    private int lastIndicatorState = -1;
    private bool loading;

    private void Awake()
    {
        block = new MaterialPropertyBlock();

        if (cart == null)
        {
            var controller = FindFirstObjectByType<CartController>();
            if (controller != null) cart = controller.transform;
        }
        if (cart == null) Debug.LogWarning("CashierZone: asigna el carrito.", this);
    }

    private void Update()
    {
        bool inside = cart != null && Contains(cart.position);
        bool hasItems = ShoppingData.TotalItems > 0;

        SetIndicator(inside && hasItems);

        if (hintRoot != null) hintRoot.SetActive(inside);
        if (inside && hintText != null) hintText.text = hasItems ? readyMessage : emptyMessage;

        if (inside && hasItems && !loading
            && Cursor.lockState == CursorLockMode.Locked && EPressedThisFrame())
        {
            loading = true;
            Time.timeScale = 1f;
            SceneManager.LoadScene(cashierScene);
        }
    }

    private bool Contains(Vector3 worldPos)
    {
        Vector3 local = Quaternion.Inverse(transform.rotation) * (worldPos - transform.position);
        Vector3 half = zoneSize * 0.5f;
        return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z;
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
    }
}