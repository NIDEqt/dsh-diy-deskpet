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

1. Open **Plugins → Discover** in DSH.
2. Choose **Add index source** and enter the index URL:

   ```
   https://cdn.jsdelivr.net/npm/dsh-diy-deskpet@0.1.0/market-index.json
   ```

3. Install **DIY Deskpet** from the index.
4. Enable the bundle in **Plugins → Installed**.

> The current DSH build has no official plugin index, so the index source has to be added manually.
> If the jsDelivr URL redirects, use the unpkg mirror:
> `https://unpkg.com/dsh-diy-deskpet@0.1.0/market-index.json`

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

## Privacy

- The plugin itself does not collect analytics and does not send data to the author.
- Chat messages are sent to `https://api.deepseek.com` only when you enable chat
  and configure your own API key.
- Your API key, persona, presets and images stay in `%LOCALAPPDATA%\DIY Deskpet`.
- Windows-only native executable; its source is the same DIY Deskpet application
  used outside DSH.

## Uninstall / cleanup

Disabling or uninstalling the bundle stops the pet. To remove all local data,
delete:

```
%LOCALAPPDATA%\DIY Deskpet
```

## License

MIT. See [LICENSE](./LICENSE).

This is an unofficial third-party project. It is not affiliated with DeepSeek.
