using TMPro;
using UnityEngine;

public class PlayerUIMN2 : MonoBehaviour
{
    [SerializeField] private PlayerControllerMN2 player;

    [SerializeField] private TMP_Text vidasTexto;

    [SerializeField] private TMP_Text scoreTexto;

    void Update()
    {
        vidasTexto.text =
            "Vidas: " + player.lives;

        scoreTexto.text =
            "Score: " + player.score;
    }
}