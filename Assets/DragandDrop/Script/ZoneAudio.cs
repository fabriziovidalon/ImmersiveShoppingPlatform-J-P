using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class ZoneAudio : MonoBehaviour
{
    [SerializeField] private AudioClip placedClip;
    [SerializeField, Range(0f, 1f)] private float volume = 1f;
    [Tooltip("Desactivado: se escucha igual desde cualquier lugar. Activado: depende de la distancia")]
    [SerializeField] private bool spatialSound = false;
    [Tooltip("Tiempo mínimo (segundos) entre dos reproducciones")]
    [SerializeField] private float minInterval = 0.1f;

    private AudioSource source;
    private float lastTime = -10f;

    private void Awake()
    {
        source = GetComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = spatialSound ? 1f : 0f;
    }
    public void PlayPlaced(Draggable placed)
    {
        if (placedClip == null || Time.unscaledTime - lastTime < minInterval) return;
        lastTime = Time.unscaledTime;
        source.PlayOneShot(placedClip, volume);
    }
}