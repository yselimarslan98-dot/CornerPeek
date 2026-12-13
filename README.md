# CornerPeek

Peek at any window from the corner of your screen. CornerPeek shows live, always-on-top thumbnails of the windows you pick, and hides each one while you are using that window.

*Herhangi bir pencereyi ekranın köşesinden izle. Arayüz şu an Türkçe.*

![CornerPeek](docs/screenshot.png)

## Download

Get `CornerPeek.exe` from [Releases](../../releases/latest). The executable is not code-signed, so Windows SmartScreen may warn on first run ("More info" > "Run anyway"). You can also build it yourself.

## Features

- Auto-show when you leave a window, auto-hide when you return (or always show)
- Several previews at once, stacked without overlapping
- Region select: show only part of a window (chat, health bar, progress bar)
- Click a preview to jump to its window
- Drag, snap to screen edges, resize from any edge or corner, with or without locked aspect ratio
- `Ctrl+Alt+P` adds or removes the foreground window
- Single small executable, no installer, no extra runtime on Windows 10/11

It uses the Windows DWM thumbnail API. It does not inject into, read from, or send input to the source program.

## Build

Run `build.cmd`. It uses the C# compiler that ships with Windows (.NET Framework 4).

## Usage

Run `CornerPeek.exe`, pick a window from the list and open it. To open windows at start, pass parts of their titles:

```
CornerPeek.exe "Notepad" "Calculator"
```

Settings are stored in `%APPDATA%\CornerPeek\settings.txt`.

## Limitations

- Exclusive fullscreen windows cannot be mirrored; use windowed or borderless mode.
- Minimized windows stop updating.
- Previews are view-only.
- Saved regions are matched by window title, so windows with the same title share one.

## Similar projects

[OnTopReplica](https://github.com/LorenzCK/OnTopReplica), [GhostPiP](https://github.com/VibratingCode/GhostPiP), [WindowPeeking](https://github.com/Yun-yyskk/windowpeeking), [EVE-O Preview](https://github.com/EveOPlus/eve-o-preview).

## License

[MIT](LICENSE)
