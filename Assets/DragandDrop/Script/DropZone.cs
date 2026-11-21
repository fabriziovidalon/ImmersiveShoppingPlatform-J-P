using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Zona donde se pueden soltar tantos objetos como quieras.
/// </summary>
public class DropZone : MonoBehaviour
{
    [Header("Configuración")]
    [Tooltip("Distancia máxima para que el objeto cuente como 'dentro' de la zona")]
    [SerializeField] private float snapRadius = 1f;
    [SerializeField] private Transform snapPoint;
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

    public Vector3 SnapPosition => (snapPoint != null ? snapPoint : transform).position;
    public bool LockOnSnap => lockOnSnap;
    public bool SnapToPoint => snapToPoint;

    private void OnEnable() => all.Add(this);
    private void OnDisable() => all.Remove(this);

    public Quaternion SnapRotation(Quaternion current) =>
        matchRotation ? (snapPoint != null ? snapPoint : transform).rotation : current;

    public bool CanAccept(Draggable d) =>
        string.IsNullOrEmpty(acceptedTag) || d.dropTag == acceptedTag;

    public void NotifyPlaced(Draggable d) => onObjectPlaced?.Invoke(d);

    public static DropZone FindClosest(Vector3 position, Draggable d)
    {
        DropZone best = null;
        float bestDist = float.MaxValue;

        foreach (var z in all)
        {
            if (!z.CanAccept(d)) continue;
            float dist = Vector3.Distance(position, z.SnapPosition);
            if (dist <= z.snapRadius && dist < bestDist)
            {
                bestDist = dist;
                best = z;
            }
        }
        return best;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0f, 1f, 0f, 0.35f);
        Gizmos.DrawWireSphere(SnapPosition, snapRadius);
    }
}