using UnityEngine;

public class PlayerProjectileMN2 : MonoBehaviour
{
    [SerializeField] private float speed = 8f;

    private void Update()
    {
        transform.Translate(Vector2.up * speed * Time.deltaTime);

        if (transform.position.y > 6f)
        {
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Enemy"))
        {
            GameObject player =
                GameObject.FindGameObjectWithTag("Player");

            PlayerControllerMN2 playerController =
                player.GetComponent<PlayerControllerMN2>();

            playerController.score += 100;

            Destroy(collision.gameObject);
            Destroy(gameObject);
        }
    }
}