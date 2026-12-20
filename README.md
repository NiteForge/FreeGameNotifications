# FreeGameNotificationsNG for Playnite

[![CI Build & Package](https://github.com/gOOvER/playnite-FreeGameNotificationsNG/actions/workflows/build.yml/badge.svg)](https://github.com/gOOvER/playnite-FreeGameNotificationsNG/actions/workflows/build.yml)
[![GitHub Release](https://img.shields.io/github/v/release/gOOvER/playnite-FreeGameNotificationsNG?style=flat-square)](https://github.com/gOOvER/playnite-FreeGameNotificationsNG/releases)
[![Website](https://img.shields.io/badge/playnite.goover.dev-Showcase%20%26%20Downloads-ea8024?style=flat-square&logo=googlechrome&logoColor=white)](https://playnite.goover.dev)
[![Support](https://img.shields.io/badge/Support-donate.goover.dev-ff69b4?style=flat-square&logo=ko-fi&logoColor=white)](https://donate.goover.dev)
[![Discord](https://img.shields.io/badge/Discord-Join%20Community-5865F2?style=flat-square&logo=discord&logoColor=white)](https://dsc.gg/goover)

A modernized Playnite generic plugin that notifies you directly inside Playnite whenever **free-to-keep PC games** are available across **Epic Games Store**, **Steam**, **GOG**, **itch.io**, **Ubisoft Connect**, and **Prime Gaming**.

[Official Showcase & Downloads](https://playnite.goover.dev/) | [GitHub Repository](https://github.com/gOOvER/playnite-FreeGameNotificationsNG) | [Issue Tracker](https://github.com/gOOvER/playnite-FreeGameNotificationsNG/issues) | [Contributors](CONTRIBUTORS.md) | [Discord](https://dsc.gg/goover)

---

## Features

- **Multi-Store Support (Toggleable per Store)**:
  - **Epic Games Store** (official store backend with active promotion window validation — no upcoming/F2P false positives)
  - **Steam (Free-to-Keep)**, **GOG**, **itch.io**, **Ubisoft Connect**, and **Prime Gaming** (via the public GamerPower API — zero API key required)
- **Smart Library Deduplication**: Automatically skips games you already own in Playnite (case-insensitive, normalized against `™`/`®`/`©` and punctuation), with an optional override to notify anyway.
- **Local Notification History**: Remembers already-shown giveaways (`[Store] Title`, capped at 250 entries) with 1-click **Clear History** and **Check Now** buttons in Settings plus a Main Menu shortcut.
- **Security Hardened**: Strict `https://`-only URL validation before opening store pages, shared `HttpClient` with timeouts, and clean timer/cancellation lifecycle.
- **Full English & German Localization** (`en_US` & `de_DE`).
- **Seamless Drop-In Upgrade**: Preserves the original extension GUID (`e053a9fe-117f-40fd-ab46-0e09ac442ca9`) so existing settings and history are retained automatically.

---

## Building from Source

```powershell
.\build.ps1 -Configuration Release
```

---

## Support & Donate

If you enjoy this plugin and want to support my ongoing development, feel free to support me:

[![Support](https://img.shields.io/badge/Support-donate.goover.dev-ff69b4?style=for-the-badge&logo=ko-fi&logoColor=white)](https://donate.goover.dev)
[![Discord](https://img.shields.io/badge/Discord-Join%20Community-5865F2?style=for-the-badge&logo=discord&logoColor=white)](https://dsc.gg/goover)

Direct link: [https://donate.goover.dev](https://donate.goover.dev)
