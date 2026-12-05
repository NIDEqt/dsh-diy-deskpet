# DIY Deskpet native source

This folder contains the C# source of the Windows desktop pet that the DSH
bundle launches. The prebuilt `../bin/DesktopPet.exe` was compiled from this
source (version 1.0.0.0).

## Requirements

- Windows 10 / 11 (64-bit)
- .NET Framework 4.8
- `csc.exe` from the .NET Framework (already present on Windows)

## Build

```powershell
cd native-src
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

Output:

```text
native-src/out/DesktopPet.exe
native-src/out/char.png
```

The build script copies `char.png` from `../bin/char.png` when it exists.
Run `DesktopPet.exe` from `out/`; it creates its config and presets in the
same folder.

## How the DSH plugin uses it

`index.js` copies `bin/DesktopPet.exe` and `bin/char.png` to
`%LOCALAPPDATA%\DIY Deskpet` and launches the executable from there, so the
plugin can be upgraded without overwriting user data.

## License

MIT. See [../LICENSE](../LICENSE).
