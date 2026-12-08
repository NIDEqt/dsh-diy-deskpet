# DIY Deskpet v0.1.0

First public release of the DIY Deskpet bundle for DeepSeek Harness.

It launches a small Windows desktop pet that can be dragged, clicked, and left to
idle-walk. You can customize its image, persona, interaction lines and click sound,
export/import preset packages, and optionally chat through your own DeepSeek API key.

## Install

1. Open **Plugins** in DSH and open the plugin market (dshmarket).
2. Search for **DIY Deskpet** (or **DIY 桌宠**).
3. Install it, then enable it in **Plugins → Installed**.

The listing comes from the `awesome-dsh-plugin` catalog; no manual index source is needed.

## Requirements

- Windows 10 / 11 (64-bit)
- .NET Framework 4.8
- DSH 44.7.0 or a compatible 44.x version

## Data

Configuration, custom images and presets are stored in:

```
%LOCALAPPDATA%\DIY Deskpet
```

Deleting that folder removes all local data.

## Known issues

- The native executable is currently unsigned, so SmartScreen may warn on first run.
- On slow networks the market's GitHub connectivity check can time out at its
  5-second default. Add this to the profile's `cordis.patch.yml` and restart DSH:

  ```yaml
  - id: plugin-manager
    name: "@deepseek-ai/dsh-plugin-manager"
    config:
      githubConnectionTimeoutMs: 60000
  ```

- Some QQ Pinyin versions may not show the chat input candidate window.

## Source and license

- Repository: https://github.com/NIDEqt/dsh-diy-deskpet
- Native C# source: `native-src/`
- License: MIT

This is an unofficial third-party project, not affiliated with DeepSeek.

## Maintenance

This plugin is a learning project for the DSH plugin publishing flow. It will receive
bug fixes and compatibility updates; no major new features are planned.
