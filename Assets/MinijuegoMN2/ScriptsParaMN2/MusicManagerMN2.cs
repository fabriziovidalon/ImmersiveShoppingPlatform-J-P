using UnityEngine;

public class MusicManagerMN2 : MonoBehaviour
{
    private static MusicManagerMN2 instancia;

    private void Awake()
    {
        if (instancia != null)
        {
            Destroy(gameObject);
            return;
        }

        instancia = this;

        DontDestroyOnLoad(gameObject);
    }
}