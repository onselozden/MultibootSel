// MultibootSel - ortak görünüm: tema, düğme, anahtar, kart, liste
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

class Tema
{
    public Color Zemin, Yan, Kart, Cizgi, Yazi, Soluk, Mavi, Yesil, Turuncu, Kirmizi, Secili, Ikinci, Vurgu = Color.FromArgb(10, 92, 255);
    public bool Koyu;
    static Color R(int x) { return Color.FromArgb((x >> 16) & 255, (x >> 8) & 255, x & 255); }
    public static readonly Tema Siyah = new Tema { Koyu = true, Zemin = R(0x14181F), Yan = R(0x0E1116), Kart = R(0x1C222C), Cizgi = R(0x303846), Yazi = R(0xF2F5FA), Soluk = R(0xA3AEBF), Mavi = R(0x7FAAFF), Yesil = R(0x5FD39A), Turuncu = R(0xFFB86B), Kirmizi = R(0xFF7A7A), Secili = R(0x24375F), Ikinci = R(0x27303E) };
    public static readonly Tema Beyaz = new Tema { Zemin = R(0xF5F7FA), Yan = R(0xFFFFFF), Kart = R(0xFFFFFF), Cizgi = R(0xD3DAE4), Yazi = R(0x14181F), Soluk = R(0x556072), Mavi = R(0x0A4FDB), Yesil = R(0x0B7A48), Turuncu = R(0xA34A00), Kirmizi = R(0xC4001F), Secili = R(0xD6E4FF), Ikinci = R(0xE2EBFF) };
    public static Tema Simdi = Siyah;
}

static class Ciz
{
    public static GraphicsPath Yuvarlak(RectangleF r, float c)
    {
        var y = new GraphicsPath(); float d = c * 2;
        y.AddArc(r.X, r.Y, d, d, 180, 90); y.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        y.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); y.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        y.CloseFigure(); return y;
    }
    public static void Doldur(Graphics g, RectangleF r, float c, Color z, Color kenar)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var y = Yuvarlak(r, c)) { using (var f = new SolidBrush(z)) g.FillPath(f, y); if (kenar != Color.Empty) using (var p = new Pen(kenar)) g.DrawPath(p, y); }
    }
    public static Color Arka(Control c) { for (var p = c.Parent; p != null; p = p.Parent) { if (p is Kart) return Tema.Simdi.Kart; if (p.BackColor != Color.Transparent) return p.BackColor; } return Tema.Simdi.Zemin; }
}

class Kart : Panel
{
    public Kart() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true); }
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Tema.Simdi.Zemin);
        Ciz.Doldur(e.Graphics, new RectangleF(0.5f, 0.5f, Width - 2, Height - 2), 10, Tema.Simdi.Kart, Tema.Simdi.Cizgi);
    }
}

// Renk 0: normal yazı, 1: soluk, 2: turuncu, 3: yeşil, 4: kırmızı
class Yazi : Label
{
    public int Renk;
    public Yazi(string m, float boy, bool kalin, int renk) { Text = m; Font = new Font("Segoe UI", boy, kalin ? FontStyle.Bold : FontStyle.Regular); Renk = renk; AutoEllipsis = true; UseMnemonic = false; }
    protected override void OnPaint(PaintEventArgs e)
    {
        var t = Tema.Simdi;
        BackColor = Ciz.Arka(this);
        ForeColor = Renk == 1 ? t.Soluk : Renk == 2 ? t.Turuncu : Renk == 3 ? t.Yesil : Renk == 4 ? t.Kirmizi : t.Yazi;
        base.OnPaint(e);
    }
}

// Tur 0: ana (mavi), 1: ikincil, 2: menü
class Dugme : Button
{
    public int Tur; public bool Secik;
    bool ust, bas;
    public Dugme(string m, int tur)
    {
        Text = m; Tur = tur; UseMnemonic = false;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0; Cursor = Cursors.Hand;
        Font = new Font("Segoe UI", tur == 0 ? 11f : 10f, FontStyle.Bold);
    }
    protected override void OnMouseEnter(EventArgs e) { ust = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { ust = bas = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { bas = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { bas = false; Invalidate(); base.OnMouseUp(e); }
    static int S(int v) { return Math.Max(0, Math.Min(255, v)); }
    static Color Ton(Color c, int d) { return Color.FromArgb(S(c.R + d), S(c.G + d), S(c.B + d)); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; var t = Tema.Simdi; Color arka = Ciz.Arka(this);
        g.Clear(arka);
        Color z, y;
        if (Tur == 2) { z = Secik ? t.Vurgu : arka; y = Secik ? Color.White : t.Yazi; if (!Enabled) y = Secik ? Color.White : t.Soluk; }
        else if (!Enabled) { z = t.Koyu ? Color.FromArgb(36, 41, 50) : Color.FromArgb(228, 231, 236); y = t.Koyu ? Color.FromArgb(120, 129, 145) : Color.FromArgb(125, 133, 148); }
        else if (Tur == 0) { z = t.Vurgu; y = Color.White; }
        else { z = t.Ikinci; y = t.Mavi; }
        if (Enabled && !Secik) z = bas ? Ton(z, -16) : ust ? Ton(z, t.Koyu ? 14 : -8) : z;
        Ciz.Doldur(g, new RectangleF(0.5f, 0.5f, Width - 2, Height - 2), 9, z, Color.Empty);
        var r = ClientRectangle; if (Tur == 2) { r.X += 14; r.Width -= 14; }
        TextRenderer.DrawText(g, Text, Font, r, y, (Tur == 2 ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter) | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        if (Focused && ShowFocusCues) { var f = ClientRectangle; f.Inflate(-4, -4); ControlPaint.DrawFocusRectangle(g, f); }
    }
}

class Anahtar : CheckBox
{
    public Anahtar(string m)
    {
        Text = m; AutoSize = false; Cursor = Cursors.Hand; Font = new Font("Segoe UI", 10f);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; var t = Tema.Simdi; g.Clear(Ciz.Arka(this));
        float y = (Height - 22) / 2f;
        Ciz.Doldur(g, new RectangleF(0.5f, y, 38, 21), 10.4f, Checked ? t.Vurgu : t.Koyu ? Color.FromArgb(75, 83, 98) : Color.FromArgb(168, 176, 190), Color.Empty);
        using (var f = new SolidBrush(Color.White)) g.FillEllipse(f, Checked ? 20.5f : 3.5f, y + 3, 15, 15);
        TextRenderer.DrawText(g, Text, Font, new Rectangle(48, 0, Width - 48, Height), Enabled ? t.Yazi : t.Soluk, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g, ClientRectangle);
    }
}

class Cubuk : Control
{
    double d;
    public double Deger { get { return d; } set { d = Math.Max(0, Math.Min(1, value)); Invalidate(); } }
    public Cubuk() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; var t = Tema.Simdi; g.Clear(Ciz.Arka(this));
        Ciz.Doldur(g, new RectangleF(0, 0, Width - 1, Height - 1), Height / 2f - 1, t.Koyu ? t.Cizgi : Color.FromArgb(214, 220, 230), Color.Empty);
        float w = (float)((Width - 1) * d);
        if (w >= Height) Ciz.Doldur(g, new RectangleF(0, 0, w, Height - 1), Height / 2f - 1, t.Vurgu, Color.Empty);
    }
}

enum ListeTur { Tik, Radyo, Secim, Duz }

// Açılır klasörlü, kendi çizen liste
class Liste : Control
{
    public ListeTur Tur; public int Satir = 36; public string BosMetin = "";
    public event EventHandler Degisti; public event Action<string[]> Birakildi; public event Action<Dugum> CiftTik;
    public Dugum Kok;
    public readonly List<Dugum> Secilenler = new List<Dugum>();
    readonly List<Dugum> gor = new List<Dugum>();
    int kay, odak = -1, capa = -1, tutulan = -1, tutKay; bool birak;
    readonly Font kalin = new Font("Segoe UI", 10f, FontStyle.Bold), kucuk = new Font("Segoe UI", 9f);

    public Liste(ListeTur tur, bool birakma)
    {
        Tur = tur; birak = birakma; Font = new Font("Segoe UI", 10f); TabStop = true;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
    }
    public void Yukle(Dugum k) { Kok = k; Secilenler.Clear(); odak = -1; kay = 0; Yenile(); }
    public void Yenile() { gor.Clear(); if (Kok != null) Ekle(Kok); kay = Math.Max(0, Math.Min(kay, EnKay)); Invalidate(); }
    void Ekle(Dugum d) { foreach (var c in d.Cocuklar) { gor.Add(c); if (c.Klasor && c.Acik && c.Cocuklar != null) Ekle(c); } }
    int EnKay { get { return Math.Max(0, gor.Count * Satir - (Height - 4)); } }
    static int Derin(Dugum d) { int n = 0; for (var u = d.Ust; u != null && u.Ad != null; u = u.Ust) n++; return n; }
    int OkX(Dugum d) { return 10 + Derin(d) * 22; }
    bool Oklu { get { return Tur == ListeTur.Tik || Tur == ListeTur.Secim; } }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; var t = Tema.Simdi; g.Clear(Ciz.Arka(this));
        Ciz.Doldur(g, new RectangleF(0.5f, 0.5f, Width - 2, Height - 2), 10, t.Kart, t.Cizgi);
        if (gor.Count == 0)
        {
            var r0 = ClientRectangle; r0.Inflate(-20, -10);
            TextRenderer.DrawText(g, BosMetin, Font, r0, t.Soluk, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
            return;
        }
        g.SetClip(new Rectangle(2, 2, Width - 4, Height - 4));
        int sag = Width - (EnKay > 0 ? 26 : 16);
        for (int i = kay / Satir; i < gor.Count; i++)
        {
            int y = 2 + i * Satir - kay; if (y > Height) break;
            var d = gor[i];
            if (Secilenler.Contains(d)) using (var f = new SolidBrush(t.Secili)) g.FillRectangle(f, 4, y + 1, Width - 8, Satir - 2);
            using (var p = new Pen(t.Cizgi)) if (i < gor.Count - 1) g.DrawLine(p, 12, y + Satir - 1, Width - 13, y + Satir - 1);
            if (i == odak && Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g, new Rectangle(4, y + 2, Width - 8, Satir - 5));
            int x = Oklu ? OkX(d) : 16, m = y + Satir / 2;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (Oklu)
            {
                if (d.Klasor && d.Cocuklar != null && d.Cocuklar.Count > 0)
                    using (var p = new Pen(t.Soluk, 1.8f))
                        g.DrawLines(p, d.Acik ? new[] { new Point(x + 2, m - 2), new Point(x + 7, m + 3), new Point(x + 12, m - 2) } : new[] { new Point(x + 5, m - 5), new Point(x + 10, m), new Point(x + 5, m + 5) });
                x += 20;
            }
            bool sonuk = d.Kapali || (Tur == ListeTur.Tik && d.Secim == 0);
            if (Tur == ListeTur.Tik) { Kutu(g, new Rectangle(x, m - 9, 18, 18), d.Secim, t); x += 28; }
            if (Tur == ListeTur.Radyo)
            {
                using (var p = new Pen(d.Kapali ? t.Cizgi : d.Secim == 2 ? t.Vurgu : t.Soluk, 2)) g.DrawEllipse(p, x, m - 9, 18, 18);
                if (d.Secim == 2) using (var f = new SolidBrush(t.Vurgu)) g.FillEllipse(f, x + 5, m - 4, 8, 8);
                x += 30;
            }
            if (Oklu) { Simge(g, x, m, d, t); x += 26; }
            string s = d.Sag ?? Yaz.Boyut(d.Boyut);
            int sg = TextRenderer.MeasureText(s, Font).Width, ng = d.Not.Length == 0 ? 0 : TextRenderer.MeasureText(d.Not, kucuk).Width + 14;
            var bic = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
            Color yz = sonuk ? t.Soluk : t.Yazi;
            TextRenderer.DrawText(g, s, Font, new Rectangle(sag - sg, y, sg, Satir), yz, bic | TextFormatFlags.Right);
            int ns = sag - Math.Max(sg, 74) - 12;
            if (ng > 0) TextRenderer.DrawText(g, d.Not, kucuk, new Rectangle(ns - ng, y, ng, Satir), d.NotRenk == 1 ? t.Turuncu : d.NotRenk == 2 ? t.Yesil : d.NotRenk == 3 ? t.Mavi : t.Soluk, bic | TextFormatFlags.Right);
            TextRenderer.DrawText(g, d.Ad, Tur == ListeTur.Radyo || d.Klasor && Oklu ? kalin : Font, new Rectangle(x, y, Math.Max(20, ns - ng - x - 8), Satir), yz, bic | TextFormatFlags.EndEllipsis);
        }
        if (EnKay > 0) Ciz.Doldur(g, Tutamac(), 3, t.Koyu ? Color.FromArgb(95, 106, 124) : Color.FromArgb(160, 170, 185), Color.Empty);
    }
    RectangleF Tutamac() { float h = Height - 16, b = Math.Max(30, h * h / (gor.Count * Satir)); return new RectangleF(Width - 13, 8 + (h - b) * kay / Math.Max(1, EnKay), 7, b); }

    static void Kutu(Graphics g, Rectangle r, int s, Tema t)
    {
        Ciz.Doldur(g, r, 4, s == 0 ? t.Kart : t.Vurgu, s == 0 ? t.Soluk : t.Vurgu);
        using (var p = new Pen(Color.White, 2.2f))
            if (s == 2) g.DrawLines(p, new[] { new Point(r.X + 4, r.Y + 9), new Point(r.X + 8, r.Y + 13), new Point(r.X + 14, r.Y + 5) });
            else if (s == 1) g.DrawLine(p, r.X + 4, r.Y + 9, r.X + 14, r.Y + 9);
    }
    static void Simge(Graphics g, int x, int m, Dugum d, Tema t)
    {
        int a = d.Gizli ? 130 : 255;
        if (d.Klasor)
        {
            Ciz.Doldur(g, new RectangleF(x, m - 7, 9, 6), 1.5f, Color.FromArgb(a, 255, 176, 59), Color.Empty);
            Ciz.Doldur(g, new RectangleF(x, m - 5, 18, 12), 2, Color.FromArgb(a, 255, 176, 59), Color.Empty);
        }
        else Ciz.Doldur(g, new RectangleF(x + 2, m - 8, 13, 16), 2, Color.FromArgb(a / 5, t.Yazi), Color.FromArgb(a, t.Soluk));
    }

    void Kaydir(int y) { kay = Math.Max(0, Math.Min(EnKay, y)); Invalidate(); }
    void Goster(int i) { if (i * Satir < kay) Kaydir(i * Satir); else if ((i + 1) * Satir > kay + Height - 4) Kaydir((i + 1) * Satir - Height + 4); Invalidate(); }
    protected override void OnMouseWheel(MouseEventArgs e) { Kaydir(kay - e.Delta * Satir * 3 / 120); base.OnMouseWheel(e); }
    protected override void OnMouseUp(MouseEventArgs e) { tutulan = -1; base.OnMouseUp(e); }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (tutulan >= 0) { float h = Height - 16 - Tutamac().Height; if (h > 0) Kaydir(tutKay + (int)((e.Y - tutulan) * EnKay / h)); }
        base.OnMouseMove(e);
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        Focus();
        if (EnKay > 0 && e.X > Width - 18) { var t = Tutamac(); if (e.Y < t.Y) Kaydir(kay - Height); else if (e.Y > t.Bottom) Kaydir(kay + Height); else { tutulan = e.Y; tutKay = kay; } return; }
        int i = (e.Y - 2 + kay) / Satir;
        if (i < 0 || i >= gor.Count) { if (Tur == ListeTur.Secim) { Secilenler.Clear(); Haber(); } return; }
        var d = gor[i]; odak = i;
        if (Oklu && d.Klasor && e.X >= OkX(d) - 6 && e.X < OkX(d) + 18) { d.Acik = !d.Acik; Yenile(); return; }
        if (Tur == ListeTur.Secim)
        {
            if (e.Button == MouseButtons.Right && Secilenler.Contains(d)) return;
            if ((ModifierKeys & Keys.Shift) != 0 && capa >= 0 && capa < gor.Count) { Secilenler.Clear(); for (int k = Math.Min(capa, i); k <= Math.Max(capa, i); k++) Secilenler.Add(gor[k]); }
            else if ((ModifierKeys & Keys.Control) != 0) { if (!Secilenler.Remove(d)) Secilenler.Add(d); capa = i; }
            else { Secilenler.Clear(); Secilenler.Add(d); capa = i; }
            Haber();
        }
        else if (e.Button == MouseButtons.Left)
        {
            // Çift tıkta klasör açılır; tik yalnız kutuya basınca değişir
            if (Tur == ListeTur.Tik && e.X > OkX(d) + 46 && d.Klasor && d.Cocuklar.Count > 0) { d.Acik = !d.Acik; Yenile(); }
            else Bas(d);
        }
    }
    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        int i = (e.Y - 2 + kay) / Satir;
        if (Tur == ListeTur.Secim && i >= 0 && i < gor.Count && gor[i].Klasor && e.X >= OkX(gor[i]) + 18) { gor[i].Acik = !gor[i].Acik; Yenile(); }
        else if (Tur == ListeTur.Secim && i >= 0 && i < gor.Count && CiftTik != null) CiftTik(gor[i]);
    }
    void Bas(Dugum d)
    {
        if (d.Kapali) return;
        if (Tur == ListeTur.Tik) d.Sec(d.Secim != 2);
        else if (Tur == ListeTur.Radyo) { foreach (var x in gor) x.Secim = 0; d.Secim = 2; }
        else return;
        Haber();
    }
    void Haber() { Invalidate(); if (Degisti != null) Degisti(this, EventArgs.Empty); }
    protected override bool IsInputKey(Keys k) { k &= Keys.KeyCode; return k == Keys.Up || k == Keys.Down || k == Keys.Left || k == Keys.Right || base.IsInputKey(k); }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (gor.Count > 0)
        {
            int o = odak;
            if (e.KeyCode == Keys.Down) odak = Math.Min(gor.Count - 1, odak + 1);
            else if (e.KeyCode == Keys.Up) odak = Math.Max(0, odak - 1);
            else if (odak >= 0 && odak < gor.Count && Oklu && gor[odak].Klasor && (e.KeyCode == Keys.Right || e.KeyCode == Keys.Left)) { gor[odak].Acik = e.KeyCode == Keys.Right; Yenile(); }
            else if (odak >= 0 && odak < gor.Count && e.KeyCode == Keys.Space) Bas(gor[odak]);
            if (o != odak) { Goster(odak); if (Tur == ListeTur.Secim) { Secilenler.Clear(); Secilenler.Add(gor[odak]); capa = odak; Haber(); } }
        }
        base.OnKeyDown(e);
    }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }

    // Program yönetici olarak çalıştığı için Gezgin'den sürükleme ancak eski WM_DROPFILES yoluyla gelir
    [DllImport("shell32.dll")] static extern void DragAcceptFiles(IntPtr h, bool a);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern uint DragQueryFileW(IntPtr h, uint i, StringBuilder s, int n);
    [DllImport("shell32.dll")] static extern void DragFinish(IntPtr h);
    [DllImport("user32.dll")] static extern bool ChangeWindowMessageFilterEx(IntPtr h, uint m, uint a, IntPtr c);
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (!birak || Environment.OSVersion.Platform != PlatformID.Win32NT) return;
        foreach (uint m in new uint[] { 0x233, 0x4A, 0x49 }) ChangeWindowMessageFilterEx(Handle, m, 1, IntPtr.Zero);
        DragAcceptFiles(Handle, true);
    }
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x233 && birak)
        {
            var l = new List<string>(); uint n = DragQueryFileW(m.WParam, 0xFFFFFFFF, null, 0);
            for (uint i = 0; i < n; i++) { var sb = new StringBuilder(1024); DragQueryFileW(m.WParam, i, sb, 1024); l.Add(sb.ToString()); }
            DragFinish(m.WParam);
            if (Birakildi != null && l.Count > 0) Birakildi(l.ToArray());
            return;
        }
        base.WndProc(ref m);
    }
}

class MenuRenk : ProfessionalColorTable
{
    public MenuRenk() { UseSystemColors = false; }
    static Tema t { get { return Tema.Simdi; } }
    public override Color MenuStripGradientBegin { get { return t.Yan; } }
    public override Color MenuStripGradientEnd { get { return t.Yan; } }
    public override Color ToolStripBorder { get { return t.Yan; } }
    public override Color ToolStripDropDownBackground { get { return t.Kart; } }
    public override Color ImageMarginGradientBegin { get { return t.Kart; } }
    public override Color ImageMarginGradientMiddle { get { return t.Kart; } }
    public override Color ImageMarginGradientEnd { get { return t.Kart; } }
    public override Color MenuItemSelected { get { return t.Secili; } }
    public override Color MenuItemSelectedGradientBegin { get { return t.Secili; } }
    public override Color MenuItemSelectedGradientEnd { get { return t.Secili; } }
    public override Color MenuItemPressedGradientBegin { get { return t.Kart; } }
    public override Color MenuItemPressedGradientEnd { get { return t.Kart; } }
    public override Color MenuItemBorder { get { return t.Secili; } }
    public override Color MenuBorder { get { return t.Cizgi; } }
    public override Color CheckBackground { get { return t.Vurgu; } }
    public override Color CheckSelectedBackground { get { return t.Vurgu; } }
    public override Color CheckPressedBackground { get { return t.Vurgu; } }
}

static class Logo
{
    static Stream Kaynak(string ad) { return Assembly.GetExecutingAssembly().GetManifestResourceStream(ad); }
    static Image resim;
    public static Image Al() { if (resim == null) try { resim = Image.FromStream(Kaynak("logo96.png")); } catch { } return resim; }
    public static Icon Ikon() { try { return new Icon(Kaynak("logo.ico")); } catch { return null; } }
}

// Onay / bilgi / metin sorma penceresi
class Soru : Form
{
    TextBox kutu;
    Soru(string baslik, string metin, string evet, string hayir, string girdi, bool tehlike)
    {
        var t = Tema.Simdi;
        Text = "MultibootSel"; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent; BackColor = t.Zemin; Icon = Logo.Ikon() ?? Icon;
        var fm = new Font("Segoe UI", 10.5f);
        int h = Math.Min(420, TextRenderer.MeasureText(metin, fm, new Size(470, 0), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height + 12);
        Controls.Add(new Yazi(baslik, 14f, true, tehlike ? 2 : 0) { Location = new Point(24, 20), Size = new Size(480, 30) });
        Controls.Add(new Yazi(metin, 10.5f, false, 0) { Location = new Point(25, 58), Size = new Size(480, h) });
        int y = 66 + h;
        if (girdi != null)
        {
            kutu = new TextBox { Text = girdi, Location = new Point(27, y), Width = 470, Font = new Font("Segoe UI", 11f), BackColor = t.Kart, ForeColor = t.Yazi, BorderStyle = BorderStyle.FixedSingle };
            Controls.Add(kutu); y += 42;
        }
        var e = new Dugme(evet, 0) { Size = new Size(Math.Max(120, TextRenderer.MeasureText(evet, new Font("Segoe UI", 11f, FontStyle.Bold)).Width + 36), 42), DialogResult = DialogResult.Yes };
        e.Location = new Point(504 - e.Width, y + 10); Controls.Add(e);
        if (hayir != null)
        {
            var n = new Dugme(hayir, 1) { Size = new Size(140, 42), DialogResult = DialogResult.No, Location = new Point(e.Left - 150, y + 10) };
            Controls.Add(n); CancelButton = n; if (tehlike) { AcceptButton = n; ActiveControl = n; } else AcceptButton = e;
        }
        else { AcceptButton = e; CancelButton = e; }
        ClientSize = new Size(530, y + 72);
        if (kutu != null) { ActiveControl = kutu; kutu.SelectAll(); }
    }
    public static bool Sor(IWin32Window s, string baslik, string metin, string evet, bool tehlike) { return Sor(s, baslik, metin, evet, "Vazgeç", tehlike); }
    public static bool Sor(IWin32Window s, string baslik, string metin, string evet, string hayir, bool tehlike) { using (var f = new Soru(baslik, metin, evet, hayir, null, tehlike)) return f.ShowDialog(s) == DialogResult.Yes; }
    public static void Bilgi(IWin32Window s, string baslik, string metin) { using (var f = new Soru(baslik, metin, "Tamam", null, null, false)) f.ShowDialog(s); }
    public static string Metin(IWin32Window s, string baslik, string metin, string deger) { using (var f = new Soru(baslik, metin, "Tamam", "Vazgeç", deger, false)) return f.ShowDialog(s) == DialogResult.Yes ? f.kutu.Text.Trim() : null; }
}

class Hakkinda : Form
{
    public Hakkinda()
    {
        var t = Tema.Simdi;
        Text = "Hakkında"; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent; ClientSize = new Size(340, 270); BackColor = t.Zemin; Icon = Logo.Ikon() ?? Icon;
        Controls.Add(new PictureBox { Image = Logo.Al(), SizeMode = PictureBoxSizeMode.Zoom, Size = new Size(80, 80), Location = new Point(130, 20) });
        Controls.Add(new Yazi("MultibootSel", 13f, true, 0) { TextAlign = ContentAlignment.MiddleCenter, Location = new Point(0, 108), Size = new Size(340, 28) });
        Controls.Add(new Yazi("Sürüm " + Program.Surum, 10f, false, 1) { TextAlign = ContentAlignment.MiddleCenter, Location = new Point(0, 136), Size = new Size(340, 22) });
        Controls.Add(new Yazi("Hazırlayan: Önsel Özden", 11f, true, 0) { TextAlign = ContentAlignment.MiddleCenter, Location = new Point(0, 166), Size = new Size(340, 26) });
        var b = new Dugme("Tamam", 0) { Size = new Size(110, 40), Location = new Point(115, 212), DialogResult = DialogResult.OK };
        Controls.Add(b); AcceptButton = CancelButton = b;
    }
}
