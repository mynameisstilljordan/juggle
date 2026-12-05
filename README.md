# juggle

A fast-paced mobile arcade game where you must juggle an increasing amount of balls.
Tap a ball to keep it in the air; every 10 juggles another ball joins in. Juggles you
bank across games unlock 45 fruit-themed colour schemes.

By [moonvibe](https://moonvibe.io).

## Project

- **Unity** 6000.6.11f1, Android (IL2CPP, ARM64 + ARMv7)
- **Packages:** Google Mobile Ads 11.7 (OpenUPM) with Google's UMP consent form,
  Unity IAP 5.6, TextMesh Pro (uGUI)
- No third-party Asset Store plugins; everything else is in `Assets/scripts`.

| Script | What it does |
| --- | --- |
| `GameHandlerScript` | Input, scoring, extra balls, game over, rewarded "double juggles" button |
| `BallScript` / `BallBrainScript` | Juggle impulse; per-ball pop/flash; game over when a ball leaves the screen |
| `Monetization` | Consent (UMP), interstitial every 2 games, rewarded ads, Remove Ads purchase |
| `Feedback` | Shared sound + Android haptic tick, with cached settings |
| `ThemeHandlerScript` / `ThemeMenuScript` | Theme colours, unlock thresholds, theme picker |
| `TextBounce` / `ScorePunch` | Small TMP text bounce and score punch effects |

## Monetization setup

- AdMob app ID lives in `Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset`;
  ad unit IDs are at the top of `Monetization.cs`. Editor and development builds use
  Google's test ad units.
- Remove Ads is a one-time (non-consumable) Play product with ID `remove_ads`.
- Consent: the GDPR message is configured in AdMob under **Privacy & messaging**.

## License

GPL-3.0, see [LICENSE](LICENSE).
