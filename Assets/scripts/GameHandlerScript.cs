using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameHandlerScript : MonoBehaviour
{
    const int ScorePerExtraBall = 10;
    const float RewardButtonY = -420f;

    [SerializeField] ScorePunch _ballPressed;
    [SerializeField] GameObject _bottomLeftBarrierCorner;
    [SerializeField] GameObject _topRightBarrierCorner;
    [SerializeField] GameObject _ball;
    [SerializeField] TMP_Text _scoreText;
    [SerializeField] TMP_Text _endgameScoreText, _endgameHighscoreText, _gameOverText, _tooltipText;
    [SerializeField] Canvas _endgameCanvas;
    [SerializeField] Button _nextButton;

    ThemeHandlerScript _themes;
    BallScript _balls;
    Camera _camera;
    Color _themeColor;
    Button _rewardButton;
    TMP_Text _rewardLabel;
    bool _hasGameEnded, _rewardClaimed;

    public int _score, _juggles, _totalJuggles;

    void Start()
    {
        _camera = Camera.main;
        _balls = GetComponent<BallScript>();
        _themes = GameObject.FindGameObjectWithTag("themeHandler").GetComponent<ThemeHandlerScript>();
        _themeColor = _themes.GetThemeSecondary(_themes.GetCurrentThemeIndex());
        _totalJuggles = PlayerPrefs.GetInt("juggles", 0);
        _endgameCanvas.enabled = false;

        SetupBoundaries();
        var firstBall = Instantiate(_ball, Vector2.zero, Quaternion.identity);
        firstBall.GetComponent<SpriteRenderer>().color = _themeColor;
        Colorize();
        UpdateGamesPlayed();
    }

    void OnEnable() => Monetization.Changed += RefreshRewardButton;
    void OnDisable() => Monetization.Changed -= RefreshRewardButton;

    void Update()
    {
        if (_hasGameEnded) return;

        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);
            if (touch.phase == TouchPhase.Began) TryJuggle(touch.position);
        }
#if UNITY_EDITOR
        if (Input.GetMouseButtonDown(0)) TryJuggle(Input.mousePosition);
#endif
    }

    void TryJuggle(Vector2 screenPosition)
    {
        Vector2 world = _camera.ScreenToWorldPoint(screenPosition);
        Collider2D hit = Physics2D.OverlapPoint(world);
        if (hit == null || !hit.CompareTag("ball") || !hit.TryGetComponent(out BallBrainScript ball)) return;

        Feedback.Sound("pop");
        Feedback.Haptic();
        _balls.OnBallPressed(ball);
        _juggles++;
    }

    void Colorize()
    {
        _scoreText.color = _themeColor;
        _gameOverText.color = _themeColor;
        _endgameScoreText.color = _themeColor;
        _endgameHighscoreText.color = _themeColor;
        _tooltipText.color = _themeColor;
        _nextButton.image.color = _themeColor;
    }

    void SetupBoundaries()
    {
        _topRightBarrierCorner.transform.position =
            _camera.ScreenToWorldPoint(new Vector3(Screen.width, Screen.height, _camera.nearClipPlane));
        _bottomLeftBarrierCorner.transform.position =
            _camera.ScreenToWorldPoint(new Vector3(0, 0, _camera.nearClipPlane));
    }

    public void GameOver()
    {
        if (_hasGameEnded) return;
        _hasGameEnded = true;

        UpdateHighscore();
        UpdateJuggles();
        PlayerPrefs.SetInt("totalScore", PlayerPrefs.GetInt("totalScore", 0) + _score);
        PlayerPrefs.Save();
        Monetization.Instance.RecordGamePlayed();

        _endgameCanvas.enabled = true;
        _endgameScoreText.text = "SCORE: " + _score;
        _endgameHighscoreText.text = "BEST: " + PlayerPrefs.GetInt("highScore", 0);
        RefreshRewardButton();
    }

    public void UpdateScore(int amount, Vector2 tappedBallPosition, Vector2 force)
    {
        if (_score == 0) _tooltipText.enabled = false;

        _score += amount;
        _scoreText.text = _score.ToString();
        _ballPressed.Play();

        if (_score % ScorePerExtraBall != 0) return;

        GameObject extra = ObjectPool.Instance.GetBall();
        extra.transform.position = tappedBallPosition;
        extra.SetActive(true);
        extra.GetComponent<SpriteRenderer>().color = _themeColor;

        var brain = extra.GetComponent<BallBrainScript>();
        brain.Body.linearVelocity = Vector2.zero;
        brain.Body.AddForce(new Vector2(-force.x, force.y)); // split off the other way
        brain.Pop(_themeColor, flashBody: true);
    }

    public void NextButtonPressed()
    {
        Feedback.Button();
        SceneManager.LoadScene("mainMenu");
    }

    public int GetScore() => _score;

    // ---------------------------------------------------------------- rewarded

    /// <summary>"Watch an ad to double this game's juggles" on the game-over screen.</summary>
    void RefreshRewardButton()
    {
        if (!_hasGameEnded) return;
        bool offer = _score > 0 && !_rewardClaimed && Monetization.Instance.RewardedReady;

        if (_rewardButton == null)
        {
            if (!offer) return;
            CreateRewardButton();
        }

        _rewardButton.gameObject.SetActive(offer || _rewardClaimed);
        _rewardButton.interactable = offer;
        _rewardLabel.text = _rewardClaimed
            ? "JUGGLES DOUBLED!"
            : "WATCH AD\nDOUBLE YOUR " + _score + " JUGGLES";
    }

    void CreateRewardButton()
    {
        // Clone an existing end-screen label so the font, colour and scale match.
        GameObject go = Instantiate(_endgameHighscoreText.gameObject, _endgameHighscoreText.transform.parent);
        go.name = "rewardButton";
        var rect = (RectTransform)go.transform;
        rect.anchoredPosition = new Vector2(0f, RewardButtonY);
        rect.sizeDelta = new Vector2(700f, 140f);

        _rewardLabel = go.GetComponent<TMP_Text>();
        _rewardLabel.textWrappingMode = TextWrappingModes.NoWrap;
        _rewardLabel.alignment = TextAlignmentOptions.Center;
        _rewardLabel.raycastTarget = true;

        _rewardButton = go.AddComponent<Button>();
        _rewardButton.targetGraphic = _rewardLabel;
        _rewardButton.onClick.AddListener(OnRewardButtonPressed);
    }

    void OnRewardButtonPressed()
    {
        Feedback.Button();
        Monetization.Instance.ShowRewarded(() =>
        {
            // Theme unlocks are driven by total juggles, so the reward speeds those up.
            PlayerPrefs.SetInt("totalScore", PlayerPrefs.GetInt("totalScore", 0) + _score);
            PlayerPrefs.SetInt("juggles", PlayerPrefs.GetInt("juggles", 0) + _juggles);
            PlayerPrefs.Save();
            _rewardClaimed = true;
            RefreshRewardButton();
        });
    }

    // ---------------------------------------------------------------- stats

    void UpdateHighscore()
    {
        if (_score > PlayerPrefs.GetInt("highScore", 0)) PlayerPrefs.SetInt("highScore", _score);
    }

    public void UpdateJuggles() => PlayerPrefs.SetInt("juggles", _totalJuggles + _juggles);

    public void UpdateGamesPlayed() => PlayerPrefs.SetInt("gamesPlayed", PlayerPrefs.GetInt("gamesPlayed", 0) + 1);
}
