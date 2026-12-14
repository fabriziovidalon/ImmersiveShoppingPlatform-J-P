using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManagerMN2 : MonoBehaviour
{
    [SerializeField] private float horizontalOffset = 1.5f;
    [SerializeField] private float verticalOffset = 1f;

    [SerializeField] private float verticalStart = 3.5f;
    [SerializeField] private float horizontalStart = -7f;

    [SerializeField] private float verticalMoveAmount = 0.5f;
    [SerializeField] private float horizontalMoveAmount = 0.25f;
    [SerializeField] private float moveDelay = 0.5f;

    [SerializeField] private float leftLimit = -8f;
    [SerializeField] private float rightLimit = 8f;

    [SerializeField] GameObject enemy;

    void Start()
    {
        SpawnEnemies();
        InvokeRepeating("MoveEnemies", 0.5f, moveDelay);
    }

    private void SpawnEnemies()
    {
        for (int i = 0; i < 5; i++)
        {
            for (int j = 0; j < 10; j++)
            {
                Instantiate(
                    enemy,
                    new Vector3(
                        horizontalStart + (j * horizontalOffset),
                        verticalStart - (i * verticalOffset),
                        0
                    ),
                    Quaternion.identity
                );
            }
        }
    }

    private void Update()
    {
        if (FindObjectsOfType<EnemyMN2>().Length == 0)
        {
            SceneManager.LoadScene("WinSceneMN2");
        }
    }

    private void MoveEnemies()
    {
        bool reachedBorder = false;

        foreach (var enemy in GameObject.FindGameObjectsWithTag("Enemy"))
        {
            float posX = enemy.transform.position.x;

            if (posX >= rightLimit || posX <= leftLimit)
            {
                reachedBorder = true;
                break;
            }
        }

        if (reachedBorder)
        {
            horizontalMoveAmount *= -1;

            foreach (var enemy in GameObject.FindGameObjectsWithTag("Enemy"))
            {
                enemy.transform.position += Vector3.down * verticalMoveAmount;
            }
        }

        foreach (var enemy in GameObject.FindGameObjectsWithTag("Enemy"))
        {
            enemy.transform.position +=
                new Vector3(horizontalMoveAmount, 0, 0);
        }
    }
}