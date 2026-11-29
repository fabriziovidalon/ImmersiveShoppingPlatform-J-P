using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MinigameResultScene : MonoBehaviour
{
    [Tooltip("Marcado en la escena de Win. Desmarcado en la de GameOver")]
    [SerializeField] private bool won;

    [Tooltip("Nombre exacto de la escena de la caja (debe estar en Build Profiles)")]
    [SerializeField] private string cashierScene = "Caja";

    [Tooltip("Opcional: botón que vuelve a la caja (también puedes usar ReturnToCashier en su OnClick)")]
    [SerializeField] private Button returnButton;

    [Tooltip("Opcional: segundos antes de volver solo a la caja (0 = solo con botón)")]
    [SerializeField] private float autoReturnDelay = 0f;

    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 1f;

        // Guarda el resultado; si se ganó, aplica el descuento
        ShoppingData.SetMinigameResult(won);

        if (returnButton != null) returnButton.onClick.AddListener(ReturnToCashier);
        if (autoReturnDelay > 0f) Invoke(nameof(ReturnToCashier), autoReturnDelay);
    }

    public void ReturnToCashier() => SceneManager.LoadScene(cashierScene);
}