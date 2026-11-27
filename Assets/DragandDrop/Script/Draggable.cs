using System.Collections;
using UnityEngine;


[RequireComponent(typeof(Collider))]
public class Draggable : MonoBehaviour
{
    [Tooltip("Etiqueta para que solo ciertas DropZones lo acepten (opcional)")]
    public string dropTag = "";

    [SerializeField] private bool canBeMoved = true;
    [SerializeField] private float snapDuration = 0.15f;

    [Header("Highlight")]
    [SerializeField] private Color highlightColor = new Color(0.3f, 1f, 0.3f, 1f);
    [Tooltip("Desactivado: se resalta mientras lo tienes seleccionado. " +
             "Activado: solo se resalta cuando está sobre una zona válida")]
    [SerializeField] private bool highlightOnlyOverZone = false;

    public bool CanBeMoved => canBeMoved;
    public bool HighlightOnlyOverZone => highlightOnlyOverZone;

    private Vector3 startPosition;
    private Quaternion startRotation;
    private Rigidbody rb;
    private bool rbOriginalKinematic;
    private Coroutine moveRoutine;

    private Renderer[] renderers;
    private MaterialPropertyBlock block;
    private bool highlighted;
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"); // URP / HDRP
    private static readonly int ColorId = Shader.PropertyToID("_Color");         // Built-in

    private void Awake()
    {
        startPosition = transform.position;
        startRotation = transform.rotation;
        rb = GetComponent<Rigidbody>();
        if (rb != null) rbOriginalKinematic = rb.isKinematic;

        renderers = GetComponentsInChildren<Renderer>();
        block = new MaterialPropertyBlock();
    }

    public void SetMovable(bool value) => canBeMoved = value;

    /// <summary>Caja que envuelve todo el objeto (incluye sus hijos), en coordenadas del mundo.</summary>
    public Bounds GetBounds()
    {
        if (renderers == null || renderers.Length == 0)
            return new Bounds(transform.position, Vector3.one * 0.1f);

        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
        return b;
    }

    /// <summary>Resalta este objeto. Usa MaterialPropertyBlock (no crea copias de materiales).</summary>
    public void SetHighlight(bool on)
    {
        if (on == highlighted) return;
        highlighted = on;

        foreach (var r in renderers)
        {
            if (on)
            {
                r.GetPropertyBlock(block);
                block.SetColor(BaseColorId, highlightColor);
                block.SetColor(ColorId, highlightColor);
                r.SetPropertyBlock(block);
            }
            else
            {
                r.SetPropertyBlock(null);
            }
        }
    }

    public void OnDragStart()
    {
        if (moveRoutine != null) StopCoroutine(moveRoutine);
        if (rb != null) rb.isKinematic = true; // evita que la física pelee con el arrastre
        if (!highlightOnlyOverZone) SetHighlight(true);
    }

    public void OnDragEnd()
    {
        SetHighlight(false);
        if (rb != null) rb.isKinematic = rbOriginalKinematic;
    }

    public void SnapTo(DropZone zone)
    {
        SetHighlight(false);
        if (zone.LockOnSnap) canBeMoved = false;
        zone.NotifyPlaced(this);

        if (zone.SnapToPoint)
            moveRoutine = StartCoroutine(MoveTo(zone.SnapPosition, zone.SnapRotation(transform.rotation), true));
        else if (zone.MoveToTopOnPlace && rb != null)
            // Sube al centro de la parte alta de la zona y cae desde ahí por gravedad
            moveRoutine = StartCoroutine(MoveTo(zone.GetDropPosition(this), transform.rotation, false));
        else
            OnDragEnd(); // se queda donde lo soltaste
    }

    public void ReturnToStart()
    {
        SetHighlight(false);
        moveRoutine = StartCoroutine(MoveTo(startPosition, startRotation, false));
    }

    private IEnumerator MoveTo(Vector3 pos, Quaternion rot, bool keepKinematic)
    {
        Vector3 fromPos = transform.position;
        Quaternion fromRot = transform.rotation;
        float t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, snapDuration);
            float k = Mathf.SmoothStep(0f, 1f, t);
            transform.SetPositionAndRotation(
                Vector3.Lerp(fromPos, pos, k),
                Quaternion.Slerp(fromRot, rot, k));
            yield return null;
        }

        transform.SetPositionAndRotation(pos, rot);
        if (rb != null) rb.isKinematic = keepKinematic ? true : rbOriginalKinematic;
    }
}