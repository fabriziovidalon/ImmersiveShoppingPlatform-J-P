using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MiniGameManager : MonoBehaviour
{
    [Header("Reglas")]
    [SerializeField] private int targetsToWin = 8;
    [SerializeField] private float timeLimit = 15f;
    [Tooltip("Cada cuántos segundos aparece un objetivo nuevo")]
    [SerializeField] private float spawnInterval = 0.7f;
    [Tooltip("Cuánto tiempo permanece cada objetivo antes de desaparecer")]
    [SerializeField] private float targetLifetime = 1.4f;

    [Header("Objetivos")]
    [Tooltip("Prefab de un Button de UI (por ejemplo, un círculo)")]
    [SerializeField] private Button targetPrefab;
    [Tooltip("Zona (RectTransform) donde aparecen los objetivos")]
    [SerializeField] private RectTransform playArea;

    [Header("Pantallas")]
    [SerializeField] private GameObject startPanel;
    [SerializeField] private Button startButton;
    [SerializeField] private TMP_Text infoText;
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private TMP_Text resultText;
    [SerializeField] private Button backButton;

    [Header("Escenas")]
    [SerializeField] private string cashierScene = "Caja";

    private bool playing;
    private float timeLeft;
    private int hits;

    private void Start()
    {
        // Cámara fija y mouse: cursor libre y visible
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 1f;

        startPanel.SetActive(true);
        resultPanel.SetActive(false);
        infoText.text = "";

        startButton.onClick.AddListener(BeginGame);
        backButton.onClick.AddListener(() => SceneManager.LoadScene(cashierScene));
    }

    private void BeginGame()
    {
        startPanel.SetActive(false);
        hits = 0;
        timeLeft = timeLimit;
        playing = true;
        UpdateInfo();
        StartCoroutine(SpawnLoop());
    }

    private void Update()
    {
        if (!playing) return;

        timeLeft -= Time.deltaTime;
        UpdateInfo();
        if (timeLeft <= 0f) EndGame(false);
    }

    private IEnumerator SpawnLoop()
    {
        while (playing)
        {
            SpawnTarget();
            yield return new WaitForSeconds(spawnInterval);
        }
    }

    private void SpawnTarget()
    {
        Button target = Instantiate(targetPrefab, playArea);

        var rt = (RectTransform)target.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);

        // Posición aleatoria dentro de la zona de juego
        Vector2 half = (playArea.rect.size - rt.sizeDelta) * 0.5f;
        rt.anchoredPosition = new Vector2(Random.Range(-half.x, half.x), Random.Range(-half.y, half.y));

        target.onClick.AddListener(() =>
        {
            if (!playing) return;
            hits++;
            Destroy(target.gameObject);
            UpdateInfo();
            if (hits >= targetsToWin) EndGame(true);
        });

        Destroy(target.gameObject, targetLifetime);   // desaparece si no se pulsa a tiempo
    }

    private void EndGame(bool won)
    {
        if (!playing) return;
        playing = false;
        StopAllCoroutines();

        foreach (Transform child in playArea) Destroy(child.gameObject);

        // Guarda el resultado; si se ganó, aplica el descuento
        ShoppingData.SetMinigameResult(won);

        resultPanel.SetActive(true);
        resultText.text = won ? "¡GANASTE!" : "GAME OVER";
    }

    private void UpdateInfo()
    {
        infoText.text = "Tiempo: " + Mathf.CeilToInt(Mathf.Max(0f, timeLeft)) +
                        "     Aciertos: " + hits + "/" + targetsToWin;
    }
}