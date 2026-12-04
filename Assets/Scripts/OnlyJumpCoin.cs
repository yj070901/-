using UnityEngine;

public class OnlyJumpCoin : MonoBehaviour
{
    bool collected;

    void Update()
    {
        transform.Rotate(0, 120f * Time.deltaTime, 0, Space.World);
    }

    void OnTriggerEnter(Collider other)
    {
        if (collected || other.GetComponentInParent<OnlyJumpSkater>() == null) return;
        if (OnlyJumpGame.Instance != null) OnlyJumpGame.Instance.CollectCoin();
        collected = true;
        Destroy(gameObject);
    }
}
