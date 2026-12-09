# Changelog

All notable changes to this project are documented here.

## [0.1.1] - 2026-12-09

### Changed

- Added repository metadata so npm links back to the GitHub source.
- Updated README installation and troubleshooting notes.
- Updated the bundled market index to 0.1.1.

### Notes

- No functional changes; this release only fixes package metadata and documentation.

## [0.1.0] - 2026-12-07

### Added

- First public DSH bundle for DIY Deskpet.
- Windows desktop pet that can be dragged, clicked, and left to idle-walk.
- Custom presets: image, persona, interaction lines, click sound, and mirror.
- Per-state images: default, click interaction, and chat/talk.
- Preset export / import packages.
- Optional chat with DeepSeek using the user's own API key.
- Native WinForms source and build script under `native-src/`.
- Listed in the `awesome-dsh-plugin` catalog and available from dshmarket.

### Requirements

- Windows 10 / 11 (64-bit)
- .NET Framework 4.8
- DSH 44.7.0 or a compatible 44.x version

### Known issues

- The native executable is unsigned; SmartScreen may warn on first run.
- The dshmarket GitHub connectivity check has a 5-second default timeout and may
  fail on slow networks. See the README for the
  `githubConnectionTimeoutMs` workaround.
- Some QQ Pinyin versions may not show the chat input candidate window.

### Notes

- Data is stored in `%LOCALAPPDATA%\DIY Deskpet`.
- This is an unofficial third-party project, not affiliated with DeepSeek.
