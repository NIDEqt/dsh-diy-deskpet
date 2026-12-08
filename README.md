# DIY Deskpet for DeepSeek Harness

A Windows desktop pet bundle for [DeepSeek Harness](https://github.com/deepseek-ai). It launches a small, customizable pet that can walk on your desktop, react to clicks, and chat through your own DeepSeek API key.

![screenshot](./screenshot.png)

## Features

- Drag, click interactions, idle walking and edge clamping
- Customizable preset images, persona, interaction lines and click sounds
- Export / import preset packages
- Optional chat with DeepSeek using your own API key
- Desktop-only native window; no web page integration required

## Requirements

- Windows 10 / 11 (64-bit)
- .NET Framework 4.8
- DSH 44.7.0 or a compatible 44.x version

## Install

1. Open **Plugins** in DSH and open the plugin market (dshmarket).
2. Search for **DIY Deskpet** (or **DIY 桌宠**).
3. Install it, then enable **DIY Deskpet** in **Plugins → Installed**.

The listing is maintained in the `awesome-dsh-plugin` catalog, so no manual index source is needed.

### If installation times out

The plugin market checks GitHub before installing and gives up after 5 seconds by default.
On a slow network, add this to your profile's `cordis.patch.yml` and restart DSH:

```yaml
- id: plugin-manager
  name: "@deepseek-ai/dsh-plugin-manager"
  config:
    githubConnectionTimeoutMs: 60000
```

Alternatively, configure a proxy for Git and retry.

## How it works

When the bundle is enabled, the plugin:

1. Copies `DesktopPet.exe` and the default `char.png` to
   `%LOCALAPPDATA%\DIY Deskpet`.
2. Starts the pet from that folder.
3. Stops the process when the bundle is disabled.

Your configuration, custom images and presets live in `%LOCALAPPDATA%\DIY Deskpet`,
so installing a new version of the bundle does not overwrite them.

Disable the bundle in the Plugin Manager to close the pet. If the pet is closed
manually, re-enable the bundle to start it again.

## Known issues

- Windows-only; macOS and Linux are not supported.
- The native executable is currently unsigned, so SmartScreen may warn on first run.
- The market's GitHub connectivity check can time out on slow networks; see the
  timeout workaround above.
- Some QQ Pinyin versions may not show the chat input candidate window; Microsoft
  Pinyin and Sogou Pinyin are recommended.

## Data and uninstall

Disabling or uninstalling the bundle stops the pet. To remove all local data,
delete:

```
%LOCALAPPDATA%\DIY Deskpet
```

This folder contains `pet-config.json` (including your API key, if configured)
and any custom presets or images.

## Source and build

The native WinForms source is in
[`native-src/`](https://github.com/NIDEqt/dsh-diy-deskpet/tree/main/native-src).
Build it with:

```powershell
cd native-src
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

The bundle itself is plain ESM; `index.js` starts and stops the native executable.

## Privacy

- The plugin itself does not collect analytics and does not send data to the author.
- Chat messages are sent to `https://api.deepseek.com` only when you enable chat
  and configure your own API key.
- Your API key, persona, presets and images stay in `%LOCALAPPDATA%\DIY Deskpet`.

## License

MIT. See [LICENSE](./LICENSE).

This is an unofficial third-party project. It is not affiliated with DeepSeek.
