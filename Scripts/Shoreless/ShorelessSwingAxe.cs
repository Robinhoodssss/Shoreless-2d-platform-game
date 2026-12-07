using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public sealed class ShorelessSwingAxe : MonoBehaviour
{
    public ShorelessGame game;
    public float angle = 35f;
    public float period = 3.4f;

    Rigidbody2D body;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
    }

    void FixedUpdate()
    {
        float swing = Mathf.Sin(Time.fixedTime * (2f * Mathf.PI / period));
        body.MoveRotation(swing * angle);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<ShorelessPlayer>())
            game.Respawn();
    }
}
