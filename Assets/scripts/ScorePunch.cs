using System.Collections;
using UnityEngine;

/// <summary>
/// Quick scale "punch" on a transform, used on the score text each juggle.
/// </summary>
public class ScorePunch : MonoBehaviour
{
    [SerializeField] Transform target;
    [SerializeField] float peakScale = 1.35f;
    [SerializeField] float duration = 0.2f;

    Vector3 _restScale;
    Coroutine _running;

    void Awake()
    {
        if (target == null) target = transform;
        _restScale = target.localScale;
    }

    public void Play()
    {
        if (_running != null) StopCoroutine(_running);
        _running = StartCoroutine(Punch());
    }

    IEnumerator Punch()
    {
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.Sin(t / duration * Mathf.PI);
            target.localScale = _restScale * Mathf.LerpUnclamped(1f, peakScale, k);
            yield return null;
        }
        target.localScale = _restScale;
        _running = null;
    }
}
