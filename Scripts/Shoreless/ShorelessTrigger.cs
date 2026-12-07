using UnityEngine;

public sealed class ShorelessTrigger : MonoBehaviour
{
    public enum Action { Gate, Flood = 2, FasterFlood, Checkpoint, Finish, CoastCheckpoint, EntranceCheckpoint }

    public ShorelessGame game;
    public Action action;
    public int section;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<ShorelessPlayer>())
            game.Touch(action, transform.position, section);
    }
}
