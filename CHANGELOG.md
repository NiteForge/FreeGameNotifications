# Changelog

All notable changes to **FreeGameNotificationsNG** for Playnite will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

---

## [Unreleased]

### Added
- **Multi-Store Free Game Support**: Added **Steam (Free-to-Keep)**, **GOG**, **itch.io**, **Ubisoft Connect**, and **Prime Gaming** via the public GamerPower API alongside the native **Epic Games Store** backend — each store individually toggleable in Settings.
- **Redesigned Settings UI & Manual Controls**: Grouped Settings layout with per-store checkboxes, 1–24h check interval slider, **Check Now** button, **Clear History** button, live status feedback, and a Playnite Main Menu shortcut (`Extensions → FreeGameNotificationsNG → Check for free games now`).
- **German & English Localization**: Added complete `de_DE.xaml` and `en_US.xaml` resource dictionaries.
- **Modern SDK-Style Build & CI/CD**: Migrated to `Microsoft.NET.Sdk` (`net462`, `PlayniteSDK 6.18.0` with `<ExcludeAssets>runtime</ExcludeAssets>`), added `build.ps1`, `build.yml`, and `release.yml`.

### Changed
- Rebranded to **FreeGameNotificationsNG** while preserving the Playnite extension GUID (`e053a9fe-117f-40fd-ab46-0e09ac442ca9`) for seamless settings and history migration.
- Normalized Playnite library title comparison (case-insensitive, ignoring `™`/`®`/`©` and punctuation) and capped notification history to 250 entries.

### Fixed
- **Epic Games API False Positives**: Now validates active `promotions.promotionalOffers` date windows (`startDate <= UtcNow <= endDate`) and `discountPercentage == 0` so upcoming and permanent free-to-play games are no longer misreported.
- **Timer Crash & Resource Leak**: Added thread-safe timer lifecycle handling, null guards, `Dispose()` on shutdown, `CancellationTokenSource`, and `SemaphoreSlim` overlap protection.
- **Resilient Networking**: Replaced per-call `new HttpClient()` with shared `HttpClient` instances (15s timeout, `User-Agent`) and full `try/catch` error handling.

### Security
- Enforced strict `https://` URI validation (`Uri.TryCreate` + `Uri.UriSchemeHttps` + `UseShellExecute = true`) before launching notification URLs via `Process.Start`.
