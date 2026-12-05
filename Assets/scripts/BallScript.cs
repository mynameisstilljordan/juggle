using UnityEngine;

/// <summary>
/// Applies the juggle impulse to a tapped ball (sits on the game handler).
/// </summary>
public class BallScript : MonoBehaviour
{
    const float SideForce = 100f;
    const float UpForce = 200f;

    GameHandlerScript _gameHandler;
    Color _ballColor;

    void Start()
    {
        _gameHandler = GetComponent<GameHandlerScript>();
        var themes = GameObject.FindGameObjectWithTag("themeHandler").GetComponent<ThemeHandlerScript>();
        _ballColor = themes.GetThemeSecondary(themes.GetCurrentThemeIndex());
    }

    public Color BallColor => _ballColor;

    /// <summary>Kicks the ball up and toward the centre of the screen.</summary>
    public void OnBallPressed(BallBrainScript ball)
    {
        Vector2 position = ball.transform.position;
        Vector2 force = new Vector2(position.x > 0 ? -SideForce : SideForce, UpForce);

        _gameHandler.UpdateScore(1, position, force);
        ball.Body.linearVelocity = Vector2.zero;
        ball.Body.AddForce(force);
        ball.Pop(_ballColor);
    }
}
