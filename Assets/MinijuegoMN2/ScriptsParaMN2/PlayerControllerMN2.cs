using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerControllerMN2 : MonoBehaviour
{
    [Header("Movimiento")]
    [SerializeField] private float speed = 5f;

    [Header("Sprites")]
    [SerializeField] private Sprite leftShip;
    [SerializeField] private Sprite rightShip;
    [SerializeField] private Sprite centerShip;

    [Header("Disparo")]
    [SerializeField] private GameObject playerProjectile;

    [Header("Límites")]
    [SerializeField] private float leftLimit = -8f;
    [SerializeField] private float rightLimit = 8f;

    [Header("Vida")]
    [SerializeField] private int maxLives = 3;

    public int lives;
    public int score = 0;

    private Rigidbody2D rb2d;
    private SpriteRenderer sr;
    private Vector2 movement;

    private void Awake()
    {
        rb2d = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
    }

    private void Start()
    {
        lives = maxLives;
    }

    private void Update()
    {
        movement.x = Input.GetAxis("Horizontal");

        if (movement.x < 0)
            sr.sprite = leftShip;
        else if (movement.x > 0)
            sr.sprite = rightShip;
        else
            sr.sprite = centerShip;

        if (Input.GetKeyDown(KeyCode.Space))
        {
            Shoot();
        }
    }

    private void FixedUpdate()
    {
        Vector2 nuevaPosicion =
            rb2d.position + movement * speed * Time.fixedDeltaTime;

        nuevaPosicion.x =
            Mathf.Clamp(nuevaPosicion.x, leftLimit, rightLimit);

        rb2d.MovePosition(nuevaPosicion);
    }

    private void Shoot()
    {
        Instantiate(
            playerProjectile,
            transform.position + new Vector3(0, 0.4f, 0),
            Quaternion.identity
        );
    }

    public void TakeDamage()
    {
        lives--;

        if (lives <= 0)
        {
            SceneManager.LoadScene("GameOverSceneMN2");
        }
    }
}