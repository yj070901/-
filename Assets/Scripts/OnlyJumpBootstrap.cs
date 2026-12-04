using UnityEngine;

public static class OnlyJumpBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartGame()
    {
        if (Object.FindAnyObjectByType<OnlyJumpGame>() != null) return;
        var host = new GameObject("롤링점프 | Game");
        host.AddComponent<OnlyJumpGame>();
    }
}

