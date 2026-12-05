using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class OptionsScript : MonoBehaviour
{
    const float RemoveAdsButtonY = -640f;

    [SerializeField] TMP_Text _title, _touchTitle, _soundTitle, _touchOff, _touchOn, _soundOff, _soundOn;
    [SerializeField] Sprite[] _toggleButtons; // [0] = off, [1] = on
    [SerializeField] Button _vibrationButton, _soundButton, _backButton;

    Color _color;
    Button _removeAdsButton;
    TMP_Text _removeAdsLabel;

    void Awake()
    {
        var themes = GameObject.FindGameObjectWithTag("themeHandler").GetComponent<ThemeHandlerScript>();
        _color = themes.GetThemeSecondary(themes.GetCurrentThemeIndex());
        Colorize();
    }

    void Start()
    {
        ShowToggle(_vibrationButton, Feedback.HapticsEnabled);
        ShowToggle(_soundButton, Feedback.SoundEnabled);
        CreateRemoveAdsButton();
        RefreshRemoveAds();
    }

    void OnEnable() => Monetization.Changed += RefreshRemoveAds;
    void OnDisable() => Monetization.Changed -= RefreshRemoveAds;

    void Colorize()
    {
        foreach (TMP_Text t in new[] { _title, _touchTitle, _touchOff, _touchOn, _soundTitle, _soundOff, _soundOn })
            t.color = _color;
        foreach (Button b in new[] { _vibrationButton, _soundButton, _backButton })
            b.image.color = _color;
    }

    void ShowToggle(Button button, bool on) => button.image.sprite = _toggleButtons[on ? 1 : 0];

    public void VibrationToggleButtonPressed()
    {
        Feedback.HapticsEnabled = !Feedback.HapticsEnabled;
        ShowToggle(_vibrationButton, Feedback.HapticsEnabled);
        Feedback.Button();
    }

    public void SFXToggleButtonPressed()
    {
        Feedback.SoundEnabled = !Feedback.SoundEnabled;
        ShowToggle(_soundButton, Feedback.SoundEnabled);
        Feedback.Button();
    }

    public void OnMoreOptionsButtonPressed() => Feedback.Button();

    public void OnBackButtonPressed()
    {
        Feedback.Button();
        SceneManager.LoadScene("mainMenu");
    }

    // ---------------------------------------------------------------- remove ads

    void CreateRemoveAdsButton()
    {
        // Clone a section header so the font and size match, minus its toggle children.
        GameObject go = Instantiate(_soundTitle.gameObject, _soundTitle.transform.parent);
        go.name = "removeAdsButton";
        for (int i = go.transform.childCount - 1; i >= 0; i--) Destroy(go.transform.GetChild(i).gameObject);

        var rect = (RectTransform)go.transform;
        rect.anchoredPosition = new Vector2(0f, RemoveAdsButtonY);
        rect.sizeDelta = new Vector2(700f, 100f);

        _removeAdsLabel = go.GetComponent<TMP_Text>();
        _removeAdsLabel.textWrappingMode = TextWrappingModes.NoWrap;
        _removeAdsLabel.raycastTarget = true;
        _removeAdsLabel.color = _color;

        _removeAdsButton = go.AddComponent<Button>();
        _removeAdsButton.targetGraphic = _removeAdsLabel;
        _removeAdsButton.onClick.AddListener(() =>
        {
            Feedback.Button();
            Monetization.Instance.BuyRemoveAds();
        });
    }

    void RefreshRemoveAds()
    {
        if (_removeAdsButton == null) return;
        Monetization m = Monetization.Instance;

        if (m.AdsRemoved)
        {
            _removeAdsLabel.text = "ADS REMOVED";
            _removeAdsButton.interactable = false;
            _removeAdsButton.gameObject.SetActive(true);
        }
        else if (m.CanBuyRemoveAds)
        {
            string price = m.RemoveAdsPrice;
            _removeAdsLabel.text = string.IsNullOrEmpty(price) ? "REMOVE ADS" : "REMOVE ADS - " + price;
            _removeAdsButton.interactable = true;
            _removeAdsButton.gameObject.SetActive(true);
        }
        else
        {
            _removeAdsButton.gameObject.SetActive(false); // store not reachable yet
        }
    }
}
