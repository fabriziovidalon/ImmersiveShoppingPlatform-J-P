using UnityEngine;

public class Coin : MonoBehaviour
{
    private UIManager uiManager;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.transform.CompareTag("Player"))
        {
            uiManager = Object.FindFirstObjectByType<UIManager>();

            if (uiManager != null)
            {
                uiManager.CoinCollected();
            }

            Destroy(gameObject);
        }
    }
}