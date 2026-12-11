using TMPro;
using UnityEngine;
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
    [Tooltip("Aparece cuando ya no quedan descuentos por jugar")]
    [SerializeField] private Button finishButton;

    [Header("Final de la simulación")]
    [SerializeField] private GameObject endPanel;
    [SerializeField] private TMP_Text endText;
    [SerializeField] private Button quitButton;

    private bool loading;

    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 1f;

        payButton.onClick.AddListener(FinishPurchase);
        minigameButton.onClick.AddListener(StartMinigame);
        finishButton.onClick.AddListener(FinishPurchase);
        quitButton.onClick.AddListener(QuitSimulation);

        endPanel.SetActive(false);

        // Si venimos de un minijuego, el cajero comenta primero cómo fue
        string resultMessage = null;
        if (ShoppingData.HasLastResult)
        {
            resultMessage = BuildResultMessage();
            ShoppingData.ClearLastResult();
        }

        ShowOffer(resultMessage);
    }

    // Muestra el estado actual: ofrece el siguiente minijuego pendiente, o permite pagar / finalizar
    private void ShowOffer(string resultMessage)
    {
        CartLine next = ShoppingData.FindNextPending();
        string total = ShoppingData.Money(ShoppingData.Total);
        string msg;

        if (next != null)
        {
            string percent = next.discountPercent.ToString("0.##");

            if (resultMessage == null)
                msg = "¡Hola! Llevas " + ShoppingData.TotalItems + " producto(s). El total es " + total + "." +
                      "\n¿Quieres pagar ahora o jugar un minijuego para ganar un " + percent +
                      "% de descuento en " + next.name + "?";
            else
                msg = resultMessage + "\nTu total es " + total + "." +
                      "\nMira, también hay un descuento del " + percent + "% en " + next.name +
                      ". ¿Quieres jugar otro minijuego o prefieres pagar ya?";

            SetButtons(pay: true, minigame: true, finish: false);
        }
        else if (resultMessage != null)
        {
            // Ya se jugaron todos los minijuegos
            msg = resultMessage + "\nTu total final es " + total + ".";
            SetButtons(pay: false, minigame: false, finish: true);
        }
        else
        {
            msg = "¡Hola! Llevas " + ShoppingData.TotalItems + " producto(s). El total es " + total +
                  ".\n¿Quieres pagar?";
            SetButtons(pay: true, minigame: false, finish: false);
        }

        SetTexts(msg);
    }

    private string BuildResultMessage()
    {
        CartLine line = ShoppingData.LastResultLine;
        string percent = line.discountPercent.ToString("0.##");

        return ShoppingData.LastResultWon
            ? "¡Felicidades! Ganaste el " + percent + "% de descuento en " + line.name + "."
            : "¡Qué lástima! No conseguiste el descuento en " + line.name + ".";
    }

    private void StartMinigame()
    {
        if (loading) return;

        CartLine next = ShoppingData.FindNextPending();
        if (next == null) return;

        loading = true;
        ShoppingData.OfferDiscount(next);        // recuerda de qué producto es este minijuego
        SceneTransition.Load(next.minigameScene); // el minijuego propio de ese producto
    }

    private void FinishPurchase()
    {
        SetTexts("¡Gracias por tu compra! Que tengas un excelente día.");
        SetButtons(pay: false, minigame: false, finish: false);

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

    private void SetButtons(bool pay, bool minigame, bool finish)
    {
        payButton.gameObject.SetActive(pay);
        minigameButton.gameObject.SetActive(minigame);
        finishButton.gameObject.SetActive(finish);
    }

    private void SetTexts(string dialogue)
    {
        dialogueText.text = dialogue;
        receiptText.text = ShoppingData.BuildReceipt();
    }
}