using UnityEngine;

public class BarrierScript : MonoBehaviour
{
    void OnCollisionEnter2D(Collision2D other)
    {
        if (other.transform.CompareTag("ball")) Feedback.Sound("tap");
    }
}
