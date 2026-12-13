# CornerPeek

**English** · [Türkçe](#türkçe)

Peek at any window from the corner of your screen. CornerPeek shows live, always-on-top previews of the windows you pick, and hides each one while you are using that window.

![CornerPeek](docs/screenshot.png)

## Download

Get `CornerPeek.exe` from [Releases](../../releases/latest). No installer, no extra runtime on Windows 10/11. The executable is not code-signed, so Windows SmartScreen may warn on first run ("More info" > "Run anyway"). You can also build it yourself.

## Features

- Auto-show when you leave a window, auto-hide when you return (or always show)
- Several previews at once, stacked without overlapping
- Region select: show only part of a window (chat, health bar, progress bar)
- Click a preview to jump to its window
- Drag, snap to screen edges, resize from any edge or corner, with or without locked aspect ratio
- `Ctrl+Alt+P` adds or removes the foreground window
- English and Turkish interface (follows the Windows language, switchable in the app)

It uses the Windows DWM thumbnail API. It does not inject into, read from, or send input to the source program.

## Usage

Run `CornerPeek.exe`, pick a window from the list and click **Open preview**. To open windows at start, pass parts of their titles:

```
CornerPeek.exe "Notepad" "Calculator"
```

On a preview: drag to move, drag an edge or corner to resize, mouse wheel to zoom, click to go to the window. Hover it for the Go, Crop, Options and close buttons.

Settings are stored in `%APPDATA%\CornerPeek\settings.txt`.

## Build

Run `build.cmd`. It uses the C# compiler that ships with Windows (.NET Framework 4).

## Limitations

- Exclusive fullscreen windows cannot be mirrored; use windowed or borderless mode.
- Minimized windows stop updating.
- Previews are view-only.
- Saved regions are matched by window title, so windows with the same title share one.

---

## Türkçe

Herhangi bir pencereyi ekranın köşesinden izle. CornerPeek seçtiğin pencerelerin canlı görüntüsünü hep üstte duran küçük pencerelerde gösterir; o pencereye geçince küçük pencereyi gizler.

![CornerPeek Türkçe arayüz](docs/screenshot-tr.png)

### İndirme

`CornerPeek.exe`'yi [Releases](../../releases/latest) sayfasından indir. Kurulum ya da ek bir bileşen gerekmez (Windows 10/11). Dosya imzalı olmadığı için Windows ilk açılışta uyarı verebilir ("Ek bilgi" > "Yine de çalıştır").

### Özellikler

- Pencereden çıkınca kendiliğinden açılır, geri dönünce gizlenir (istersen hep görünür)
- Aynı anda birden fazla küçük pencere, üst üste binmeden dizilir
- Bölge seçme: pencerenin yalnızca bir kısmını göster (sohbet, can barı, ilerleme çubuğu)
- Küçük pencereye tıklayınca o pencereye geçilir
- Sürükleme, ekran kenarına yapışma, kenar ve köşelerden boyutlandırma, oranı koruyarak ya da serbest
- `Ctrl+Alt+P` öndeki pencereyi ekler ya da kaldırır
- Türkçe ve İngilizce arayüz (Windows diline göre açılır, uygulamadan değiştirilebilir)

Windows'un pencere önizleme (DWM thumbnail) özelliğini kullanır. Kaynak programa müdahale etmez, belleğini okumaz, tuş göndermez.

### Kullanım

`CornerPeek.exe`'yi aç, listeden pencereyi seç ve **Küçük pencere aç**'a bas. Küçük pencerede: sürükleyerek taşı, kenar ya da köşeden çekerek boyutlandır, fare tekerleğiyle büyüt/küçült, tıklayınca o pencereye geç. Üstüne gelince Git, Bölge, Ayarlar ve kapatma düğmeleri çıkar.

### Sınırlamalar

- Özel tam ekran modundaki pencereler gösterilemez; pencereli ya da kenarlıksız modu kullan.
- Simge durumuna küçültülen pencerelerin görüntüsü donar.
- Küçük pencereler yalnızca izlemek içindir.
- Kaydedilen bölgeler pencere başlığına göre eşleşir; aynı başlıklı pencereler aynı bölgeyi kullanır.

---

## Similar projects / Benzer projeler

[OnTopReplica](https://github.com/LorenzCK/OnTopReplica), [GhostPiP](https://github.com/VibratingCode/GhostPiP), [WindowPeeking](https://github.com/Yun-yyskk/windowpeeking), [EVE-O Preview](https://github.com/EveOPlus/eve-o-preview).

## License / Lisans

[MIT](LICENSE)
