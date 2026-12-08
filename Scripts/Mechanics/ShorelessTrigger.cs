// 【机制脚本】ShorelessTrigger —— 通用触发器
// 场景里的“事件贴纸”：挂上它、选一个 Action，玩家踩进来就会通知 Game。

using UnityEngine;

public sealed class ShorelessTrigger : MonoBehaviour
{
    public enum Action { Gate, Flood = 2, FasterFlood, Checkpoint, Finish, CoastCheckpoint, EntranceCheckpoint, RaftHint }

    public ShorelessGame game;
    public Action action;
    public int section;

    // 只认玩家：别的物体触发一律忽略，然后把自己的动作编号交给总控处理。
    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<ShorelessPlayer>())
            game.Touch(action, transform.position, section);
    }
}

// ============================================================
// 作者：许思齐
// ============================================================
