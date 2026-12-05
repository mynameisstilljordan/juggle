using System.Collections;
using UnityEngine;

/// <summary>
/// Lives on every ball. Ends the game when the ball leaves the screen and plays the
/// tap "pop" (scale up, flash white, settle back).
/// </summary>
public class BallBrainScript : MonoBehaviour
{
    const float PopScale = 1.2f;
    const float PopDuration = 0.3f;

    GameHandlerScript _gameHandler;
    SpriteRenderer _body, _flash;
    Vector3 _restScale;
    Coroutine _pop;

    public Rigidbody2D Body { get; private set; }

    void Awake()
    {
        Body = GetComponent<Rigidbody2D>();
        _body = GetComponent<SpriteRenderer>();
        _flash = transform.childCount > 0 ? transform.GetChild(0).GetComponent<SpriteRenderer>() : null;
        _restScale = transform.localScale;
    }

    void Start()
    {
        _gameHandler = GameObject.FindGameObjectWithTag("gameHandler").GetComponent<GameHandlerScript>();
    }

    void OnEnable() => transform.localScale = _restScale;

    void OnBecameInvisible()
    {
        if (!gameObject.activeInHierarchy) return;
        gameObject.SetActive(false);
        _gameHandler.GameOver();
    }

    /// <summary>Scale punch plus a white flash that fades to <paramref name="restColor"/>.</summary>
    public void Pop(Color restColor, bool flashBody = false)
    {
        SpriteRenderer target = flashBody || _flash == null ? _body : _flash;
        if (_pop != null) StopCoroutine(_pop);
        _pop = StartCoroutine(PopRoutine(target, restColor));
    }

    IEnumerator PopRoutine(SpriteRenderer target, Color restColor)
    {
        Vector3 peak = _restScale * PopScale;
        for (float t = 0f; t < PopDuration; t += Time.deltaTime)
        {
            float k = t / PopDuration;
            k = 1f - (1f - k) * (1f - k); // ease out
            transform.localScale = Vector3.LerpUnclamped(peak, _restScale, k);
            target.color = Color.LerpUnclamped(Color.white, restColor, k);
            yield return null;
        }
        transform.localScale = _restScale;
        target.color = restColor;
        _pop = null;
    }
}
