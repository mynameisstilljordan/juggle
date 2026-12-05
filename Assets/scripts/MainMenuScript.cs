using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuScript : MonoBehaviour
{
    [SerializeField] Canvas _configCanvas, _statCanvas;
    [SerializeField] Button _playButton, _configButton, _statsButton, _settingsButton, _themeButton, _backButton, _backButton2, _privacyButton;
    [SerializeField] TMP_Text _titleText, _configTitleText, _statsTitleText, _playButtonText, _configButtonText, _settingsButtonText, _themeButtonText, _backButtonText, _bestScoreText, _gamesPlayedText, _juggledText;
    [SerializeField] ParticleSystem _particles;

    void Start()
    {
        var themes = GameObject.FindGameObjectWithTag("themeHandler").GetComponent<ThemeHandlerScript>();
        Colorize(themes.GetThemeSecondary(PlayerPrefs.GetInt("theme", 0)));

        _configCanvas.enabled = false;
        _statCanvas.enabled = false;
        SetStats();

        _privacyButton.onClick.AddListener(OnPrivacyButtonPressed);
        Monetization.Instance.ShowInterstitialIfDue();
    }

    void Colorize(Color color)
    {
        var main = _particles.main;
        main.startColor = new ParticleSystem.MinMaxGradient(color);

        foreach (Button b in new[] { _playButton, _configButton, _statsButton, _settingsButton, _themeButton, _backButton, _backButton2, _privacyButton })
            b.image.color = color;

        foreach (TMP_Text t in new[] { _titleText, _configTitleText, _statsTitleText, _playButtonText, _configButtonText, _settingsButtonText, _themeButtonText, _backButtonText, _bestScoreText, _gamesPlayedText, _juggledText })
            t.color = color;
    }

    void SetStats()
    {
        _bestScoreText.text = "BEST SCORE:\n" + PlayerPrefs.GetInt("highScore", 0);
        _gamesPlayedText.text = "GAMES PLAYED:\n" + PlayerPrefs.GetInt("gamesPlayed", 0);
        _juggledText.text = "JUGGLES:\n" + PlayerPrefs.GetInt("juggles", 0);
    }

    void OnPrivacyButtonPressed()
    {
        Feedback.Button();
        Monetization.Instance.OpenPrivacy();
    }

    public void OnPlayButtonPressed()
    {
        Feedback.Button();
        SceneManager.LoadScene("ingame");
    }

    public void OnConfigButtonPressed()
    {
        Feedback.Button();
        _configCanvas.enabled = true;
    }

    public void OnStatsButtonPressed()
    {
        Feedback.Button();
        _statCanvas.enabled = true;
    }

    public void OnThemeButtonPressed()
    {
        Feedback.Button();
        SceneManager.LoadScene("themeMenu");
    }

    public void OnOptionsButtonPressed()
    {
        Feedback.Button();
        SceneManager.LoadScene("optionsMenu");
    }

    public void OnBackButtonPressed()
    {
        Feedback.Button();
        _configCanvas.enabled = false;
        _statCanvas.enabled = false;
    }
}
