using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class DropZone : MonoBehaviour
{
    public enum ZoneShape { Box, Sphere }

    [Header("Forma de la zona")]
    [SerializeField] private ZoneShape shape = ZoneShape.Box;
    [Tooltip("Caja: tamaño en metros (X ancho, Y alto, Z largo). Gira junto con la zona")]
    [SerializeField] private Vector3 boxSize = new Vector3(1f, 1f, 1f);
    [Tooltip("Esfera: radio")]
    [SerializeField] private float snapRadius = 1f;
    [Tooltip("Centro de la zona (si está vacío usa este transform)")]
    [SerializeField] private Transform snapPoint;

    [Header("Detección")]
    [Tooltip("Qué parte del objeto debe estar dentro de la zona para contarse (0.5 = la mitad)")]
    [Range(0.05f, 1f)]
    [SerializeField] private float minInsideFraction = 0.5f;

    [Header("Configuración")]
    [Tooltip("Solo acepta objetos con este dropTag (vacío = acepta todos)")]
    [SerializeField] private string acceptedTag = "";
    [Tooltip("Una vez colocado, el objeto ya no se puede volver a agarrar")]
    [SerializeField] private bool lockOnSnap = true;

    [Header("Colocación")]
    [Tooltip("Al colocar, el objeto sube al centro de la parte alta de la zona y cae desde ahí " +
             "(necesita Rigidbody)")]
    [SerializeField] private bool moveToTopOnPlace = true;
    [Tooltip("Opcional: punto desde donde caen los objetos (si está vacío usa el centro de la parte alta de la zona)")]
    [SerializeField] private Transform dropPoint;
    [Tooltip("Separación extra (metros) sobre el punto de caída")]
    [SerializeField] private float dropMargin = 0.05f;
    [Tooltip("Activado: todos se mueven al mismo punto exacto (se encimarán). Anula la opción de arriba")]
    [SerializeField] private bool snapToPoint = false;
    [SerializeField] private bool matchRotation = true;

    [Header("Eventos")]
    public UnityEvent<Draggable> onObjectPlaced;

    private static readonly List<DropZone> all = new();

    private Transform Center => snapPoint != null ? snapPoint : transform;
    public Vector3 SnapPosition => Center.position;
    public bool LockOnSnap => lockOnSnap;
    public bool SnapToPoint => snapToPoint;
    public bool MoveToTopOnPlace => moveToTopOnPlace;

    private void OnEnable() => all.Add(this);
    private void OnDisable() => all.Remove(this);

    private void OnValidate()
    {
        boxSize = Vector3.Max(boxSize, Vector3.one * 0.01f);
        snapRadius = Mathf.Max(0.01f, snapRadius);
        dropMargin = Mathf.Max(0f, dropMargin);
    }

    public Quaternion SnapRotation(Quaternion current) =>
        matchRotation ? Center.rotation : current;

    public bool CanAccept(Draggable d) =>
        string.IsNullOrEmpty(acceptedTag) || d.dropTag == acceptedTag;

    public void NotifyPlaced(Draggable d) => onObjectPlaced?.Invoke(d);

    // Detección
    public bool Contains(Vector3 worldPos)
    {
        // Se calcula sin la escala del objeto: el tamaño es siempre en metros reales
        Vector3 local = Quaternion.Inverse(Center.rotation) * (worldPos - Center.position);

        if (shape == ZoneShape.Sphere)
            return local.sqrMagnitude <= snapRadius * snapRadius;

        Vector3 half = boxSize * 0.5f;
        return Mathf.Abs(local.x) <= half.x
            && Mathf.Abs(local.y) <= half.y
            && Mathf.Abs(local.z) <= half.z;
    }

    public float InsideFraction(Bounds b)
    {
        const int n = 4;
        int inside = 0;
        Vector3 min = b.min;
        Vector3 size = b.size;

        for (int x = 0; x < n; x++)
            for (int y = 0; y < n; y++)
                for (int z = 0; z < n; z++)
                {
                    Vector3 p = new Vector3(
                        min.x + size.x * (x + 0.5f) / n,
                        min.y + size.y * (y + 0.5f) / n,
                        min.z + size.z * (z + 0.5f) / n);
                    if (Contains(p)) inside++;
                }

        return inside / (float)(n * n * n);
    }

    public static DropZone FindClosest(Vector3 position, Draggable d)
    {
        Bounds b = d.GetBounds();
        b.center += position - d.transform.position; // bounds del objeto en la posición indicada

        DropZone best = null;
        float bestFraction = 0f;

        foreach (var z in all)
        {
            if (!z.CanAccept(d)) continue;
            float f = z.InsideFraction(b);
            if (f >= z.minInsideFraction && f > bestFraction)
            {
                bestFraction = f;
                best = z;
            }
        }
        return best;
    }

    // Posición de caída
    private Vector3 DropAnchor()
    {
        if (dropPoint != null) return dropPoint.position;
        float halfHeight = shape == ZoneShape.Box ? boxSize.y * 0.5f : snapRadius;
        return Center.position + Vector3.up * halfHeight; // centro de la parte alta
    }

    public Vector3 GetDropPosition(Draggable d)
    {
        Bounds b = d.GetBounds();
        Vector3 pivotOffset = d.transform.position - b.center;
        Vector3 center = DropAnchor() + Vector3.up * (b.extents.y + dropMargin);
        return center + pivotOffset;
    }

    private void OnDrawGizmos()
    {
        Gizmos.matrix = Matrix4x4.TRS(Center.position, Center.rotation, Vector3.one);

        if (shape == ZoneShape.Box)
        {
            Gizmos.color = new Color(0f, 1f, 0f, 0.08f);
            Gizmos.DrawCube(Vector3.zero, boxSize);
            Gizmos.color = new Color(0f, 1f, 0f, 0.6f);
            Gizmos.DrawWireCube(Vector3.zero, boxSize);
        }
        else
        {
            Gizmos.color = new Color(0f, 1f, 0f, 0.6f);
            Gizmos.DrawWireSphere(Vector3.zero, snapRadius);
        }

        Gizmos.matrix = Matrix4x4.identity;

        // Punto desde donde caen los objetos
        if (moveToTopOnPlace)
        {
            Gizmos.color = new Color(1f, 0.9f, 0f, 0.9f);
            Gizmos.DrawSphere(DropAnchor(), 0.06f);
        }
    }
}