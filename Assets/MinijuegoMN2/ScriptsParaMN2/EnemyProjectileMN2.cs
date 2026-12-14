using UnityEngine;

public class EnemyProjectileMN2 : MonoBehaviour
{
    [SerializeField] private float speed = 4f;

    private void Update()
    {
        transform.Translate(Vector2.down * speed * Time.deltaTime);

        if (transform.position.y < -6f)
        {
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            PlayerControllerMN2 player =
                collision.GetComponent<PlayerControllerMN2>();

            if (player != null)
            {
                player.TakeDamage();
            }

            Destroy(gameObject);
        }
    }
}