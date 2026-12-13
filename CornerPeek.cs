// CornerPeek: secilen pencerelerin canli goruntusunu (DWM thumbnail) kucuk pencerelerde gosterir.
// Kaynak programa dokunmaz; sadece Windows'un pencere onizlemesini kullanir.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

static class Native
{
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    public struct ThumbProps
    {
        public int Flags;
        public RECT Dest, Source;
        public byte Opacity;
        public bool Visible;
        public bool ClientOnly;
    }

    [DllImport("dwmapi.dll")] public static extern int DwmRegisterThumbnail(IntPtr dest, IntPtr src, out IntPtr thumb);
    [DllImport("dwmapi.dll")] public static extern int DwmUnregisterThumbnail(IntPtr thumb);
    [DllImport("dwmapi.dll")] public static extern int DwmUpdateThumbnailProperties(IntPtr thumb, ref ThumbProps p);
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int attr, out int value, int size);
    [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int value, int size);
    [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h, int id, int mod, int vk);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr h, ref Point p);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] public static extern IntPtr ChildWindowFromPointEx(IntPtr h, Point p, uint flags);
    [DllImport("user32.dll")] public static extern int MapWindowPoints(IntPtr from, IntPtr to, ref Point p, int count);

    // Istemci noktasindaki en icteki gorunur alt pencereyi bulur; p o pencerenin koordinatlarina cevrilir.
    public static IntPtr Deepest(IntPtr top, ref Point p)
    {
        IntPtr cur = top;
        for (int depth = 0; depth < 32; depth++)
        {
            IntPtr child = ChildWindowFromPointEx(cur, p, 0x1 | 0x4); // SKIPINVISIBLE, SKIPTRANSPARENT
            if (child == IntPtr.Zero || child == cur) break;
            MapWindowPoints(cur, child, ref p, 1);
            cur = child;
        }
        return cur;
    }

    public static IntPtr Pack(int x, int y) { return (IntPtr)((y << 16) | (x & 0xFFFF)); }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, StringBuilder s, int max);
    [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int index);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    public delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc cb, IntPtr l);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern IntPtr SendMessageTimeout(IntPtr h, int msg, IntPtr w, IntPtr l, int flags, int timeout, out IntPtr result);
    [DllImport("user32.dll", EntryPoint = "GetClassLongPtrW")] public static extern IntPtr GetClassLongPtr(IntPtr h, int index);
    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] public static extern int SetWindowTheme(IntPtr h, string app, string ids);

    public static readonly RectangleF Whole = new RectangleF(0, 0, 1, 1);

    public static Bitmap WindowIcon(IntPtr h)
    {
        IntPtr icon;
        SendMessageTimeout(h, 0x7F, (IntPtr)2, IntPtr.Zero, 2, 100, out icon);
        if (icon == IntPtr.Zero) icon = GetClassLongPtr(h, -34);
        if (icon == IntPtr.Zero) return null;
        try { using (var i = Icon.FromHandle(icon)) return i.ToBitmap(); }
        catch (ArgumentException) { return null; }
    }

    // Kaynak pencerenin secili bolgesini hedef dikdortgene cizer.
    // fill=false: orani koruyup sigdirir. fill=true: dikdortgeni doldurur, tasan kismi ortadan kirpar.
    public static void Draw(IntPtr thumb, IntPtr source, Rectangle box, RectangleF region, bool fill)
    {
        Rectangle d, s;
        Draw(thumb, source, box, region, fill, out d, out s);
    }

    // shownDest: cizilen alan (hedef formda), shownSrc: gosterilen kaynak alani (kaynak istemci pikselleri).
    public static void Draw(IntPtr thumb, IntPtr source, Rectangle box, RectangleF region, bool fill,
        out Rectangle shownDest, out Rectangle shownSrc)
    {
        shownDest = shownSrc = Rectangle.Empty;
        if (thumb == IntPtr.Zero) return;
        var p = new ThumbProps();
        p.Flags = 0x1 | 0x4 | 0x8 | 0x10;
        p.Opacity = 255;
        p.Visible = true;
        p.ClientOnly = true;
        Rectangle dest = box;
        RECT c;
        if (!IsIconic(source) && GetClientRect(source, out c) && c.Right > 0 && c.Bottom > 0)
        {
            var src = new Rectangle((int)(region.X * c.Right), (int)(region.Y * c.Bottom),
                Math.Max(1, (int)(region.Width * c.Right)), Math.Max(1, (int)(region.Height * c.Bottom)));
            if (fill)
            {
                double t = (double)box.Width / Math.Max(1, box.Height);
                int w = src.Width, h = src.Height;
                if (t > (double)w / h) h = (int)(w / t);
                else w = (int)(h * t);
                src = new Rectangle(src.X + (src.Width - w) / 2, src.Y + (src.Height - h) / 2, w, h);
            }
            else dest = Fit(box, (double)src.Width / src.Height);
            p.Flags |= 0x2;
            p.Source = new RECT { Left = src.Left, Top = src.Top, Right = src.Right, Bottom = src.Bottom };
            shownSrc = src;
            shownDest = dest;
        }
        p.Dest = new RECT { Left = dest.Left, Top = dest.Top, Right = dest.Right, Bottom = dest.Bottom };
        DwmUpdateThumbnailProperties(thumb, ref p);
    }

    static Rectangle Fit(Rectangle box, double aspect)
    {
        int w = box.Width, h = (int)(w / aspect);
        if (h > box.Height) { h = box.Height; w = (int)(h * aspect); }
        return new Rectangle(box.X + (box.Width - w) / 2, box.Y + (box.Height - h) / 2, w, h);
    }

    public static double Aspect(IntPtr h, RectangleF region, double fallback)
    {
        RECT r;
        if (h != IntPtr.Zero && !IsIconic(h) && GetClientRect(h, out r) && r.Right > 0 && r.Bottom > 0)
            return (double)r.Right * region.Width / ((double)r.Bottom * region.Height);
        return fallback;
    }

    public static string Title(IntPtr h)
    {
        var s = new StringBuilder(256);
        GetWindowText(h, s, s.Capacity);
        return s.ToString();
    }

    // Gorev cubugunda gorunebilecek, basligi olan pencereler (kendi pencerelerimiz haric).
    public static List<IntPtr> Windows()
    {
        var found = new List<IntPtr>();
        uint own = (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
        EnumWindows(delegate(IntPtr h, IntPtr l)
        {
            uint pid;
            GetWindowThreadProcessId(h, out pid);
            int cloaked;
            DwmGetWindowAttribute(h, 14, out cloaked, 4);
            string title = Title(h);
            if (pid != own && IsWindowVisible(h) && cloaked == 0 && title.Length > 0 && title != "Program Manager"
                && (GetWindowLong(h, -20) & 0x80) == 0)
                found.Add(h);
            return true;
        }, IntPtr.Zero);
        return found;
    }
}

static class L
{
    public static bool En;
    public static string T(string tr, string en) { return En ? en : tr; }
}

static class Ui
{
    public static readonly Color Back = Color.FromArgb(22, 22, 27);
    public static readonly Color Card = Color.FromArgb(34, 34, 42);
    public static readonly Color Hover = Color.FromArgb(48, 48, 60);
    public static readonly Color Accent = Color.FromArgb(124, 92, 255);
    public static readonly Color Fore = Color.FromArgb(238, 238, 244);
    public static readonly Color Dim = Color.FromArgb(148, 148, 164);
    public static float Scale = 1f;

    public static int S(int v) { return (int)(v * Scale); }

    public static Button Button(string text, int x, int y, int w, int h, EventHandler click)
    {
        var b = new Button();
        b.Text = text;
        b.SetBounds(S(x), S(y), S(w), S(h));
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderSize = 0;
        b.FlatAppearance.MouseOverBackColor = Hover;
        b.BackColor = Card;
        b.ForeColor = Fore;
        b.Cursor = Cursors.Hand;
        b.TabStop = false;
        b.Click += click;
        return b;
    }

    public static void Paint(Button b, bool on)
    {
        b.BackColor = on ? Accent : Card;
        b.FlatAppearance.MouseOverBackColor = on ? Accent : Hover;
    }

    public static void DarkTitle(IntPtr h)
    {
        int on = 1;
        Native.DwmSetWindowAttribute(h, 20, ref on, 4);
    }
}

class Slider : Control
{
    public int Min, Max;
    int value;
    public event EventHandler Changed;

    public Slider(int min, int max)
    {
        Min = min; Max = max; value = min;
        DoubleBuffered = true;
        ResizeRedraw = true;
        Cursor = Cursors.Hand;
    }

    public int Value
    {
        get { return value; }
        set { this.value = Math.Max(Min, Math.Min(Max, value)); Invalidate(); }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Ui.Back);
        int r = Ui.S(8), y = Height / 2;
        float x = r + (Width - 2 * r) * (float)(value - Min) / (Max - Min);
        using (var bg = new Pen(Ui.Card, Ui.S(5))) g.DrawLine(bg, r, y, Width - r, y);
        using (var fg = new Pen(Ui.Accent, Ui.S(5))) g.DrawLine(fg, r, y, x, y);
        using (var b = new SolidBrush(Ui.Fore)) g.FillEllipse(b, x - r, y - r, 2 * r, 2 * r);
    }

    void Set(int mouseX)
    {
        int r = Ui.S(8);
        Value = Min + (int)Math.Round((Max - Min) * (double)(mouseX - r) / Math.Max(1, Width - 2 * r));
        if (Changed != null) Changed(this, EventArgs.Empty);
    }

    protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) Set(e.X); }
    protected override void OnMouseMove(MouseEventArgs e) { if (e.Button == MouseButtons.Left) Set(e.X); }
}

class Settings
{
    public int Width = 480, Height = 272, Corner = 3, Opacity = 100;
    public bool Always, Lock = true, Interact;
    public string LastTitle = "", Lang = "";
    // Pencere basligina gore hatirlanan bolgeler.
    public readonly Dictionary<string, RectangleF> Regions = new Dictionary<string, RectangleF>();

    static string FilePath
    {
        get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CornerPeek", "settings.txt"); }
    }

    public static Settings Load()
    {
        var s = new Settings();
        string[] lines;
        try { lines = File.ReadAllLines(FilePath); }
        catch (IOException) { return s; }
        catch (UnauthorizedAccessException) { return s; }
        foreach (var line in lines)
        {
            int eq = line.IndexOf('=');
            if (eq < 1) continue;
            string key = line.Substring(0, eq), v = line.Substring(eq + 1);
            int n;
            int.TryParse(v, out n);
            if (key == "width") s.Width = Math.Max(240, Math.Min(1600, n));
            else if (key == "height") s.Height = Math.Max(135, Math.Min(1200, n));
            else if (key == "corner") s.Corner = n & 3;
            else if (key == "opacity") s.Opacity = Math.Max(30, Math.Min(100, n));
            else if (key == "always") s.Always = n == 1;
            else if (key == "lock") s.Lock = n == 1;
            else if (key == "last") s.LastTitle = v;
            else if (key == "lang") s.Lang = v;
            else if (key == "interact") s.Interact = n == 1;
            else if (key == "region")
            {
                var p = v.Split(new[] { ';' }, 5);
                float x, y, w, h;
                if (p.Length == 5 && Number(p[0], out x) && Number(p[1], out y) && Number(p[2], out w) && Number(p[3], out h)
                    && x >= 0 && y >= 0 && w > 0 && h > 0 && x + w <= 1.001f && y + h <= 1.001f)
                    s.Regions[p[4]] = new RectangleF(x, y, w, h);
            }
        }
        return s;
    }

    static bool Number(string s, out float f)
    {
        return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out f);
    }

    public void Save()
    {
        var c = CultureInfo.InvariantCulture;
        var lines = new List<string>
        {
            "width=" + Width, "height=" + Height, "corner=" + Corner, "opacity=" + Opacity,
            "always=" + (Always ? 1 : 0), "lock=" + (Lock ? 1 : 0), "last=" + LastTitle, "lang=" + Lang, "interact=" + (Interact ? 1 : 0)
        };
        foreach (var r in Regions)
            lines.Add(string.Format(c, "region={0};{1};{2};{3};{4}", r.Value.X, r.Value.Y, r.Value.Width, r.Value.Height, r.Key));
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            File.WriteAllLines(FilePath, lines.ToArray());
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}

// Kaynak pencerenin uzerine acilan yari saydam secim katmani.
class RegionPicker : Form
{
    Point from, to;
    bool selecting;
    public RectangleF Picked = Native.Whole;

    RegionPicker(Rectangle bounds)
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        Bounds = bounds;
        BackColor = Color.Black;
        Opacity = 0.45;
        Cursor = Cursors.Cross;
        KeyPreview = true;
        DoubleBuffered = true;
        Text = "CornerPeek region";
    }

    // Vazgecilirse false. Surukleme yapmadan tiklanirsa tum pencere secilir.
    public static bool Pick(IntPtr source, out RectangleF region)
    {
        region = Native.Whole;
        if (Native.IsIconic(source)) Native.ShowWindow(source, 9);
        Native.SetForegroundWindow(source);
        Native.RECT c;
        var origin = Point.Empty;
        if (!Native.GetClientRect(source, out c) || !Native.ClientToScreen(source, ref origin) || c.Right < 1) return false;
        using (var picker = new RegionPicker(new Rectangle(origin.X, origin.Y, c.Right, c.Bottom)))
        {
            if (picker.ShowDialog() != DialogResult.OK) return false;
            region = picker.Picked;
        }
        Native.SetForegroundWindow(source);
        return true;
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Activate();
    }

    Rectangle Selection
    {
        get
        {
            var r = Rectangle.FromLTRB(Math.Min(from.X, to.X), Math.Min(from.Y, to.Y), Math.Max(from.X, to.X), Math.Max(from.Y, to.Y));
            r.Intersect(ClientRectangle);
            return r;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        TextRenderer.DrawText(e.Graphics, L.T("Göstermek istediğin alanı sürükle  ·  Tek tık: tüm pencere  ·  Esc: vazgeç", "Drag the area to show  ·  Click: whole window  ·  Esc: cancel"),
            new Font("Segoe UI", 12f), new Rectangle(0, Ui.S(12), Width, Ui.S(30)), Color.White, TextFormatFlags.HorizontalCenter);
        if (!selecting) return;
        using (var b = new SolidBrush(Ui.Accent)) e.Graphics.FillRectangle(b, Selection);
        using (var p = new Pen(Color.White, Ui.S(2))) e.Graphics.DrawRectangle(p, Selection);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape) DialogResult = DialogResult.Cancel;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right) { DialogResult = DialogResult.Cancel; return; }
        from = to = e.Location;
        selecting = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (!selecting) return;
        to = e.Location;
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (!selecting || e.Button != MouseButtons.Left) return;
        to = e.Location;
        var r = Selection;
        if (r.Width >= 20 && r.Height >= 20)
            Picked = new RectangleF((float)r.X / Width, (float)r.Y / Height, (float)r.Width / Width, (float)r.Height / Height);
        DialogResult = DialogResult.OK;
    }
}

// Kucuk pencere. Ustune gelince dugme cubugu cikar.
class PipWindow : Form
{
    public readonly IntPtr Source;
    public readonly string Title;
    public int PipWidth, PipHeight;
    public bool Lock;
    public RectangleF Crop = Native.Whole;
    public Rectangle Picture; // cubuk haric ekran dikdortgeni
    public bool Placed;

    public bool Covers(Rectangle r) { return Placed && Picture.IntersectsWith(r); }

    readonly MainWindow main;
    readonly Panel bar = new Panel();
    readonly Button go, crop, gear;
    IntPtr thumb = IntPtr.Zero;
    Point dragOffset, grabbed;
    Rectangle grabbedPicture;
    Rectangle shownDest, shownSrc;
    IntPtr target = IntPtr.Zero; // basili tusun gittigi alt pencere
    int edges;
    bool dragging, resizing, moved, barShown;

    public PipWindow(MainWindow owner, IntPtr source)
    {
        main = owner;
        Source = source;
        Title = Native.Title(source);
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        BackColor = Ui.Accent;
        Text = "CornerPeek preview";

        bar.BackColor = Ui.Back;
        bar.Visible = false;
        go = Ui.Button("", 2, 2, 58, 26, delegate { GoToSource(); });
        crop = Ui.Button("", 62, 2, 56, 26, delegate { main.PickRegion(this); });
        gear = Ui.Button("", 120, 2, 64, 26, delegate { main.Reveal(); });
        var close = Ui.Button("✕", 186, 2, 30, 26, delegate { main.Remove(this); });
        bar.Controls.AddRange(new Control[] { go, crop, gear, close });
        ApplyTexts();
        Controls.Add(bar);
        // Tiklama iletilirken pencere ust cubuktan tasinir.
        bar.MouseDown += delegate(object o, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            StartDrag(new Point(e.X + bar.Left, e.Y + bar.Top));
        };
        bar.MouseMove += delegate { if (dragging) DragTo(Cursor.Position); };
        bar.MouseUp += delegate { dragging = false; };
        bar.Cursor = Cursors.SizeAll;
    }

    public void ApplyTexts()
    {
        go.Text = L.T("↩ Git", "↩ Go");
        crop.Text = L.T("Bölge", "Crop");
        gear.Text = L.T("Ayarlar", "Options");
    }

    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x08000000 | 0x00000080 | 0x00000008; // NOACTIVATE, TOOLWINDOW, TOPMOST
            return cp;
        }
    }

    public bool Register()
    {
        if (Native.DwmRegisterThumbnail(Handle, Source, out thumb) == 0) return true;
        thumb = IntPtr.Zero;
        return false;
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        if (thumb != IntPtr.Zero) Native.DwmUnregisterThumbnail(thumb);
        thumb = IntPtr.Zero;
        base.OnFormClosed(e);
    }

    int BorderSize { get { return Ui.S(2); } }
    int Grip { get { return Ui.S(9); } }

    public double Ratio { get { return Native.Aspect(Source, Crop, 16.0 / 9.0); } }

    // Ayarlara gore olmasi gereken boyut.
    public Size Wanted()
    {
        int b = BorderSize, w = Ui.S(PipWidth);
        int h = Lock ? (int)((w - 2 * b) / Ratio) + 2 * b : Ui.S(PipHeight);
        // Dar ve uzun bolgeler ekrana sigmali.
        int max = Screen.FromHandle(Source).WorkingArea.Height;
        if (Lock && h > max) { h = max; w = (int)((h - 2 * b) * Ratio) + 2 * b; }
        return new Size(w, h);
    }

    public void Arrange()
    {
        int b = BorderSize, barH = barShown ? Ui.S(36) : 0;
        if (!resizing)
        {
            var size = Wanted();
            if (!Placed) main.Place(this, size);
            else
            {
                // Boyut degisince secili kose yerinde kalsin.
                if ((main.Config.Corner & 1) == 1) Picture.X += Picture.Width - size.Width;
                if ((main.Config.Corner & 2) == 2) Picture.Y += Picture.Height - size.Height;
                Picture.Size = size;
            }
        }
        var bounds = new Rectangle(Picture.X, Picture.Y - barH, Picture.Width, Picture.Height + barH);
        if (Bounds != bounds) Bounds = bounds;
        int g = Grip;
        bar.SetBounds(g, g, Picture.Width - 2 * g, Math.Max(0, barH - g));
        bar.Visible = barShown;
        double op = main.Config.Opacity / 100.0;
        if (Math.Abs(Opacity - op) > 0.001) Opacity = op;
        Native.Draw(thumb, Source, new Rectangle(b, barH + b, Picture.Width - 2 * b, Picture.Height - 2 * b), Crop, !Lock,
            out shownDest, out shownSrc);
    }

    public void Tick(bool show)
    {
        // Bazi programlar tiklaninca kendini one alir; fare ustundeyken kucuk pencere kaybolmasin.
        if (!show && Interactive && Visible && Bounds.Contains(Cursor.Position)) show = true;
        if (!show) { if (Visible && !dragging && !resizing) Hide(); return; }
        if (!dragging && !resizing) barShown = Visible && Bounds.Contains(Cursor.Position);
        Arrange();
        if (!Visible) Show();
    }

    public void GoToSource()
    {
        if (Native.IsIconic(Source)) Native.ShowWindow(Source, 9); // SW_RESTORE
        Native.SetForegroundWindow(Source);
    }

    // edges: 1 sol, 2 sag, 4 ust, 8 alt
    static Rectangle ResizeBox(Rectangle from, int edges, int dx, int dy, double aspect, bool keep, int border, Size min, Size max)
    {
        int w = from.Width, h = from.Height;
        if ((edges & 1) != 0) w -= dx;
        if ((edges & 2) != 0) w += dx;
        if ((edges & 4) != 0) h -= dy;
        if ((edges & 8) != 0) h += dy;
        if (keep)
        {
            int fromHeight = (int)((h - 2 * border) * aspect) + 2 * border;
            if ((edges & 3) == 0) w = fromHeight;
            else if ((edges & 12) != 0) w = Math.Max(w, fromHeight);
            int top = Math.Min(max.Width, (int)((max.Height - 2 * border) * aspect) + 2 * border);
            w = Math.Max(min.Width, Math.Min(top, w));
            h = (int)((w - 2 * border) / aspect) + 2 * border;
        }
        else
        {
            w = Math.Max(min.Width, Math.Min(max.Width, w));
            h = Math.Max(min.Height, Math.Min(max.Height, h));
        }
        int x = (edges & 1) != 0 ? from.Right - w : from.X;
        int y = (edges & 4) != 0 ? from.Bottom - h : from.Y;
        return new Rectangle(x, y, w, h);
    }

    int EdgesAt(Point p)
    {
        int g = Grip, c = Ui.S(20), e = 0;
        bool left = p.X < g, right = p.X >= Width - g, top = p.Y < g, bottom = p.Y >= Height - g;
        if (left || right || top || bottom)
        {
            // Koseleri yakalamak kolay olsun.
            left |= p.X < c; right |= p.X >= Width - c;
            top |= p.Y < c; bottom |= p.Y >= Height - c;
        }
        if (left) e |= 1; else if (right) e |= 2;
        if (top) e |= 4; else if (bottom) e |= 8;
        return e;
    }

    static Cursor CursorFor(int e)
    {
        if (e == 5 || e == 10) return Cursors.SizeNWSE;
        if (e == 6 || e == 9) return Cursors.SizeNESW;
        if (e == 1 || e == 2) return Cursors.SizeWE;
        if (e == 4 || e == 8) return Cursors.SizeNS;
        return Cursors.Hand;
    }

    bool Interactive { get { return main.Config.Interact; } }

    // Kucuk penceredeki noktayi kaynak pencerenin istemci koordinatina cevirir.
    bool ToSource(Point p, bool clamp, out Point result)
    {
        result = Point.Empty;
        if (shownDest.Width < 1 || shownDest.Height < 1) return false;
        if (!shownDest.Contains(p))
        {
            if (!clamp) return false;
            p.X = Math.Max(shownDest.Left, Math.Min(shownDest.Right - 1, p.X));
            p.Y = Math.Max(shownDest.Top, Math.Min(shownDest.Bottom - 1, p.Y));
        }
        result = new Point(
            shownSrc.X + (int)((long)(p.X - shownDest.X) * shownSrc.Width / shownDest.Width),
            shownSrc.Y + (int)((long)(p.Y - shownDest.Y) * shownSrc.Height / shownDest.Height));
        return true;
    }

    static int Keys(MouseButtons b)
    {
        int k = 0;
        if ((b & MouseButtons.Left) != 0) k |= 0x1;
        if ((b & MouseButtons.Right) != 0) k |= 0x2;
        if ((b & MouseButtons.Middle) != 0) k |= 0x10;
        if ((ModifierKeys & System.Windows.Forms.Keys.Shift) != 0) k |= 0x4;
        if ((ModifierKeys & System.Windows.Forms.Keys.Control) != 0) k |= 0x8;
        return k;
    }

    static int ButtonMessage(MouseButtons b) // tusa basma mesaji; birakma +1, cift tik +2
    {
        if (b == MouseButtons.Right) return 0x204;
        if (b == MouseButtons.Middle) return 0x207;
        return b == MouseButtons.Left ? 0x201 : 0;
    }

    // Mesaji kaynak penceredeki dogru alt pencereye gonderir. Pencere one gelmez.
    bool Forward(int msg, Point p, int keys)
    {
        Point q;
        if (!ToSource(p, target != IntPtr.Zero, out q)) return false;
        IntPtr to = target;
        if (to == IntPtr.Zero) to = Native.Deepest(Source, ref q);
        else Native.MapWindowPoints(Source, to, ref q, 1);
        if (msg == 0x201 || msg == 0x204 || msg == 0x207) target = to;
        Native.PostMessage(to, msg, (IntPtr)keys, Native.Pack(q.X, q.Y));
        return true;
    }

    void StartDrag(Point formPoint)
    {
        moved = false;
        grabbed = Cursor.Position;
        dragging = true;
        dragOffset = formPoint;
    }

    void DragTo(Point at)
    {
        // Kucuk titremeler tiklama sayilsin.
        if (!moved && Math.Abs(at.X - grabbed.X) < Ui.S(5) && Math.Abs(at.Y - grabbed.Y) < Ui.S(5)) return;
        moved = true;
        var p = new Point(at.X - dragOffset.X, at.Y - dragOffset.Y);
        var area = Screen.FromPoint(at).WorkingArea;
        int snap = Ui.S(24);
        if (Math.Abs(p.X - area.Left) < snap) p.X = area.Left;
        if (Math.Abs(area.Right - p.X - Width) < snap) p.X = area.Right - Width;
        if (Math.Abs(area.Bottom - p.Y - Height) < snap) p.Y = area.Bottom - Height;
        Location = p;
        Picture.Location = new Point(p.X, p.Y + Height - Picture.Height);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        int found = EdgesAt(e.Location);
        if (Interactive && found == 0 && !dragging && !resizing)
        {
            int msg = ButtonMessage(e.Button);
            if (msg != 0 && Forward(e.Clicks == 2 ? msg + 2 : msg, e.Location, Keys(MouseButtons))) return;
        }
        if (e.Button != MouseButtons.Left) return;
        edges = found;
        if (edges != 0)
        {
            moved = false;
            grabbed = Cursor.Position;
            resizing = true;
            grabbedPicture = Picture;
        }
        else StartDrag(e.Location);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        var at = Cursor.Position;
        if (resizing)
        {
            var screen = Screen.FromRectangle(grabbedPicture).WorkingArea;
            Picture = ResizeBox(grabbedPicture, edges, at.X - grabbed.X, at.Y - grabbed.Y,
                Ratio, Lock, BorderSize, new Size(Ui.S(240), Ui.S(135)), screen.Size);
            main.Resized(this, (int)Math.Round(Picture.Width / Ui.Scale), (int)Math.Round(Picture.Height / Ui.Scale));
            Arrange();
            return;
        }
        if (dragging) { DragTo(at); return; }
        int found = EdgesAt(e.Location);
        if (Interactive && found == 0 && (target != IntPtr.Zero || shownDest.Contains(e.Location)))
        {
            Cursor = Cursors.Default;
            Forward(0x200, e.Location, Keys(MouseButtons));
            return;
        }
        Cursor = CursorFor(found);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (target != IntPtr.Zero)
        {
            int msg = ButtonMessage(e.Button);
            if (msg != 0) Forward(msg + 1, e.Location, Keys(MouseButtons));
            if (MouseButtons == MouseButtons.None) target = IntPtr.Zero;
            return;
        }
        if (e.Button != MouseButtons.Left) return;
        bool click = dragging && !moved;
        dragging = false;
        if (resizing) { resizing = false; main.Config.Save(); }
        if (click) GoToSource();
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        // Ctrl+tekerlek her zaman boyutlandirir.
        if (Interactive && (ModifierKeys & System.Windows.Forms.Keys.Control) == 0)
        {
            Point q;
            if (ToSource(e.Location, false, out q))
            {
                var screen = q;
                Native.ClientToScreen(Source, ref screen);
                IntPtr to = Native.Deepest(Source, ref q);
                Native.PostMessage(to, 0x20A, (IntPtr)((e.Delta << 16) | (Keys(MouseButtons) & 0xFFFF)), Native.Pack(screen.X, screen.Y));
                return;
            }
        }
        main.SetWidth(this, PipWidth + (e.Delta > 0 ? 40 : -40));
    }
}

class MainWindow : Form
{
    class Item
    {
        public IntPtr Handle;
        public string Title, Detail;
        public Bitmap Icon;
        public bool Open;
        public override string ToString() { return Title; }
    }

    public readonly Settings Config = Settings.Load();
    readonly List<PipWindow> pips = new List<PipWindow>();
    readonly ListBox list = new ListBox();
    readonly Slider size = new Slider(240, 1600);
    readonly Slider opacity = new Slider(30, 100);
    readonly Label sizeLabel, opacityLabel, status, listCaption, previewCaption, cornerCaption;
    readonly Button start, region, closeAll, modeAuto, modeAlways, lockRatio, refresh, language, interact;
    ToolStripItem menuOpen, menuCloseAll, menuQuit;
    readonly Button[] corners = new Button[4];
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    readonly NotifyIcon tray = new NotifyIcon();
    Rectangle preview;
    IntPtr previewSource = IntPtr.Zero, previewThumb = IntPtr.Zero;
    bool quitting, hinted, picking, hotkeyOk;

    public MainWindow(string[] titles)
    {
        L.En = Config.Lang == "" ? CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "tr" : Config.Lang == "en";
        Text = "CornerPeek";
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Ui.Back;
        ForeColor = Ui.Fore;
        AutoScaleMode = AutoScaleMode.None;
        DoubleBuffered = true;
        Font = new Font("Segoe UI", 9.5f);
        ClientSize = new Size(Ui.S(780), Ui.S(536));

        listCaption = Caption("", 16, 14, 200);
        Add(listCaption);
        list.SetBounds(Ui.S(16), Ui.S(42), Ui.S(268), Ui.S(400));
        list.BackColor = Ui.Card;
        list.BorderStyle = BorderStyle.None;
        list.DrawMode = DrawMode.OwnerDrawFixed;
        list.ItemHeight = Ui.S(46);
        list.IntegralHeight = false;
        list.DrawItem += DrawItem;
        list.SelectedIndexChanged += delegate { SelectionChanged(); };
        list.DoubleClick += delegate { Toggle(Selected()); };
        Add(list);
        refresh = Ui.Button("", 16, 450, 130, 34, delegate { RefreshList(); });
        Add(refresh);
        closeAll = Ui.Button("", 154, 450, 130, 34, delegate { RemoveAll(); });
        Add(closeAll);

        preview = new Rectangle(Ui.S(304), Ui.S(42), Ui.S(460), Ui.S(230));
        previewCaption = Caption("", 304, 14, 200);
        Add(previewCaption);
        language = Ui.Button("", 680, 10, 84, 26, delegate { SwitchLanguage(); });
        Add(language);

        sizeLabel = Caption("", 304, 286, 130);
        Add(sizeLabel);
        size.SetBounds(Ui.S(440), Ui.S(284), Ui.S(324), Ui.S(26));
        size.Value = Config.Width;
        size.Changed += delegate { SetWidth(Find(Selected()), size.Value); };
        Add(size);

        opacityLabel = Caption("", 304, 320, 130);
        Add(opacityLabel);
        opacity.SetBounds(Ui.S(440), Ui.S(318), Ui.S(324), Ui.S(26));
        opacity.Value = Config.Opacity;
        opacity.Changed += delegate { Config.Opacity = opacity.Value; Sync(); };
        Add(opacity);

        cornerCaption = Caption("", 304, 364, 120);
        Add(cornerCaption);
        string[] arrows = { "↖", "↗", "↙", "↘" };
        for (int i = 0; i < 4; i++)
        {
            int n = i;
            corners[i] = Ui.Button(arrows[i], 440 + (i % 2) * 40, 354 + (i / 2) * 32, 36, 28, delegate { SetCorner(n); });
            Add(corners[i]);
        }

        modeAuto = Ui.Button("", 540, 354, 224, 28, delegate { Config.Always = false; Sync(); });
        modeAlways = Ui.Button("", 540, 386, 224, 28, delegate { Config.Always = true; Sync(); });
        Add(modeAuto);
        Add(modeAlways);
        lockRatio = Ui.Button("", 304, 386, 116, 28, delegate { ToggleLock(); });
        Add(lockRatio);

        interact = Ui.Button("", 304, 428, 460, 30, delegate { ToggleInteract(); });
        Add(interact);
        start = Ui.Button("", 304, 466, 296, 40, delegate { Toggle(Selected()); });
        start.Font = new Font("Segoe UI Semibold", 11f);
        Add(start);
        region = Ui.Button("", 608, 466, 156, 40, delegate { PickSelected(); });
        Add(region);
        status = Caption("", 304, 510, 460);
        status.ForeColor = Ui.Dim;
        status.Font = new Font("Segoe UI", 8.5f);
        status.TextAlign = ContentAlignment.TopCenter;
        Add(status);

        // Pencere buyuyunce liste ve onizleme buyusun, ayarlar alta yapissin.
        foreach (Control c in Controls)
        {
            if (c == list) c.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
            else if (c == region) c.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            else if (c.Top > Ui.S(100))
                c.Anchor = AnchorStyles.Bottom | AnchorStyles.Left
                    | (c == size || c == opacity || c == start || c == status || c == interact ? AnchorStyles.Right : AnchorStyles.None);
        }
        language.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        MinimumSize = Size;
        Icon = AppIcon();

        var menu = new ContextMenuStrip();
        menuOpen = menu.Items.Add("", null, delegate { Reveal(); });
        menuCloseAll = menu.Items.Add("", null, delegate { RemoveAll(); });
        menuQuit = menu.Items.Add("", null, delegate { quitting = true; Close(); });
        tray.Icon = Icon;
        tray.Text = "CornerPeek";
        tray.ContextMenuStrip = menu;
        tray.DoubleClick += delegate { Reveal(); };
        tray.Visible = true;

        CreateHandle();
        Ui.DarkTitle(Handle);
        Native.SetWindowTheme(list.Handle, "DarkMode_Explorer", null);
        hotkeyOk = Native.RegisterHotKey(Handle, 1, 0x0001 | 0x0002, (int)Keys.P);
        ApplyTexts();
        timer.Interval = 150;
        timer.Tick += delegate { Tick(); };
        timer.Start();

        // Komut satirindaki basliklari iceren pencereler dogrudan acilir.
        foreach (var h in Native.Windows())
            foreach (var t in titles)
                if (t.Length > 0 && Native.Title(h).IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0) { Add(h); break; }
        RefreshList();
    }

    void Add(Control c) { Controls.Add(c); }

    void ApplyTexts()
    {
        listCaption.Text = L.T("Açık pencereler", "Open windows");
        previewCaption.Text = L.T("Önizleme", "Preview");
        cornerCaption.Text = L.T("Köşe", "Corner");
        refresh.Text = L.T("⟳ Yenile", "⟳ Refresh");
        closeAll.Text = L.T("Hepsini kapat", "Close all");
        modeAuto.Text = L.T("Pencereden çıkınca", "When I leave it");
        modeAlways.Text = L.T("Hep göster", "Always show");
        lockRatio.Text = L.T("Oranı koru", "Keep ratio");
        region.Text = L.T("⛶ Bölge seç", "⛶ Select region");
        language.Text = L.T("English", "Türkçe");
        status.Text = hotkeyOk
            ? L.T("Kısayol: Ctrl+Alt+P öndeki pencereyi açar/kapatır. Kapatınca tepside kalır.",
                  "Shortcut: Ctrl+Alt+P toggles the foreground window. Closing keeps it in the tray.")
            : L.T("Ctrl+Alt+P başka programda kullanılıyor; pencereyi listeden seç.",
                  "Ctrl+Alt+P is used by another program; pick windows from the list.");
        menuOpen.Text = L.T("Aç", "Open");
        menuCloseAll.Text = L.T("Küçük pencereleri kapat", "Close all previews");
        menuQuit.Text = L.T("Çıkış", "Quit");
        foreach (var p in pips) p.ApplyTexts();
        Sync();
        Invalidate();
    }

    void ToggleInteract()
    {
        Config.Interact = !Config.Interact;
        Config.Save();
        Sync();
        if (Config.Interact)
            tray.ShowBalloonTip(6000, "CornerPeek", L.T(
                "Küçük pencereye tıklayınca tıklama pencereye iletilir. Taşımak için üst çubuktan tut. Bazı oyunlar iletilen tıklamaları görmez; hile koruması olan oyunlarda kullanmaman önerilir.",
                "Clicks on a preview now go to its window. Drag the top bar to move it. Some games ignore forwarded clicks; avoid using this with anti-cheat protected games."),
                ToolTipIcon.Info);
    }

    void SwitchLanguage()
    {
        L.En = !L.En;
        Config.Lang = L.En ? "en" : "tr";
        Config.Save();
        ApplyTexts();
        RefreshList();
    }

    static Label Caption(string text, int x, int y, int w)
    {
        var l = new Label();
        l.Text = text;
        l.SetBounds(Ui.S(x), Ui.S(y), Ui.S(w), Ui.S(22));
        l.ForeColor = Ui.Fore;
        return l;
    }

    static Icon AppIcon()
    {
        var b = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(b))
        {
            using (var p = new Pen(Ui.Fore, 3)) g.DrawRectangle(p, 2, 5, 27, 21);
            using (var f = new SolidBrush(Ui.Accent)) g.FillRectangle(f, 14, 14, 17, 14);
        }
        return Icon.FromHandle(b.GetHicon());
    }

    void DrawItem(object sender, DrawItemEventArgs e)
    {
        if (e.Index < 0) return;
        var it = (Item)list.Items[e.Index];
        bool on = (e.State & DrawItemState.Selected) != 0;
        using (var b = new SolidBrush(on ? Ui.Accent : Ui.Card)) e.Graphics.FillRectangle(b, e.Bounds);
        if (it.Open)
            using (var b = new SolidBrush(on ? Ui.Fore : Ui.Accent)) e.Graphics.FillRectangle(b, e.Bounds.X, e.Bounds.Y + Ui.S(6), Ui.S(4), e.Bounds.Height - Ui.S(12));
        if (it.Icon != null)
            e.Graphics.DrawImage(it.Icon, e.Bounds.X + Ui.S(10), e.Bounds.Y + Ui.S(13), Ui.S(20), Ui.S(20));
        int x = e.Bounds.X + Ui.S(38), w = e.Bounds.Width - Ui.S(42);
        var flags = TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
        TextRenderer.DrawText(e.Graphics, it.Title, list.Font, new Rectangle(x, e.Bounds.Y + Ui.S(5), w, Ui.S(20)), Ui.Fore, flags);
        TextRenderer.DrawText(e.Graphics, it.Detail, status.Font, new Rectangle(x, e.Bounds.Y + Ui.S(25), w, Ui.S(18)),
            on ? Ui.Fore : Ui.Dim, flags);
    }

    string Describe(IntPtr h)
    {
        uint pid;
        Native.GetWindowThreadProcessId(h, out pid);
        string name = "";
        try { using (var p = System.Diagnostics.Process.GetProcessById((int)pid)) name = p.ProcessName; }
        catch (ArgumentException) { }
        catch (InvalidOperationException) { }
        Native.RECT r;
        if (Native.IsIconic(h)) name += L.T(" · simge durumunda", " · minimized");
        else if (Native.GetClientRect(h, out r)) name += " · " + r.Right + "×" + r.Bottom;
        var pip = Find(h);
        if (pip != null) name += pip.Crop == Native.Whole ? L.T(" · açık", " · open") : L.T(" · açık (bölge)", " · open (region)");
        return name;
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (lockRatio == null || WindowState == FormWindowState.Minimized) return;
        preview = new Rectangle(Ui.S(304), Ui.S(42), ClientSize.Width - Ui.S(320), ClientSize.Height - Ui.S(306));
        DrawPreview();
        Invalidate();
    }

    protected override void OnDeactivate(EventArgs e)
    {
        base.OnDeactivate(e);
        Config.Save();
    }

    void RefreshList()
    {
        var keep = Selected();
        list.BeginUpdate();
        list.Items.Clear();
        int pick = -1;
        foreach (var h in Native.Windows())
        {
            var it = new Item { Handle = h, Title = Native.Title(h), Detail = Describe(h), Icon = Native.WindowIcon(h), Open = Find(h) != null };
            int i = list.Items.Add(it);
            if (h == keep || (keep == IntPtr.Zero && pick < 0 && it.Title == Config.LastTitle)) pick = i;
        }
        list.EndUpdate();
        if (pick >= 0) list.SelectedIndex = pick;
        SelectionChanged();
    }

    IntPtr Selected()
    {
        var it = list.SelectedItem as Item;
        return it == null ? IntPtr.Zero : it.Handle;
    }

    PipWindow Find(IntPtr h)
    {
        return pips.Find(delegate(PipWindow p) { return p.Source == h; });
    }

    void SelectionChanged()
    {
        var h = Selected();
        if (h != previewSource)
        {
            if (previewThumb != IntPtr.Zero) Native.DwmUnregisterThumbnail(previewThumb);
            previewThumb = IntPtr.Zero;
            previewSource = h;
            if (h != IntPtr.Zero && Native.DwmRegisterThumbnail(Handle, h, out previewThumb) != 0) previewThumb = IntPtr.Zero;
            Invalidate(preview);
        }
        var pip = Find(h);
        size.Value = pip != null ? pip.PipWidth : Config.Width;
        DrawPreview();
        Sync();
    }

    void DrawPreview()
    {
        var pip = Find(previewSource);
        Native.Draw(previewThumb, previewSource, preview, pip != null ? pip.Crop : Native.Whole, false);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using (var b = new SolidBrush(Ui.Card)) e.Graphics.FillRectangle(b, preview);
        if (previewThumb == IntPtr.Zero)
            TextRenderer.DrawText(e.Graphics, L.T("Soldan bir pencere seç", "Pick a window on the left"), Font, preview, Ui.Dim,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    void Toggle(IntPtr h)
    {
        if (h == IntPtr.Zero) return;
        var pip = Find(h);
        if (pip != null) Remove(pip);
        else { Add(h); RefreshList(); }
    }

    PipWindow Add(IntPtr h)
    {
        var existing = Find(h);
        if (existing != null) return existing;
        var pip = new PipWindow(this, h);
        pip.PipWidth = Config.Width;
        pip.PipHeight = Config.Height;
        pip.Lock = Config.Lock;
        RectangleF saved;
        if (Config.Regions.TryGetValue(pip.Title, out saved)) pip.Crop = saved;
        if (!pip.Register()) { pip.Dispose(); return null; }
        pips.Add(pip);
        Config.LastTitle = pip.Title;
        Config.Save();
        return pip;
    }

    public void Remove(PipWindow pip)
    {
        pips.Remove(pip);
        pip.Close();
        pip.Dispose();
        RefreshList();
    }

    void RemoveAll()
    {
        foreach (var p in pips.ToArray()) { pips.Remove(p); p.Close(); p.Dispose(); }
        RefreshList();
    }

    // Kucuk pencereyi secili koseye, digerlerinin uzerine binmeden yerlestirir.
    public void Place(PipWindow pip, Size s)
    {
        var area = Screen.FromHandle(pip.Source).WorkingArea;
        int m = Ui.S(16), gap = Ui.S(8);
        bool right = (Config.Corner & 1) == 1, bottom = (Config.Corner & 2) == 2;
        var r = new Rectangle(right ? area.Right - s.Width - m : area.Left + m,
            bottom ? area.Bottom - s.Height - m : area.Top + m, s.Width, s.Height);
        var start = r;
        for (int tries = 0; tries < 40; tries++)
        {
            var other = pips.Find(delegate(PipWindow p) { return p != pip && p.Covers(r); });
            if (other == null) break;
            var o = other.Picture;
            // Once dikey sirala, ekran bitince yana yeni sutun ac.
            r.Y = bottom ? o.Top - gap - r.Height : o.Bottom + gap;
            if (r.Top < area.Top || r.Bottom > area.Bottom)
            {
                r.Y = start.Y;
                r.X = right ? o.Left - gap - r.Width : o.Right + gap;
                if (r.Left < area.Left || r.Right > area.Right) { r = start; break; }
            }
        }
        pip.Picture = r;
        pip.Placed = true;
    }

    void SetCorner(int corner)
    {
        Config.Corner = corner;
        foreach (var p in pips) p.Placed = false;
        foreach (var p in pips) Place(p, p.Wanted());
        Sync();
    }

    public void SetWidth(PipWindow pip, int width)
    {
        width = Math.Max(240, Math.Min(1600, width));
        if (pip != null)
        {
            if (!pip.Lock) pip.PipHeight = Math.Max(135, pip.PipHeight * width / pip.PipWidth);
            Resized(pip, width, pip.PipHeight);
            if (pip.Visible) pip.Arrange();
        }
        else
        {
            Config.Height = Math.Max(135, Config.Height * width / Config.Width);
            Config.Width = width;
            Sync();
        }
    }

    // Bir kucuk pencerenin boyutu degisti; yeni acilacaklar da bu boyutu kullanir.
    public void Resized(PipWindow pip, int width, int height)
    {
        pip.PipWidth = Config.Width = width;
        pip.PipHeight = Config.Height = height;
        if (pip.Source == Selected()) size.Value = width;
        Sync();
    }

    void ToggleLock()
    {
        var pip = Find(Selected());
        bool on = !(pip != null ? pip.Lock : Config.Lock);
        if (pip != null)
        {
            if (!on) pip.PipHeight = (int)(pip.PipWidth / pip.Ratio);
            pip.Lock = on;
            Config.Height = pip.PipHeight;
        }
        Config.Lock = on;
        Sync();
        Config.Save();
    }

    void PickSelected()
    {
        var h = Selected();
        if (h == IntPtr.Zero) return;
        bool wasOpen = Find(h) != null;
        var pip = Add(h);
        if (pip == null) return;
        Hide();
        if (!PickRegion(pip) && !wasOpen) Remove(pip);
        if (!pips.Contains(pip)) Reveal();
    }

    public bool PickRegion(PipWindow pip)
    {
        if (picking) return false;
        picking = true;
        foreach (var p in pips) p.Hide();
        RectangleF picked;
        bool ok;
        try { ok = RegionPicker.Pick(pip.Source, out picked); }
        finally { picking = false; }
        if (ok)
        {
            pip.Crop = picked;
            if (picked == Native.Whole) Config.Regions.Remove(pip.Title);
            else Config.Regions[pip.Title] = picked;
            if (!pip.Lock) pip.PipHeight = (int)(pip.PipWidth / pip.Ratio);
            pip.Placed = false;
            Config.Save();
            RefreshList();
        }
        return ok;
    }

    void Sync()
    {
        var pip = Find(Selected());
        bool keep = pip != null ? pip.Lock : Config.Lock;
        int w = pip != null ? pip.PipWidth : Config.Width, h = pip != null ? pip.PipHeight : Config.Height;
        sizeLabel.Text = L.T("Boyut: ", "Size: ") + w + (keep ? "" : "×" + h);
        opacityLabel.Text = L.En ? "Opacity: " + Config.Opacity + "%" : "Görünürlük: %" + Config.Opacity;
        for (int i = 0; i < 4; i++) Ui.Paint(corners[i], Config.Corner == i);
        Ui.Paint(lockRatio, keep);
        Ui.Paint(interact, Config.Interact);
        interact.Text = Config.Interact
            ? L.T("✓ Küçük pencereden kullan: açık (tıklamalar pencereye iletilir)", "✓ Use from preview: on (clicks go to the window)")
            : L.T("Küçük pencereden kullan: kapalı", "Use from preview: off");
        Ui.Paint(modeAuto, !Config.Always);
        Ui.Paint(modeAlways, Config.Always);
        start.Text = pip != null ? L.T("■  Bu pencereyi kapat", "■  Close this preview") : L.T("▶  Küçük pencere aç", "▶  Open preview");
        start.Enabled = region.Enabled = Selected() != IntPtr.Zero;
        closeAll.Enabled = pips.Count > 0;
        Ui.Paint(start, start.Enabled);
    }

    public void Reveal()
    {
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
        Native.SetForegroundWindow(Handle);
        RefreshList();
    }

    void Tick()
    {
        if (Visible) DrawPreview();
        if (picking) return;
        var fg = Native.GetForegroundWindow();
        bool lost = false;
        foreach (var p in pips.ToArray())
        {
            if (!Native.IsWindow(p.Source)) { pips.Remove(p); p.Close(); p.Dispose(); lost = true; }
            else p.Tick(Config.Always || fg != p.Source);
        }
        if (lost) RefreshList();
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x0312 && !picking) // WM_HOTKEY
        {
            var fg = Native.GetForegroundWindow();
            if (fg != IntPtr.Zero && Native.Windows().Contains(fg))
            {
                bool open = Find(fg) != null;
                Toggle(fg);
                tray.ShowBalloonTip(2000, "CornerPeek", open ? L.T("Küçük pencere kapatıldı.", "Preview closed.") : L.T("Pencere eklendi.", "Preview added."), ToolTipIcon.Info);
            }
            return;
        }
        base.WndProc(ref m);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        Config.Save();
        if (!quitting && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
            if (!hinted) tray.ShowBalloonTip(3000, "CornerPeek", L.T("Tepside çalışıyor. Çıkmak için simgeye sağ tıkla.", "Still running in the tray. Right-click the icon to quit."), ToolTipIcon.Info);
            hinted = true;
            return;
        }
        foreach (var p in pips) p.Close();
        tray.Visible = false;
        base.OnFormClosing(e);
    }

    [STAThread]
    static void Main(string[] args)
    {
        bool first;
        var wake = new EventWaitHandle(false, EventResetMode.AutoReset, "CornerPeekShow");
        using (new Mutex(true, "CornerPeek", out first))
        {
            // Ikinci kez calistirilirsa acik olan pencereyi one getir.
            if (!first) { wake.Set(); return; }
            Native.SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) Ui.Scale = g.DpiX / 96f;
            var form = new MainWindow(args);
            var t = new Thread(delegate()
            {
                while (wake.WaitOne())
                    if (form.IsHandleCreated) form.BeginInvoke((MethodInvoker)form.Reveal);
            });
            t.IsBackground = true;
            t.Start();
            Application.Run(form);
        }
    }
}
