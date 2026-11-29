using UnityEngine;
using UnityEngine.SceneManagement;

public class GameOver1Manager : MonoBehaviour
{
    public void VolverACaja()
    {
        SceneManager.LoadScene("Caja");
    }
}