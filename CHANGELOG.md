# Changelog

All notable changes to the Roberts Space Industries (Star Citizen) Library plugin for Playnite will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

---

## [1.0.3] - 2026-12-19

### Changed
- Removed the legacy stale HTML stats table (`Version`, `SSD-Größe`, `Letzte Shard`, `Pfad`) from game `Description` and automatically clean it from existing library entries during `OnLibraryUpdated`.
- Removed duplicate `Space Sim` tag (already assigned as a Genre) and automatically deduplicate it on existing entries during `OnLibraryUpdated`.
- Optimized `GetPlayActions` by skipping the recursive directory-size and pilot-log scan (`computeSizeAndPilot: false`) when resolving play actions.
- Updated `build.ps1` to automatically sync freshly built extension files (DLL, `extension.yaml`, `icon.png`, localizations) to `%APPDATA%\Playnite\Extensions\StarCitizenLibrary_d2146b15-4cfc-40cc-93dd-1297e2e0aa49` (with `-NoInstall` opt-out) and clean up stale `Playnite*.dll` / `*.pdb` files.

### Fixed
- Fixed clicking the RSI client icon in Playnite's sidebar doing nothing when `RSI Launcher` is already running by restoring and focusing the existing launcher window.
- Automatically assign the RSI `icon.png` to existing Star Citizen library entries that still have an empty/placeholder icon during `OnLibraryUpdated`.

---

## [1.0.1] - 2026-12-18

### Changed
- Replaced placeholder gamepad `icon.png` with the official 256x256 Roberts Space Industries (RSI) icon for the Playnite library sidebar, client menu, and default game icon.

---

## [1.0.0] - 2026-12-18

### Changed
- Production release 1.0.0 milestone.
- Updated PlayniteSDK dependency to 6.18.0 with `<ExcludeAssets>runtime</ExcludeAssets>` so host SDK assemblies are never copied to the build output.
- Stabilized multi-channel detection and automated launcher process monitoring.
- Synchronized package release with playnite.goover.dev ecosystem.

### Fixed
- Fixed Playnite `"Extension is not packaged properly"` installation error (#1) caused by `Playnite.SDK.dll` being bundled inside CI-generated `.pext` packages.
- Hardened `build.yml`, `release.yml`, and `build.ps1` to strip Playnite host assemblies and debug symbols and verify `.pext` package contents automatically.

---

## [0.1.0] - 2026-10-03

### Added
- **Channel & Installation Discovery**:
  - Zero-configuration detection of Star Citizen installations across all local drives and custom paths.
  - Full support for all release channels: `LIVE`, `PTU`, `EPTU`, `HOTFIX`, and `TECH-PREVIEW`.
  - Automatic SSD footprint calculation and semantic game versioning (e.g. `4.10.0`).
- **Telemetry & Pilot Identity**:
  - Automatic extraction of pilot callsign from local game logs.
  - Active shard, cluster, and environment detection.
- **Process Lifecycle & Launching**:
  - Native `AutomaticPlayController` routing launches via the RSI Launcher and actively monitors `StarCitizen.exe` process lifecycle in `Bin64`.
  - Single clean play action to eliminate redundant selection popups ("Aktion auswählen").
  - Safe metadata inheritance: persists playtime, categories, and custom tags across library updates.
- **UI, Localization & Theme Integration**:
  - Full bilingual support with English (`en_US.xaml`) default and German (`de_DE.xaml`) translations.
  - Explicit `RSI` source badge assignment for seamless integration with modern desktop themes (Penumbra) and plugins (DuplicateHider).
  - Playnite notification center feedback during library scan start, discovery, and completion.
- **CI/CD & Packaging**:
  - GitHub Actions automated build and `.pext` package verification (`build.yml`).
  - Automated release pipeline with SHA-256 checksums and release note generation (`release.yml`).
  - Added repository funding configuration and Ko-fi links (`https://ko-fi.com/goover`).
  - Local packaging script (`build.ps1`).
