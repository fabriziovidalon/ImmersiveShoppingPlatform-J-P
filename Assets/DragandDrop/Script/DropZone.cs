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

    [Header("Configuración")]
    [Tooltip("Solo acepta objetos con este dropTag (vacío = acepta todos)")]
    [SerializeField] private string acceptedTag = "";
    [Tooltip("Una vez colocado, el objeto ya no se puede volver a agarrar")]
    [SerializeField] private bool lockOnSnap = true;

    [Header("Colocación")]
    [Tooltip("Desactivado: el objeto se queda donde lo sueltas (y cae si tiene Rigidbody). " +
             "Activado: todos se mueven al mismo punto exacto (se encimarán)")]
    [SerializeField] private bool snapToPoint = false;
    [SerializeField] private bool matchRotation = true;

    [Header("Eventos")]
    public UnityEvent<Draggable> onObjectPlaced;

    private static readonly List<DropZone> all = new();

    private Transform Center => snapPoint != null ? snapPoint : transform;
    public Vector3 SnapPosition => Center.position;
    public bool LockOnSnap => lockOnSnap;
    public bool SnapToPoint => snapToPoint;

    private void OnEnable() => all.Add(this);
    private void OnDisable() => all.Remove(this);

    private void OnValidate()
    {
        boxSize = Vector3.Max(boxSize, Vector3.one * 0.01f);
        snapRadius = Mathf.Max(0.01f, snapRadius);
    }

    public Quaternion SnapRotation(Quaternion current) =>
        matchRotation ? Center.rotation : current;

    public bool CanAccept(Draggable d) =>
        string.IsNullOrEmpty(acceptedTag) || d.dropTag == acceptedTag;

    public void NotifyPlaced(Draggable d) => onObjectPlaced?.Invoke(d);

    /// <summary>¿Está este punto del mundo dentro de la zona?</summary>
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

    public static DropZone FindClosest(Vector3 position, Draggable d)
    {
        DropZone best = null;
        float bestDist = float.MaxValue;

        foreach (var z in all)
        {
            if (!z.CanAccept(d) || !z.Contains(position)) continue;
            float dist = Vector3.Distance(position, z.SnapPosition);
            if (dist < bestDist)
            {
                bestDist = dist;
                best = z;
            }
        }
        return best;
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
    }
}