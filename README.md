# Custom Title Logo

A small MelonLoader mod for **Dragon Quest VIII: Masterpiece Reborn** (PC) that shows a picture of your choice in place of the Dragon Quest VIII logo on the title screen. It comes with the **Masterpiece Reborn logo**.

> **How this is made:** John (cloudhaacker) has the ideas, designs and tests. Claude, an AI by Anthropic, writes the code.

## Install

Requires the Masterpiece Reborn PC port and **MelonLoader 0.5.7** (Open-Beta).

Extract the release zip into the game folder (the one with `DQ8MR.exe`). You should end up with:

```
Mods/CustomTitleLogo-ver1.0.0.dll
Mods/TitleLogo/logo.png
```

Start the game. With [Mod Haacks](https://github.com/cloudhaacker/DQ8MR-Mod-Haacks-Menu): put the zip's contents in a folder inside `ModHaacks` instead and switch it on in the Mods screen.

## Your own picture

Replace `Mods/TitleLogo/logo.png` with any PNG (a transparent background looks best). It is fitted into the original logo's space without stretching and fades in like the original.

Optional `Mods/TitleLogo/logo.txt`:

```
scale = 1.0    # bigger or smaller
x = 0          # move right in pixels (negative = left)
y = 0          # move up in pixels (negative = down)
```

## Compatibility

Don't use together with Title Language Pack: both replace the title logo.

## Uninstall

Delete `Mods/CustomTitleLogo-ver….dll` and the `Mods/TitleLogo` folder.

## How it works

The title screen (`iTitleTopWindow.Init`) puts the logo on an NGUI 2 sprite. The mod hides that sprite and adds a `UITexture` with the picture as its child, drawn with the logo's own atlas shader (the port swaps menu shaders for PC, so a plain `Shader.Find` draws without transparency). Every frame it fits the picture into the logo's box (the title screen sizes the logo only after setting it up) and copies the logo's fade.

## Building

`./build.sh path/to/DQ8MR_Data/Managed path/to/MelonLoader out` (needs `mcs`), then `./package.sh out` for the release zip.

## Credits and license

- Logo artwork (`assets/logo.png`): made by mike9k1 for the Dragon Quest VIII: Masterpiece Reborn team, included with their permission. It is not covered by the MIT license below.
- Code: MIT, see `LICENSE`.
