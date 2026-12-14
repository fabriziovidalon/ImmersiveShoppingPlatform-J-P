using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameTimerMN2 : MonoBehaviour
{
    [SerializeField] private float tiempoLimite = 60f;
    [SerializeField] private TMP_Text tiempoTexto;

    private float tiempoActual;

    void Start()
    {
        tiempoActual = tiempoLimite;
    }

    void Update()
    {
        tiempoActual -= Time.deltaTime;

        tiempoTexto.text =
            "Tiempo: " + Mathf.CeilToInt(tiempoActual);

        if (tiempoActual <= 0)
        {
            SceneManager.LoadScene("GameOverSceneMN2");
        }
    }
}