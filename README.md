# juggle

A fast-paced mobile arcade game where you must juggle an increasing amount of balls.
Tap a ball to keep it in the air; every 10 juggles another ball joins in. Juggles you
bank across games unlock 45 fruit-themed colour schemes.

By [moonvibe](https://moonvibe.io).

## Project

- **Unity** 6000.6.11f1, Android (IL2CPP, ARM64 + ARMv7)
- **Packages:** Google Mobile Ads 11.7 (OpenUPM) with Google's UMP consent form,
  Unity IAP 5.6, TextMesh Pro (uGUI)
- No Asset Store plugins. The scene is empty; `Assets/Game/Scripts` builds everything in code.

| Folder | What's in it |
| --- | --- |
| `Core` | Themes, saved settings, daily streak, sounds, haptics, tweens |
| `Gameplay` | The endless game, balls, particles and screen shake |
| `UI` | Menu, results, theme browser, popups and the widgets they're made of |
| `Services` | Ads + consent + Remove Ads, rating dialog, score card sharing |
| `Editor` | Android manifest entries and dependencies, build checks |

Sounds are generated from scratch by `Tools/make_sfx.py` (Python, numpy, scipy).

## Monetization setup

- AdMob app ID lives in `Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset`;
  ad unit IDs are at the top of `Monetization.cs`. Editor and development builds use
  Google's test ad units, release builds use the real ones.
- Remove Ads is a one-time (non-consumable) Play product with ID `remove_ads`.
- Consent: the GDPR message is configured in AdMob under **Privacy & messaging**.

## License

GPL-3.0, see [LICENSE](LICENSE). The Poppins font is under the SIL Open Font License, see
[Poppins-OFL.txt](Assets/Resources/Fonts/Poppins-OFL.txt).
