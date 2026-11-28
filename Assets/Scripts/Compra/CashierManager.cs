using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class CashierManager : MonoBehaviour
{
    [Header("Textos")]
    [Tooltip("Lo que dice el cajero")]
    [SerializeField] private TMP_Text dialogueText;
    [Tooltip("Resumen de la compra (productos, precios, total)")]
    [SerializeField] private TMP_Text receiptText;

    [Header("Botones")]
    [SerializeField] private Button payButton;
    [SerializeField] private Button minigameButton;
    [Tooltip("Aparece después del minijuego")]
    [SerializeField] private Button finishButton;

    [Header("Final de la simulación")]
    [SerializeField] private GameObject endPanel;
    [SerializeField] private TMP_Text endText;
    [SerializeField] private Button quitButton;

    [Header("Escenas")]
    [Tooltip("Nombre exacto de la escena del minijuego (debe estar en Build Profiles)")]
    [SerializeField] private string minigameScene = "Minijuego";

    private void Start()
    {
        // En esta escena la cámara es fija y se usa el mouse: cursor libre y visible
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 1f;

        payButton.onClick.AddListener(FinishPurchase);
        minigameButton.onClick.AddListener(StartMinigame);
        finishButton.onClick.AddListener(FinishPurchase);
        quitButton.onClick.AddListener(QuitSimulation);

        endPanel.SetActive(false);

        if (ShoppingData.MinigamePlayed) ShowResult();
        else ShowOffer();
    }

    // Primera visita: resumen + pagar o jugar
    private void ShowOffer()
    {
        CartLine candidate = ShoppingData.FindDiscountCandidate();

        string msg = "¡Hola! Llevas " + ShoppingData.TotalItems + " producto(s). " +
                     "El total es " + ShoppingData.Money(ShoppingData.Total) + ".";

        if (candidate != null)
            msg += "\n¿Quieres pagar ahora o jugar un minijuego para ganar un " +
                   candidate.discountPercent.ToString("0.##") + "% de descuento en " + candidate.name + "?";
        else
            msg += "\n¿Quieres pagar?";

        SetTexts(msg);
        payButton.gameObject.SetActive(true);
        minigameButton.gameObject.SetActive(candidate != null);
        finishButton.gameObject.SetActive(false);
    }

    // Al volver del minijuego: dice si se ganó el descuento y ofrece finalizar
    private void ShowResult()
    {
        CartLine line = ShoppingData.OfferedLine;
        string msg;

        if (ShoppingData.MinigameWon && line != null)
            msg = "¡Felicidades! Ganaste el " + line.discountPercent.ToString("0.##") +
                  "% de descuento en " + line.name + ".\nTu nuevo total es " +
                  ShoppingData.Money(ShoppingData.Total) + ".";
        else
            msg = "¡Qué lástima! No conseguiste el descuento.\nTu total sigue siendo " +
                  ShoppingData.Money(ShoppingData.Total) + ".";

        SetTexts(msg);
        payButton.gameObject.SetActive(false);
        minigameButton.gameObject.SetActive(false);
        finishButton.gameObject.SetActive(true);
    }

    private void StartMinigame()
    {
        ShoppingData.OfferDiscount(ShoppingData.FindDiscountCandidate());
        SceneManager.LoadScene(minigameScene);
    }

    private void FinishPurchase()
    {
        SetTexts("¡Gracias por tu compra! Que tengas un excelente día.");
        payButton.gameObject.SetActive(false);
        minigameButton.gameObject.SetActive(false);
        finishButton.gameObject.SetActive(false);

        endPanel.SetActive(true);
        endText.text = "Compra finalizada\nTotal pagado: " + ShoppingData.Money(ShoppingData.Total);
    }

    private void QuitSimulation()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void SetTexts(string dialogue)
    {
        dialogueText.text = dialogue;
        receiptText.text = ShoppingData.BuildReceipt();
    }
}