using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class UIManager : MonoBehaviour
{
    [Header("Monedas")]
    public TMP_Text coinText;

    private int totalCoins = 0;
    private int collectedCoins = 0;

    [Header("Temporizador")]
    public TMP_Text timeText;
    public float startTime = 10f;
    private float timeLeft;

    [Header("Vidas")]
    public TMP_Text livesText;

    private void Start()
    {
        GameObject[] coins = GameObject.FindGameObjectsWithTag("Coin");

        totalCoins = coins.Length;
        timeLeft = startTime;

        UpdateCoinText();
        UpdateLivesText();

        if (timeText != null)
        {
            timeText.text = timeLeft.ToString("F2");
        }
    }

    private void Update()
    {
        timeLeft -= Time.deltaTime;
        timeLeft = Mathf.Max(timeLeft, 0f);

        if (timeText != null)
        {
            timeText.text = timeLeft.ToString("F2");
        }

        UpdateLivesText();

        if (timeLeft <= 0f)
        {
            if (GameManagerM.Instance != null)
            {
                GameManagerM.Instance.LoseLife();
            }
            else
            {
                Debug.LogError("GameManagerM.Instance es NULL");
            }
        }
    }

    public void CoinCollected()
    {
        collectedCoins++;

        UpdateCoinText();

        if (collectedCoins >= totalCoins)
        {
            LoadNextLevel();
        }
    }

    private void UpdateCoinText()
    {
        if (coinText != null)
        {
            coinText.text = $"{collectedCoins} / {totalCoins}";
        }
    }

    private void UpdateLivesText()
    {
        if (livesText != null && GameManagerM.Instance != null)
        {
            livesText.text = $"Vidas: {GameManagerM.Instance.lives}";
        }
    }

    private void LoadNextLevel()
    {
        SceneManager.LoadScene("WinScene");
    }
}