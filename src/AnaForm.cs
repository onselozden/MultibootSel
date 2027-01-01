// MultibootSel - ana pencere
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("MultibootSel")]
[assembly: AssemblyProduct("MultibootSel")]
[assembly: AssemblyCompany("Önsel Özden")]
[assembly: AssemblyCopyright("Hazırlayan: Önsel Özden © 2026")]
[assembly: AssemblyVersion("1.1.9.0")]
[assembly: AssemblyFileVersion("1.1.9.0")]

static class Program
{
    public const string Surum = "1.2 deneme";
    public static Mutex Tek;
    [STAThread]
    static void Main(string[] a)
    {
        Guncelleme.Basla();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e) { Hata(e.Exception); };
        AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e) { Hata(e.ExceptionObject as Exception); };
        Ayar.Oku();
        Tema.Simdi = Ayar.Al("tema", "siyah") == "beyaz" ? Tema.Beyaz : Tema.Siyah;
        if (a.Length > 0 && a[0] == "--kaldir") { Kurulum.Kaldir(); return; }
        bool yeni;
        Tek = new Mutex(true, "MultibootSel-tek", out yeni);
        if (!yeni) { Soru.Bilgi(null, "MultibootSel zaten açık", "Program görev çubuğunda açık duruyor."); return; }
#if !DEMO
        if (Kurulum.Kurulu && Guncelleme.Guncellendi) Kurulum.SurumYaz();
        if (!Kurulum.Kurulu && !Guncelleme.Guncellendi && Ayar.Al("kurmasor", "") != Surum)
        {
            if (Soru.Sor(null, "MultibootSel " + Surum, "Program bu bilgisayara kurulsun mu?\r\n\r\nKurarsan masaüstüne kısayol koyar.", "Kur", "Kurmadan aç", false)) { if (Kurulum.Kur(null)) return; }
            else Ayar.Koy("kurmasor", Surum);
        }
#endif
        Application.Run(new AnaForm());
    }
    static void Hata(Exception e)
    {
        Kayit.Yaz("BEKLENMEYEN: " + e);
        MessageBox.Show(e == null ? "Bilinmeyen hata" : e.Message + "\r\n\r\nAyrıntı: " + Kayit.Yol, "MultibootSel", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}

static class Ayar
{
    static readonly Dictionary<string, string> d = new Dictionary<string, string>();
    static string Yol { get { return Path.Combine(Kayit.Klasor, "ayar.txt"); } }
    static string HYol { get { return Path.Combine(Kayit.Klasor, "haric.txt"); } }
    public static void Oku() { try { foreach (var s in File.ReadAllLines(Yol, Encoding.UTF8)) { int i = s.IndexOf('='); if (i > 0) d[s.Substring(0, i)] = s.Substring(i + 1); } } catch { } }
    public static string Al(string k, string y) { string v; return d.TryGetValue(k, out v) ? v : y; }
    public static void Koy(string k, string v)
    {
        d[k] = v;
        try { Directory.CreateDirectory(Kayit.Klasor); var l = new List<string>(); foreach (var x in d) l.Add(x.Key + "=" + x.Value); File.WriteAllLines(Yol, l.ToArray(), Encoding.UTF8); } catch { }
    }
    public static string[] Haric() { try { return File.ReadAllLines(HYol, Encoding.UTF8); } catch { return new string[0]; } }
    public static void HaricYaz(List<string> l) { try { Directory.CreateDirectory(Kayit.Klasor); File.WriteAllLines(HYol, l.ToArray(), Encoding.UTF8); } catch { } }
}

static class Kurulum
{
    const string ANAHTAR = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\MultibootSel";
    static readonly string Yer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "MultibootSel");
    static string Exe { get { return Path.Combine(Yer, "MultibootSel.exe"); } }
    static string Masa { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory), "MultibootSel.lnk"); } }
    static string Menu { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), "MultibootSel.lnk"); } }
    public static bool Kurulu { get { return string.Equals(Application.ExecutablePath, Exe, StringComparison.OrdinalIgnoreCase); } }

    static void Kisayol(string yol)
    {
        Type t = Type.GetTypeFromProgID("WScript.Shell");
        object sh = Activator.CreateInstance(t);
        object k = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, sh, new object[] { yol });
        k.GetType().InvokeMember("TargetPath", BindingFlags.SetProperty, null, k, new object[] { Exe });
        k.GetType().InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, k, new object[] { Yer });
        k.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, k, null);
    }
    public static void SurumYaz() { try { using (var k = Registry.LocalMachine.OpenSubKey(ANAHTAR, true)) if (k != null) k.SetValue("DisplayVersion", Program.Surum); } catch (Exception e) { Kayit.Yaz("Sürüm kaydı: " + e.Message); } }
    public static bool Kur(IWin32Window s)
    {
        try
        {
            Directory.CreateDirectory(Yer);
            File.Copy(Application.ExecutablePath, Exe, true);
            Kisayol(Masa); Kisayol(Menu);
            using (var k = Registry.LocalMachine.CreateSubKey(ANAHTAR))
            {
                k.SetValue("DisplayName", "MultibootSel"); k.SetValue("DisplayVersion", Program.Surum); k.SetValue("Publisher", "Önsel Özden");
                k.SetValue("DisplayIcon", Exe); k.SetValue("UninstallString", "\"" + Exe + "\" --kaldir"); k.SetValue("NoModify", 1); k.SetValue("NoRepair", 1);
            }
            if (Program.Tek != null) { Program.Tek.ReleaseMutex(); Program.Tek.Close(); Program.Tek = null; }
            Process.Start(new ProcessStartInfo(Exe) { UseShellExecute = true });
            return true;
        }
        catch (Exception e)
        {
            Kayit.Yaz("Kurulum: " + e);
            Soru.Bilgi(s, "Kurulamadı", e.Message + "\r\n\r\nProgram kurulmadan açılacak.");
            return false;
        }
    }
    public static void Kaldir()
    {
        if (!Soru.Sor(null, "MultibootSel kaldırılsın mı?", "Kalıp dosyalarına dokunulmaz.", "Kaldır", true)) return;
        try { File.Delete(Masa); File.Delete(Menu); Registry.LocalMachine.DeleteSubKeyTree(ANAHTAR, false); } catch (Exception e) { Kayit.Yaz("Kaldırma: " + e.Message); }
        Process.Start(new ProcessStartInfo("cmd.exe", "/c ping -n 3 127.0.0.1 >nul & del /q \"" + Exe + "\" & rmdir /s /q \"" + Sinama.Kok + "\" & rmdir \"" + Yer + "\"") { CreateNoWindow = true, UseShellExecute = false, WorkingDirectory = Path.GetTempPath() });
    }
}

class AnaForm : Form
{
    const int X0 = 234, GEN = 862;
    readonly MenuStrip menu = new MenuStrip();
    ToolStripMenuItem miBeyaz, miSiyah;
    readonly Panel yan = new Panel(), icerik = new Panel();
    readonly Panel[] sayfa = new Panel[5];
    readonly Dugme[] sek = new Dugme[5];
    int acikSayfa = -1;
    readonly object diskKilit = new object();
    bool mesgul, kapaniyor;

    List<FlashKaynak> flashlar = new List<FlashKaynak>();
    string kalipYol; Kalip kalip; Dugum kAgac;

    // 1 kalıp al
    Yazi alAd, alBilgi, alToplam, alAlt; Dugme alSec, alBas; Liste alListe; Anahtar alWim;
    FlashKaynak alFlash; Dugum alAgac; bool wimKur;
    // 2 düzenle
    Yazi duAd, duBilgi, duYer; Dugme duSec, duAc, duGezgin, duKucult; Dugme[] duIs; Liste duListe;
    // 3 yükle
    Yazi yuAd, yuBilgi, yuUyari, yuDuzen; Dugme yuSec, yuCikar, yuBas; Liste yuListe;
    // 4 güncelle
    Yazi guAd, guBilgi, guSay, guAlt, guB2, guDurum, guAcik; Dugme guSec, guFlash, guBas, guYenile, guYon1, guYon2; Liste guListe, guKalan;
    FlashKaynak guFl;
    // 5 test
    Yazi teHiz, teHizAlt, teAlt; Dugme teHizAc, teUefi, teLegacy, teSec, teBas; Liste teListe; Anahtar teHizli, teBos; HizDurum hizDurum = HizDurum.Kapali; bool uefi = true; string iptalSoru;
    // iş ekranı
    readonly Panel pIs = new Panel(); Yazi isBaslik, isAsama, isDosya, isHiz, isYuzde; Cubuk isCubuk; Dugme isIptal, isKayit;
    Ilerleme il; DateTime isBas; long sonYap; double hiz; int isNo;
    readonly System.Windows.Forms.Timer zaman = new System.Windows.Forms.Timer { Interval = 250 }, tak = new System.Windows.Forms.Timer { Interval = 1500 };
    uint otoMesaj;

    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern uint RegisterWindowMessageW(string s);
    [DllImport("kernel32.dll")] static extern uint SetThreadExecutionState(uint f);

    public AnaForm()
    {
        Text = "MultibootSel"; Icon = Logo.Ikon() ?? Icon; ClientSize = new Size(1120, 720); StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; Font = new Font("Segoe UI", 10f);
        var mt = new ToolStripMenuItem("Tema");
        miBeyaz = new ToolStripMenuItem("Beyaz (açık)", null, delegate { TemaKoy(Tema.Beyaz, true); });
        miSiyah = new ToolStripMenuItem("Siyah (koyu)", null, delegate { TemaKoy(Tema.Siyah, true); });
        mt.DropDownItems.Add(miBeyaz); mt.DropDownItems.Add(miSiyah);
        menu.Items.Add(mt);
        menu.Items.Add(new ToolStripMenuItem("Hakkında", null, delegate { using (var h = new Hakkinda()) h.ShowDialog(this); }));
        var mk = new ToolStripMenuItem("Program");
        if (!Kurulum.Kurulu) mk.DropDownItems.Add(new ToolStripMenuItem("Bu bilgisayara kur", null, delegate { if (!mesgul) { KalipKapat(false); if (Kurulum.Kur(this)) { kapaniyor = true; Close(); } } }));
        mk.DropDownItems.Add(new ToolStripMenuItem("Kayıt dosyasını aç", null, delegate { KayitAc(); }));
        menu.Items.Add(mk);
        Guncelleme.Bagla(this, menu, () => mesgul);
        MainMenuStrip = menu; menu.Dock = DockStyle.Top; menu.Padding = new Padding(8, 3, 0, 3);

        yan.SetBounds(0, 28, 210, 692);
        yan.Controls.Add(new PictureBox { Image = Logo.Al(), SizeMode = PictureBoxSizeMode.Zoom, Location = new Point(16, 14), Size = new Size(44, 44) });
        yan.Controls.Add(new Yazi("MultibootSel", 12.5f, true, 0) { Location = new Point(66, 22), Size = new Size(140, 28) });
        string[] ad = { "Kalıp al", "Kalıbı düzenle", "Flash'a yükle", "Güncelle", "Test et" };
        for (int i = 0; i < 5; i++)
        {
            int n = i;
            sek[i] = new Dugme(ad[i], 2) { Location = new Point(12, 84 + i * 54), Size = new Size(186, 46) };
            sek[i].Click += delegate { if (!mesgul) Sayfa(n); };
            yan.Controls.Add(sek[i]);
            sayfa[i] = new Panel { Location = new Point(X0, 40), Size = new Size(GEN, 668), Visible = false };
            Controls.Add(sayfa[i]);
        }
        yan.Controls.Add(new Yazi("Önsel", 10f, true, 1) { Location = new Point(18, 652), Size = new Size(120, 24) });
        Controls.Add(yan);
        SayfaAl(); SayfaDuzenle(); SayfaYukle(); SayfaGuncelle(); SayfaTest(); IsEkrani();
        Controls.Add(menu);
        kalipYol = Ayar.Al("kalip", null);
        if (kalipYol != null && !File.Exists(kalipYol)) kalipYol = null;
        zaman.Tick += delegate { IsGoster(); };
        tak.Tick += delegate { tak.Stop(); FlashlariYenile(); };
        TemaKoy(Tema.Simdi, false);
        try { otoMesaj = RegisterWindowMessageW("QueryCancelAutoPlay"); } catch { }
        Shown += delegate { Sayfa(0); FlashlariYenile(); };
        FormClosing += Kapanis;
    }

    // ---------- yardımcılar ----------
    T Koy<T>(Control p, T c, int x, int y, int w, int h) where T : Control { c.SetBounds(x, y, w, h); p.Controls.Add(c); return c; }
    Kart KartKoy(Panel p, int y, int h) { return Koy(p, new Kart(), 0, y, GEN, h); }
    static void Durum(Yazi y, string m, int renk) { y.Renk = renk; y.Text = m; y.Invalidate(); }

    void TemaKoy(Tema t, bool kaydet)
    {
        Tema.Simdi = t; BackColor = t.Zemin; yan.BackColor = t.Yan;
        foreach (var s in sayfa) s.BackColor = t.Zemin;
        pIs.BackColor = t.Zemin;
        menu.Renderer = new ToolStripProfessionalRenderer(new MenuRenk()); menu.BackColor = t.Yan;
        foreach (ToolStripItem i_ in menu.Items) { var m = i_ as ToolStripMenuItem; if (m == null) continue; m.ForeColor = t.Yazi; foreach (ToolStripItem a in m.DropDownItems) a.ForeColor = t.Yazi; }
        miBeyaz.Checked = !t.Koyu; miSiyah.Checked = t.Koyu;
        if (kaydet) Ayar.Koy("tema", t.Koyu ? "siyah" : "beyaz");
        Invalidate(true);
    }

    // Kısa işler: arka planda çalışır, sonucu pencereye getirir
    void Arka<T>(Func<T> isi, Action<T> bitti, Action<string> hata)
    {
        var th = new Thread(delegate()
        {
            T s = default(T); Exception h = null;
            try { lock (diskKilit) s = isi(); } catch (Exception e) { h = e; if (!(e is MbsHata)) Kayit.Yaz(e.ToString()); else Kayit.Yaz(e.Message); }
            try { BeginInvoke((Action)delegate { if (kapaniyor) return; if (h == null) bitti(s); else hata(h.Message); }); } catch (InvalidOperationException) { }
        });
        th.IsBackground = true; th.Start();
    }

    ContextMenuStrip AcilirMenu()
    {
        var m = new ContextMenuStrip { Renderer = new ToolStripProfessionalRenderer(new MenuRenk()), BackColor = Tema.Simdi.Kart, ForeColor = Tema.Simdi.Yazi, Font = new Font("Segoe UI", 10.5f), ShowImageMargin = false };
        return m;
    }
    static string FlashAdi(FlashKaynak f) { return (f.Harf == null ? "" : f.Harf.Substring(0, 2) + " ") + (string.IsNullOrEmpty(f.Etiket) ? f.Disk.Ad : f.Etiket); }
    static bool Harici(DiskBilgi d) { return !d.Cikarilabilir || d.Boyut > 600L * 1000 * 1000 * 1000; }

    void FlashMenu(Dugme b, Action<FlashKaynak> sec)
    {
        var m = AcilirMenu();
        foreach (var f in flashlar)
        {
            var g = f;
            var o = new ToolStripMenuItem(FlashAdi(f) + (string.IsNullOrEmpty(f.Etiket) ? "" : "  ·  " + f.Disk.Ad) + "  ·  " + Yaz.Boyut(f.Disk.Boyut)) { ForeColor = Tema.Simdi.Yazi };
            o.Click += delegate { sec(g); };
            m.Items.Add(o);
        }
        if (flashlar.Count == 0) m.Items.Add(new ToolStripMenuItem("Takılı flash yok") { Enabled = false });
        m.Items.Add(new ToolStripSeparator());
        m.Items.Add(new ToolStripMenuItem("Listeyi yenile", null, delegate { FlashlariYenile(); }) { ForeColor = Tema.Simdi.Yazi });
        m.Show(b, new Point(0, b.Height + 2));
    }

    void FlashlariYenile()
    {
        if (mesgul) return;
        Arka(delegate
        {
#if DEMO
            return Demo.Flashlar();
#else
            var l = new List<FlashKaynak>();
            foreach (var d in DiskBilgi.UsbDiskler()) l.Add(FlashKaynak.Al(d));
            return l;
#endif
        }, delegate(List<FlashKaynak> l)
        {
            if (mesgul) return;
            flashlar = l;
            var eski = alFlash; alFlash = Ayni(l, alFlash);
            if (alFlash == null) alFlash = l.Find(delegate(FlashKaynak f) { return f.Sorun == null; }) ?? (l.Count > 0 ? l[0] : null);
            if (alAgac == null || eski == null || alFlash == null || !eski.Disk.AyniMi(alFlash.Disk) || eski.Harf != alFlash.Harf) AlTara(); else AlYaz();
            YuDoldur(); TeDoldur();
            var g = Ayni(l, guFl); bool deg = (g == null) != (guFl == null) || g == null;
            guFl = g ?? l.Find(delegate(FlashKaynak f) { return f.Sorun == null; });
            if (deg && acikSayfa == 3) Karsilastir();
        }, delegate(string h) { alAd.Text = "Flash'lar okunamadı"; Durum(alBilgi, h, 4); });
    }
    static FlashKaynak Ayni(List<FlashKaynak> l, FlashKaynak e)
    {
        if (e == null) return null;
        return l.Find(delegate(FlashKaynak f) { return f.Disk.AyniMi(e.Disk) && f.Harf == e.Harf && (f.Y == null) == (e.Y == null) && (f.Y == null || f.Y.Imza == e.Y.Imza); });
    }

    void Sayfa(int n)
    {
        acikSayfa = n;
        for (int i = 0; i < 5; i++) { sek[i].Secik = i == n; sek[i].Invalidate(); sayfa[i].Visible = i == n; }
        KalipYaz();
        if ((n == 2 || n == 3) && kalip == null && kalipYol != null) KalipAc();
        else if (n == 4) { TeDoldur(); TeHizBak(); }
        else if (n == 3) Karsilastir();
        else if (n == 2) YuDoldur();
    }

    // ---------- 1: kalıp al ----------
    void SayfaAl()
    {
        var p = sayfa[0];
        Koy(p, new Yazi("Flash'tan kalıp al", 16f, true, 0), 0, 0, 500, 34);
        var k = KartKoy(p, 44, 68);
        alAd = Koy(k, new Yazi("Flash aranıyor…", 11f, true, 0), 16, 11, 620, 24);
        alBilgi = Koy(k, new Yazi("", 9.5f, false, 1), 16, 36, 660, 22);
        alSec = Koy(k, new Dugme("Flash değiştir", 1), GEN - 160, 14, 144, 40);
        alSec.Click += delegate { FlashMenu(alSec, delegate(FlashKaynak f) { alFlash = f; AlTara(); }); };
        Koy(p, new Yazi("Kalıba girecekleri tikle. Klasörün içine girmek için okuna bas.", 9.5f, false, 1), 2, 122, 480, 26);
        alWim = Koy(p, new Anahtar("Windows kurulum WIM'lerini alma"), GEN - 284, 119, 284, 30);
        alWim.Checked = Ayar.Al("wimsiz", "1") == "1";
        alWim.CheckedChanged += delegate { Ayar.Koy("wimsiz", alWim.Checked ? "1" : "0"); if (alAgac != null) { Motor.WimSec(alAgac, !alWim.Checked); AlYaz(); alListe.Yenile(); } };
        alListe = Koy(p, new Liste(ListeTur.Tik, false), 0, 154, GEN, 434);
        alListe.Degisti += delegate { AlYaz(); };
        alToplam = Koy(p, new Yazi("", 16f, true, 0), 0, 600, 560, 32);
        alAlt = Koy(p, new Yazi("", 9.5f, false, 1), 1, 634, 600, 24);
        alBas = Koy(p, new Dugme("Kalıp al", 0), GEN - 170, 606, 170, 50); alBas.Enabled = false;
        alBas.Click += delegate { AlBasla(); };
    }

    void AlTara()
    {
        alAgac = null; alListe.Yukle(null); alBas.Enabled = false; alToplam.Text = ""; alAlt.Text = "";
        var f = alFlash;
        if (f == null) { alAd.Text = "Takılı flash yok"; Durum(alBilgi, "Multiboot flash'ını tak, kendiliğinden görünür.", 1); alListe.BosMetin = "Flash bekleniyor"; alListe.Invalidate(); return; }
        alAd.Text = FlashAdi(f);
        if (f.Sorun != null) { Durum(alBilgi, f.Sorun, 2); alListe.BosMetin = "Bu flash'tan kalıp alınamaz"; alListe.Invalidate(); return; }
        int kucuk = f.Y.Bolumler.Count - 1;
        Durum(alBilgi, f.Disk.Ad + " · " + Yaz.Boyut(f.Disk.Boyut) + " · NTFS" + (kucuk > 0 ? " + " + kucuk + " küçük açılış bölümü" : "") + " · MBR", 1);
        alListe.BosMetin = "Dosyalar okunuyor…"; alListe.Invalidate();
        var hatalar = new List<string>();
        Arka(delegate
        {
#if DEMO
            return Demo.Agac();
#else
            return Dosya.Tara(f.Harf, null, hatalar);
#endif
        }, delegate(Dugum d)
        {
            if (f != alFlash) return;
            alAgac = d; alAgac.Etiket = hatalar;
            foreach (var h in Ayar.Haric()) { var x = d.Bul(h); if (x != null) x.Sec(false); }
            if (alWim.Checked) Motor.WimSec(d, false);
            alListe.Yukle(d); AlYaz();
        }, delegate(string h) { Durum(alBilgi, h, 4); alListe.BosMetin = "Okunamadı"; alListe.Invalidate(); });
    }

    static bool Gerekli(string ad)
    {
        foreach (var g in new[] { "boot", "efi", "bootmgr", "bootmgr.efi", "grub", "grub2", "bcd", "grldr", "menu.lst", "bootnxt" }) if (string.Equals(ad, g, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }
    void AlYaz()
    {
        if (alAgac == null) return;
        Notla(alAgac, "alınmayacak");
        long t = alAgac.SeciliBoyut();
        alToplam.Text = "Kalıp: " + Yaz.Boyut(t);
        long[] boy = { 16, 32, 64, 128, 256, 512 }; string s = "";
        foreach (var b in boy) if (Dosya.Gereken(alAgac) < b * 1000 * 1000 * 1000 * 96 / 100) { s = b + "'lik flash'a sığar · "; break; }
        Durum(alAlt, s + "Flash'a dokunulmaz, sadece okunur", 1);
        alBas.Enabled = t > 0;
        alListe.Invalidate();
    }
    void Notla(Dugum d, string yok)
    {
        foreach (var c in d.Cocuklar)
        {
            bool ust = c.Ust.Ad == null;
            c.NotRenk = 0; c.Not = c.Secim == 0 ? yok : c.Secim == 1 ? "bir kısmı " + yok : "";
            if (ust && c.Secim != 2 && Gerekli(c.Ad)) { c.Not = c.Secim == 0 ? "açılış için gerekli!" : "açılış klasörü, bir kısmı eksik"; c.NotRenk = 1; }
            if (c.Klasor) Notla(c, yok);
        }
    }
    string EksikAcilis(Dugum a)
    {
        var l = new List<string>();
        foreach (var c in a.Cocuklar) if (c.Secim != 2 && Gerekli(c.Ad)) l.Add(c.Ad);
        return l.Count == 0 ? null : string.Join(", ", l.ToArray());
    }

    void AlBasla()
    {
        if (mesgul || alAgac == null) return;
        var h = (List<string>)alAgac.Etiket;
        if (h != null && h.Count > 0 && !Soru.Sor(this, "Okunamayan yerler var", "Bunlar kalıba girmeyecek:\r\n" + Kisalt(h), "Yine de devam et", true)) return;
        string e = EksikAcilis(alAgac);
        if (e != null && !Soru.Sor(this, "Açılış dosyaları eksik", e + " tam seçili değil. Bu kalıpla hazırlanan flash açılmayabilir.", "Yine de devam et", true)) return;
        string yol;
        using (var d = new SaveFileDialog { Title = "Kalıp nereye kaydedilsin?", Filter = "Kalıp dosyası (*.vhdx)|*.vhdx", FileName = kalipYol != null ? Path.GetFileName(kalipYol) : (alFlash.Etiket.Length > 0 ? alFlash.Etiket : "Multiboot") + ".vhdx", InitialDirectory = kalipYol != null ? Path.GetDirectoryName(kalipYol) : "" })
        {
            if (d.ShowDialog(this) != DialogResult.OK) return;
            yol = d.FileName;
        }
        var har = new List<string>(); alAgac.Haricler(har); Ayar.HaricYaz(har);
        if (string.Equals(yol, kalipYol, StringComparison.OrdinalIgnoreCase) && !KalipKapat(true)) return;
        var f = alFlash; var a = alAgac;
        Is("Kalıp alınıyor", delegate(Ilerleme i)
        {
            Motor.KalipAl(f, a, yol, i);
            return "Kalıp hazır: " + Path.GetFileName(yol) + "\r\nDosya boyutu " + Yaz.Boyut(new FileInfo(yol).Length);
        }, delegate { KalipKapat(true); KalipSecildi(yol); Sayfa(1); });
    }
    static string Kisalt(List<string> l) { return l.Count <= 8 ? string.Join("\r\n", l.ToArray()) : string.Join("\r\n", l.GetRange(0, 8).ToArray()) + "\r\n… ve " + (l.Count - 8) + " tane daha"; }

    // ---------- kalıp dosyası ----------
    void KalipSecildi(string yol) { kalipYol = yol; Ayar.Koy("kalip", yol); KalipYaz(); TeDoldur(); }
    void KalipSec()
    {
        if (mesgul) return;
        using (var d = new OpenFileDialog { Title = "Kalıp seç", Filter = "Kalıp dosyası (*.vhdx)|*.vhdx" })
        {
            if (kalipYol != null) d.InitialDirectory = Path.GetDirectoryName(kalipYol);
            if (d.ShowDialog(this) != DialogResult.OK) return;
            if (!KalipKapat(true)) return;
            KalipSecildi(d.FileName);
            if (acikSayfa != 4) KalipAc();
        }
    }
    bool aciliyor;
    void KalipAc()
    {
        if (aciliyor || kalip != null || kalipYol == null) return;
        aciliyor = true; KalipYaz();
        string y = kalipYol;
        Arka(delegate
        {
#if DEMO
            kAgac = Demo.Agac(); kAgac.Bul("SDI").Ust.Cocuklar.RemoveAll(delegate(Dugum x) { return x.Ad == "SDI" || x.Ad == "Programlar" || Dosya.Cop(x.Ad); });
            return new Kalip { Yol = y, Harf = "K:\\" };
#else
            var k = Kalip.Ac(y);
            try { kAgac = Dosya.Tara(k.Harf, null, null); } catch { k.Dispose(); throw; }
            return k;
#endif
        }, delegate(Kalip k)
        {
            aciliyor = false; kalip = k; KalipYaz(); duListe.Yukle(kAgac); YuDoldur();
            if (acikSayfa == 3) Karsilastir();
        }, delegate(string h) { aciliyor = false; KalipYaz(); Durum(duBilgi, h, 4); Durum(yuBilgi, h, 4); Durum(guBilgi, h, 4); });
    }
    bool KalipKapat(bool sor)
    {
        if (kalip == null) return true;
        var k = kalip;
        lock (diskKilit)
        {
#if !DEMO
            if (sor && k.Kullanimda() && !Soru.Sor(this, "Kalıp kullanımda", "Kalıbın içindeki bir dosya ya da klasör başka bir pencerede açık. Kopyalama sürüyorsa bekle.", "Yine de kapat", true)) return false;
            Cursor = Cursors.WaitCursor;
            k.Dispose();
            Cursor = Cursors.Default;
#endif
        }
        kalip = null; kAgac = null; duListe.Yukle(null); KalipYaz(); YuDoldur();
        return true;
    }
    void KalipYaz()
    {
        bool var = kalipYol != null, ac = kalip != null;
        string ad = var ? Path.GetFileName(kalipYol) : "Kalıp seçilmedi", bilgi;
        if (!var) bilgi = "Önce \"Kalıp al\" ya da var olan bir kalıbı seç";
        else
        {
            long b = 0; try { b = new FileInfo(kalipYol).Length; } catch { }
#if DEMO
            b = 13100000000;
#endif
            bilgi = Path.GetDirectoryName(kalipYol) + " · dosya " + Yaz.Boyut(b) + (aciliyor ? " · açılıyor…" : ac ? " · açık (" + kalip.Harf.Substring(0, 2) + ")" : " · kapalı");
        }
        foreach (var y in new[] { duAd, yuAd }) y.Text = ad;
        foreach (var y in new[] { duBilgi, yuBilgi }) Durum(y, bilgi, ac ? 3 : 1);
        duAc.Enabled = var && !aciliyor; duAc.Text = ac ? "Kalıbı kapat" : "Kalıbı aç";
        duGezgin.Enabled = ac; duKucult.Enabled = var && !aciliyor;
        duListe.BosMetin = aciliyor ? "Kalıp açılıyor…" : ac ? "Kalıp boş. Dosyaları buraya sürükle." : var ? "Dosyaları görmek için \"Kalıbı aç\"a bas" : "Kalıp seçilmedi";
        duListe.Invalidate();
        DuDugmeler();
        guAd.Text = ad;
        yuCikar.Enabled = ac;
    }

    // ---------- 2: kalıbı düzenle ----------
    void SayfaDuzenle()
    {
        var p = sayfa[1];
        Koy(p, new Yazi("Kalıbı düzenle", 16f, true, 0), 0, 0, 500, 34);
        var k = KartKoy(p, 44, 68);
        duAd = Koy(k, new Yazi("", 11f, true, 0), 16, 11, 500, 24);
        duBilgi = Koy(k, new Yazi("", 9.5f, false, 1), 16, 36, 540, 22);
        duSec = Koy(k, new Dugme("Kalıp seç", 1), GEN - 284, 14, 124, 40); duSec.Click += delegate { KalipSec(); };
        duAc = Koy(k, new Dugme("Kalıbı aç", 0), GEN - 152, 14, 136, 40);
        duAc.Click += delegate { if (mesgul) return; if (kalip == null) KalipAc(); else KalipKapat(true); };
        string[] ad = { "Dosya ekle", "Klasör ekle", "Yeni klasör", "Adlandır", "Dışarı al", "Sil" };
        Action[] isler = { DosyaEkle, KlasorEkle, YeniKlasor, Adlandir, DisariAl, Sil };
        duIs = new Dugme[6];
        for (int i = 0; i < 6; i++)
        {
            var f = isler[i];
            duIs[i] = Koy(p, new Dugme(ad[i], 1), i * 122, 124, 114, 38);
            duIs[i].Click += delegate { if (!mesgul && kalip != null) f(); };
        }
        duListe = Koy(p, new Liste(ListeTur.Secim, true), 0, 200, GEN, 398);
        duListe.Degisti += delegate { DuDugmeler(); };
        duListe.Birakildi += delegate(string[] l) { if (!mesgul && kalip != null) Ekle(l); };
        duListe.KeyDown += delegate(object s, KeyEventArgs e) { if (mesgul || kalip == null) return; if (e.KeyCode == Keys.Delete && duIs[5].Enabled) Sil(); if (e.KeyCode == Keys.F2 && duIs[3].Enabled) Adlandir(); if (e.KeyCode == Keys.F5) DuYenile(); };
        duYer = Koy(p, new Yazi("", 9.5f, false, 1), 2, 170, GEN, 24);
        duGezgin = Koy(p, new Dugme("Klasörü aç", 1), GEN - 126, 124, 126, 38);
        duGezgin.Click += delegate { if (kalip != null) try { Process.Start("explorer.exe", kalip.Harf); } catch (Exception e) { Soru.Bilgi(this, "Açılamadı", e.Message); } };
        Koy(p, new Yazi("Değişiklikler hemen kalıba yazılır, ayrıca kaydetmek gerekmez.", 9.5f, false, 1), 1, 618, 480, 24);
        duKucult = Koy(p, new Dugme("Kalıbı küçült", 1), GEN - 150, 608, 150, 42);
        duKucult.Click += delegate
        {
            if (mesgul || kalipYol == null) return;
            if (!Soru.Sor(this, "Kalıp küçültülsün mü?", "Sildiğin dosyalardan kalan boş yer dosyadan atılır. Bittiğinde eski dosyanın yerine geçer, içindekiler aynı kalır.", "Küçült", false)) return;
            if (!KalipKapat(true)) return;
            string y = kalipYol;
            Is("Kalıp küçültülüyor", delegate(Ilerleme i) { return "Kalıp küçültüldü: " + Motor.Kucult(y, i); }, delegate { KalipYaz(); });
        };
    }
    Dugum Hedef()
    {
        if (duListe.Secilenler.Count == 0) return kAgac;
        var d = duListe.Secilenler[0]; return d.Klasor ? d : d.Ust;
    }
    void DuDugmeler()
    {
        bool ac = kalip != null && kAgac != null; int n = duListe.Secilenler.Count;
        for (int i = 0; i < 3; i++) duIs[i].Enabled = ac;
        duIs[3].Enabled = ac && n == 1; duIs[4].Enabled = duIs[5].Enabled = ac && n > 0;
        duYer.Text = !ac ? "" : "Eklenecek yer: " + (Hedef().Ad == null ? "ana dizin" : Hedef().Yol) + "   ·   Gezgin'den sürükleyip de bırakabilirsin";
    }
    string KYol(Dugum d) { return d.Ad == null ? kalip.Harf.TrimEnd('\\') : kalip.Harf + d.Yol; }
    void DuYenile()
    {
        var acik = new List<string>(); Aciklar(kAgac, acik);
        var k = kalip;
        Arka(delegate { return Dosya.Tara(k.Harf, null, null); }, delegate(Dugum d)
        {
            if (kalip != k) return;
            foreach (var a in acik) { var x = d.Bul(a); if (x != null) x.Acik = true; }
            kAgac = d; duListe.Yukle(d); KalipYaz(); YuDoldur();
        }, delegate(string h) { Durum(duBilgi, h, 4); });
    }
    static void Aciklar(Dugum d, List<string> l) { if (d == null || d.Cocuklar == null) return; foreach (var c in d.Cocuklar) if (c.Klasor && c.Acik) { l.Add(c.Yol); Aciklar(c, l); } }

    void DosyaEkle() { using (var d = new OpenFileDialog { Title = "Kalıba eklenecek dosyalar", Multiselect = true, Filter = "Tüm dosyalar (*.*)|*.*", DereferenceLinks = false }) if (d.ShowDialog(this) == DialogResult.OK) Ekle(d.FileNames); }
    void KlasorEkle() { using (var d = new FolderBrowserDialog { Description = "Kalıba eklenecek klasör", ShowNewFolderButton = false }) if (d.ShowDialog(this) == DialogResult.OK) Ekle(new[] { d.SelectedPath }); }
    void Ekle(string[] yollar)
    {
        var h = Hedef(); if (h.Ad != null) h.Acik = true;
        string yer = KYol(h);
        foreach (var y in yollar) if (y.StartsWith(kalip.Harf, StringComparison.OrdinalIgnoreCase) || y.Length <= 3) { Soru.Bilgi(this, "Eklenemez", "Kalıbın kendisi ya da bütün bir sürücü eklenemez."); return; }
        var var = new List<string>();
        foreach (var y in yollar) if (Dosya.Var(yer + "\\" + Path.GetFileName(y))) var.Add(Path.GetFileName(y));
        if (var.Count > 0 && !Soru.Sor(this, "Aynı adda dosya var", Kisalt(var) + "\r\n\r\nYenisiyle değiştirilsin mi? Klasörlerin içindeki diğer dosyalar yerinde kalır.", "Değiştir", false)) return;
        string kap = kalipYol;
        Is("Kalıba ekleniyor", delegate(Ilerleme i)
        {
            Kopyala(yollar, yer, i, kap);
            return yollar.Length == 1 ? Path.GetFileName(yollar[0]) + " kalıba eklendi." : yollar.Length + " öğe kalıba eklendi.";
        }, DuYenile);
    }
    // Hem ekleme hem dışarı alma için
    static void Kopyala(string[] yollar, string yer, Ilerleme i, string kalipDosyasi)
    {
        i.Asama = "Dosyalar okunuyor";
        var agac = new Dugum[yollar.Length]; long top = 0;
        for (int n = 0; n < yollar.Length; n++)
        {
            if (Directory.Exists(yollar[n]))
            {
                var hata = new List<string>(); agac[n] = Dosya.Tara(yollar[n], i, hata);
                if (hata.Count > 0) throw new MbsHata("Okunamayan yer var:\r\n" + Kisalt(hata));
                top += agac[n].SeciliBoyut();
            }
            else top += new FileInfo(yollar[n]).Length;
        }
        i.Toplam = top;
        long bos = new DriveInfo(Path.GetPathRoot(kalipDosyasi ?? yer)).AvailableFreeSpace;
        if (bos < top + (100 << 20)) throw new MbsHata("Diskte yer yok: " + Yaz.Boyut(top) + " gerekiyor, " + Yaz.Boyut(bos) + " boş.");
        i.Asama = "Kopyalanıyor";
        for (int n = 0; n < yollar.Length; n++)
        {
            string h = yer.TrimEnd('\\') + "\\" + Path.GetFileName(yollar[n].TrimEnd('\\'));
            if (agac[n] == null) Dosya.Kopyala(yollar[n], h, new FileInfo(yollar[n]).Length, i);
            else { Dosya.KlasorYap(h); Dosya.AgacKopyala(yollar[n], agac[n], h, i); }
        }
    }
    static bool AdUygun(string a) { return a != null && a.Length > 0 && a.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 && a.Trim('.', ' ').Length > 0; }
    void YeniKlasor()
    {
        string a = Soru.Metin(this, "Yeni klasör", "Klasörün adı:", "Yeni klasör"); if (a == null) return;
        var h = Hedef(); Dene(delegate { if (!AdUygun(a)) throw new MbsHata("Bu ad kullanılamaz."); Dosya.KlasorYap(KYol(h) + "\\" + a); h.Acik = true; });
    }
    void Adlandir()
    {
        var d = duListe.Secilenler[0];
        string a = Soru.Metin(this, "Yeniden adlandır", d.Yol, d.Ad); if (a == null || a == d.Ad) return;
        Dene(delegate { if (!AdUygun(a)) throw new MbsHata("Bu ad kullanılamaz."); Dosya.Adlandir(KYol(d), KYol(d.Ust) + "\\" + a); });
    }
    void Dene(Action a) { try { a(); } catch (MbsHata e) { Soru.Bilgi(this, "Olmadı", e.Message); } DuYenile(); }
    List<Dugum> EnUstler()
    {
        var l = new List<Dugum>();
        foreach (var d in duListe.Secilenler) { bool ic = false; for (var u = d.Ust; u != null; u = u.Ust) if (duListe.Secilenler.Contains(u)) ic = true; if (!ic) l.Add(d); }
        return l;
    }
    void Sil()
    {
        var l = EnUstler(); var ad = new List<string>(); bool g = false;
        foreach (var d in l) { ad.Add(d.Yol + "  (" + Yaz.Boyut(d.Boyut) + ")"); if (d.Ust.Ad == null && Gerekli(d.Ad)) g = true; }
        if (!Soru.Sor(this, "Kalıptan silinsin mi?", Kisalt(ad) + (g ? "\r\n\r\nBunlar açılış için gerekli, silinirse flash açılmayabilir." : "") + "\r\n\r\nGeri Dönüşüm Kutusu'na gitmez.", "Sil", true)) return;
        var y = new List<string>(); foreach (var d in l) y.Add(KYol(d));
        Is("Siliniyor", delegate(Ilerleme i) { foreach (var x in y) { i.Bak(); i.Dosya = x.Substring(3); Dosya.Sil(x); } return null; }, DuYenile);
    }
    void DisariAl()
    {
        string yer;
        using (var d = new FolderBrowserDialog { Description = "Nereye kopyalansın?" }) { if (d.ShowDialog(this) != DialogResult.OK) return; yer = d.SelectedPath; }
        var y = new List<string>(); var var = new List<string>();
        foreach (var d in EnUstler()) { y.Add(KYol(d)); if (Dosya.Var(yer.TrimEnd('\\') + "\\" + d.Ad)) var.Add(d.Ad); }
        if (var.Count > 0 && !Soru.Sor(this, "Aynı adda dosya var", Kisalt(var) + "\r\n\r\nYenisiyle değiştirilsin mi?", "Değiştir", false)) return;
        Is("Dışarı kopyalanıyor", delegate(Ilerleme i) { Kopyala(y.ToArray(), yer, i, null); return "Kopyalandı: " + yer; }, null);
    }

    // ---------- 3: flash'a yükle ----------
    void SayfaYukle()
    {
        var p = sayfa[2];
        Koy(p, new Yazi("Flash'a yükle", 16f, true, 0), 0, 0, 500, 34);
        var k = KartKoy(p, 44, 68);
        yuAd = Koy(k, new Yazi("", 11f, true, 0), 16, 11, 500, 24);
        yuBilgi = Koy(k, new Yazi("", 9.5f, false, 1), 16, 36, 540, 22);
        yuCikar = Koy(k, new Dugme("Klasör çıkar", 1), GEN - 284, 14, 136, 40); yuCikar.Click += delegate { KlasorCikar(); };
        yuSec = Koy(k, new Dugme("Kalıp seç", 1), GEN - 140, 14, 124, 40); yuSec.Click += delegate { KalipSec(); };
        Koy(p, new Yazi("Hangi flash'a yüklensin? Sadece USB diskler görünür.", 9.5f, false, 1), 2, 124, 600, 24);
        yuListe = Koy(p, new Liste(ListeTur.Radyo, false) { Satir = 56 }, 0, 152, GEN, 290);
        yuListe.Degisti += delegate { YuYaz(); };
        Koy(p, new Yazi("Yükleyince flash böyle olacak", 9.5f, false, 1), 2, 456, 400, 24);
        var kd = KartKoy(p, 484, 52);
        yuDuzen = Koy(kd, new Yazi("", 10.5f, true, 0), 16, 14, GEN - 32, 26);
        yuUyari = Koy(p, new Yazi("", 10.5f, true, 2), 1, 606, 640, 48);
        yuBas = Koy(p, new Dugme("Flash'a yükle", 0), GEN - 180, 606, 180, 50);
        yuBas.Click += delegate { YuBasla(); };
    }
    void YuDoldur()
    {
        var eski = YuSecili();
        var k = new Dugum { Klasor = true, Cocuklar = new List<Dugum>() };
        foreach (var f in flashlar)
        {
            var d = new Dugum { Ad = FlashAdi(f) + (string.IsNullOrEmpty(f.Etiket) ? "" : "   ·   " + f.Disk.Ad), Ust = k, Secim = 0, Etiket = f, Sag = Yaz.Boyut(f.Disk.Boyut) };
            if (kalip != null && kAgac != null)
            {
#if DEMO
                long ek = f.Disk.Boyut < 10L << 30 ? 5000000000 : 0;
#else
                long ek = f.Disk.Sektor != 512 ? long.MaxValue : Motor.Eksik(kalip.Y, kAgac, f.Disk);
                if (DiskBilgi.HarfinDiski(kalipYol) == f.Disk.No) ek = -1;
#endif
                d.Not = ek == -1 ? "kalıp dosyası bunun içinde" : ek == long.MaxValue ? "desteklenmiyor" : ek > 0 ? Yaz.Boyut(ek) + " eksik" : Harici(f.Disk) ? "Flash değil, harici disk!" : "Sığıyor";
                d.Kapali = ek != 0; d.NotRenk = ek != 0 || Harici(f.Disk) ? 1 : 2;
            }
            else d.Kapali = true;
            if (eski != null && !d.Kapali && f.Disk.AyniMi(eski.Disk)) d.Secim = 2;
            k.Cocuklar.Add(d);
        }
        yuListe.BosMetin = "Takılı flash yok. Tak, kendiliğinden görünür.";
        yuListe.Yukle(k); YuYaz();
    }
    FlashKaynak YuSecili() { if (yuListe.Kok != null) foreach (var c in yuListe.Kok.Cocuklar) if (c.Secim == 2) return (FlashKaynak)c.Etiket; return null; }
    void YuYaz()
    {
        var f = YuSecili(); yuBas.Enabled = f != null && kalip != null;
        if (f == null) { yuDuzen.Text = kalip == null ? "Önce kalıp seç" : "Yukarıdan flash seç"; yuUyari.Text = ""; return; }
#if DEMO
        yuDuzen.Text = "MultiBOOTEFIv7 · NTFS · 28,6 GB     +     Açılış bölümü · 4,0 MB";
#else
        try
        {
            var y = kalip.Y.Uyarla(f.Disk.Boyut, 1 << 20); var sb = new StringBuilder();
            sb.Append(kalip.Y.Etiket + " · NTFS · " + Yaz.Boyut((long)y.Ana.Adet * 512));
            foreach (var b in y.Bolumler) if (!b.Ana) sb.Append("     +     Açılış bölümü · " + Yaz.Boyut((long)b.Adet * 512));
            yuDuzen.Text = sb.ToString();
        }
        catch (MbsHata e) { yuDuzen.Text = e.Message; yuBas.Enabled = false; }
#endif
        string h = kAgac == null ? null : EksikAcilis(kAgac);
        yuUyari.Text = FlashAdi(f) + " içindeki her şey silinecek.\r\nBaşlamadan önce bir kez daha sorulur.";
    }
    void KlasorCikar()
    {
        if (kAgac == null || mesgul) return;
        using (var f = new Form { Text = "MultibootSel", ClientSize = new Size(700, 560), FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, ShowInTaskbar = false, StartPosition = FormStartPosition.CenterParent, BackColor = Tema.Simdi.Zemin, Icon = Icon })
        {
            Koy(f, new Yazi("Bu yüklemede flash'a gidecekler", 14f, true, 0), 20, 16, 560, 30);
            Koy(f, new Yazi("Tikini kaldırdıkların bu flash'a yazılmaz, kalıpta kalır.", 9.5f, false, 1), 21, 48, 560, 24);
            var l = Koy(f, new Liste(ListeTur.Tik, false), 20, 80, 660, 408);
            Notla(kAgac, "yazılmayacak");
            l.Yukle(kAgac); l.Degisti += delegate { Notla(kAgac, "yazılmayacak"); l.Invalidate(); };
            var b = Koy(f, new Dugme("Tamam", 0), 560, 504, 120, 42); b.DialogResult = DialogResult.OK; f.AcceptButton = f.CancelButton = b;
            f.ShowDialog(this);
            foreach (var n in kAgac.Cocuklar) Temizle(n);
        }
        YuDoldur();
    }
    static void Temizle(Dugum d) { d.Not = ""; if (d.Cocuklar != null) foreach (var c in d.Cocuklar) Temizle(c); }
    void YuBasla()
    {
        var f = YuSecili(); if (f == null || kalip == null || mesgul) return;
        string e = EksikAcilis(kAgac);
        if (e != null && !Soru.Sor(this, "Açılış dosyaları eksik", e + " tam seçili değil. Flash açılmayabilir.", "Yine de devam et", true)) return;
        string ne = FlashAdi(f) + (string.IsNullOrEmpty(f.Etiket) ? "" : "  ·  " + f.Disk.Ad) + "  ·  " + Yaz.Boyut(f.Disk.Boyut);
        if (Harici(f.Disk))
        {
            string c = Soru.Metin(this, "Bu bir flash değil, harici disk olabilir", ne + "\r\n\r\nİçindeki HER ŞEY silinecek ve geri getirilemez. Eminsen kutuya SİL yaz.", "");
            if (c == null || (c.ToUpperInvariant() != "SIL" && c.ToUpper(new System.Globalization.CultureInfo("tr-TR")) != "SİL")) return;
        }
        else if (!Soru.Sor(this, "Flash silinsin mi?", ne + "\r\n\r\nİçindeki HER ŞEY silinecek ve geri getirilemez.", "Sil ve yükle", true)) return;
        var k = kalip; var a = kAgac;
        Is("Flash'a yükleniyor", delegate(Ilerleme i) { string h = Motor.Yukle(k, a, f.Disk, i); return "Flash hazır (" + h.Substring(0, 2) + ")\r\nSDI, programlar ve Windows'ları şimdi üstüne kopyalayabilirsin."; }, null);
    }

    // ---------- 4: güncelle ----------
    void SayfaGuncelle()
    {
        var p = sayfa[3];
        Koy(p, new Yazi("Güncelle", 16f, true, 0), 0, 0, 500, 34);
        var k = KartKoy(p, 44, 68);
        guAd = Koy(k, new Yazi("", 11f, true, 0), 16, 11, 470, 24);
        guBilgi = Koy(k, new Yazi("", 9.5f, false, 1), 16, 36, 470, 22);
        guSec = Koy(k, new Dugme("Kalıp seç", 1), GEN - 374, 14, 112, 40); guSec.Click += delegate { KalipSec(); };
        guFlash = Koy(k, new Dugme("Flash değiştir", 1), GEN - 254, 14, 132, 40);
        guFlash.Click += delegate { if (!mesgul) FlashMenu(guFlash, delegate(FlashKaynak f) { guFl = f; Karsilastir(); }); };
        guYenile = Koy(k, new Dugme("Yenile", 1), GEN - 114, 14, 98, 40); guYenile.Click += delegate { if (!mesgul) Karsilastir(); };
        guDurum = Koy(p, new Yazi("", 12.5f, true, 0), 1, 122, 480, 28);
        guAcik = Koy(p, new Yazi("", 9.5f, false, 1), 2, 150, 480, 22);
        guYon1 = Koy(p, new Dugme("Kalıp → Flash", 1), GEN - 316, 126, 154, 40); guYon1.Click += delegate { YonSec(true); };
        guYon2 = Koy(p, new Dugme("Flash → Kalıp", 1), GEN - 154, 126, 154, 40); guYon2.Click += delegate { YonSec(false); };
        guListe = Koy(p, new Liste(ListeTur.Tik, false) { Satir = 38 }, 0, 180, GEN, 240);
        guListe.Degisti += delegate { GuYaz(); };
        guB2 = Koy(p, new Yazi("", 9.5f, false, 1), 2, 430, 700, 22);
        guKalan = Koy(p, new Liste(ListeTur.Duz, false) { Satir = 34 }, 0, 454, GEN, 138);
        guSay = Koy(p, new Yazi("", 16f, true, 0), 0, 602, 640, 32);
        guAlt = Koy(p, new Yazi("", 9.5f, false, 1), 1, 636, 640, 24);
        guBas = Koy(p, new Dugme("Güncelle", 0), GEN - 190, 606, 190, 50); guBas.Enabled = false;
        guBas.Click += delegate { GuBasla(); };
        guYon1.Enabled = guYon2.Enabled = false;
    }
    int karNo; Kiyas kiyas; bool flasha = true;
    void Karsilastir()
    {
        int no = ++karNo;
        kiyas = null; guListe.Yukle(null); guKalan.Yukle(null); guBas.Enabled = guYon1.Enabled = guYon2.Enabled = false; guYon1.Secik = guYon2.Secik = false;
        guSay.Text = guAlt.Text = guB2.Text = guAcik.Text = ""; guKalan.BosMetin = guListe.BosMetin = ""; Durum(guDurum, "", 0);
        if (kalip == null) { Durum(guBilgi, aciliyor ? "Kalıp açılıyor…" : kalipYol == null ? "Önce kalıp seç" : "Kalıp kapalı", 1); return; }
        if (guFl == null) { Durum(guBilgi, "Takılı flash yok. Tak, kendiliğinden görünür.", 1); return; }
        var k = kalip; var f = guFl;
#if !DEMO
        string neden;
        if (!Motor.Guncellenebilir(k, f, out neden)) { Durum(guBilgi, FlashAdi(f) + ": " + neden, 2); guListe.BosMetin = "Bu flash kalıpla karşılaştırılamaz. Önce \"Flash'a yükle\" ile hazırla."; guListe.Invalidate(); return; }
#endif
        Durum(guBilgi, FlashAdi(f) + " · " + Yaz.Boyut(f.Disk.Boyut), 1); Durum(guDurum, "Karşılaştırılıyor…", 1); guListe.BosMetin = "Karşılaştırılıyor…"; guListe.Invalidate();
        Arka(delegate
        {
#if DEMO
            return Demo.Kiyas();
#else
            return Motor.Kiyasla(k, f, new Ilerleme());
#endif
        }, delegate(Kiyas s)
        {
            if (no != karNo) return;
            kiyas = s; string a = null;
            if (s.Ayni) { Durum(guDurum, "İkisi de güncel", 3); a = "Yazılacak bir fark yok."; }
            else if (s.FlashYeni > 0 && s.KalipYeni > 0) { Durum(guDurum, "İkisinde de yeni dosyalar var", 2); a = "Flash'ta " + s.FlashYeni + ", kalıpta " + s.KalipYeni + " dosya daha yeni. Önce biri, sonra öbürü yazılır."; }
            else if (s.FlashYeni > 0) { Durum(guDurum, "Flash daha güncel", 2); a = s.FlashYeni + " dosya flash'ta daha yeni. Kalıba yazılacak."; }
            else if (s.KalipYeni > 0) { Durum(guDurum, "Kalıp daha güncel", 3); a = s.KalipYeni + " dosya kalıpta daha yeni. Flash'a yazılacak."; }
            else if (s.FlashaDogru) { Durum(guDurum, "Flash'ta eksik dosyalar var", 3); a = "Kalıpta olup flash'ta olmayanlar yazılacak."; }
            else { Durum(guDurum, "Flash'ta yeni dosyalar var", 2); a = "Kalıpta olmayan yeni dosyalar kalıba yazılacak."; }
            guAcik.Text = a;
            guYon1.Enabled = guYon2.Enabled = true;
            YonSec(s.FlashaDogru);
        }, delegate(string h) { if (no != karNo) return; Durum(guDurum, "Karşılaştırılamadı", 4); Durum(guBilgi, h.Replace("\r\n", " "), 4); guListe.BosMetin = "Karşılaştırılamadı"; guListe.Invalidate(); });
    }
    void YonSec(bool fl)
    {
        if (kiyas == null || mesgul) return;
        flasha = fl; guYon1.Secik = fl; guYon2.Secik = !fl; guYon1.Tur = fl ? 0 : 1; guYon2.Tur = fl ? 1 : 0; guYon1.Invalidate(); guYon2.Invalidate();
        var a = new Dugum { Klasor = true, Cocuklar = new List<Dugum>() };
        foreach (var x in fl ? kiyas.FlashaYaz : kiyas.KalibaYaz)
            a.Cocuklar.Add(new Dugum { Ad = x.Yol, Ust = a, Boyut = x.Boyut, Etiket = x, Secim = x.Tikli ? 2 : 0, Not = x.Not ?? "", NotRenk = x.Eskitir || x.Tur == FarkTur.Silinmis ? 1 : x.Tur == FarkTur.Degisti ? 3 : x.Tikli ? 2 : 0 });
        guListe.BosMetin = fl ? "Kalıpta flash'a yazılacak bir şey yok." : "Flash'ta kalıba yazılacak bir şey yok."; guListe.Yukle(a);
        var b = new Dugum { Klasor = true, Cocuklar = new List<Dugum>() };
        if (fl) foreach (var x in kiyas.Kalanlar) b.Cocuklar.Add(new Dugum { Ad = x.Yol, Ust = b, Boyut = x.Boyut, Not = "Yerinde kalır", NotRenk = 2 });
        // Kalıba yazarken alt liste gereksiz: üst liste büyür
        guB2.Visible = guKalan.Visible = fl; guListe.Height = fl ? 240 : 412;
        guB2.Text = "Dokunulmayacaklar (yalnız flash'ta olanlar)";
        guKalan.BosMetin = "Flash'ta kalıp dışında bir şey yok"; guKalan.Yukle(b); guListe.Yenile();
        guAlt.Text = fl ? "Flash biçimlendirilmez, kalıba dokunulmaz" : "Flash'a dokunulmaz, sadece okunur";
        guBas.Text = fl ? "Flash'ı güncelle" : "Kalıbı güncelle"; guBas.Invalidate();
        GuYaz();
    }
    List<Fark> GuSecili() { var l = new List<Fark>(); if (guListe.Kok != null) foreach (var c in guListe.Kok.Cocuklar) if (c.Secim == 2) l.Add((Fark)c.Etiket); return l; }
    void GuYaz()
    {
        int yaz = 0, sil = 0; long t = 0;
        foreach (var x in GuSecili()) if (x.Tur == FarkTur.Silinmis) sil++; else { yaz++; t += x.Boyut; }
        guSay.Text = yaz + sil == 0 ? "" : (yaz > 0 ? yaz + " öğe, " + Yaz.Boyut(t) + (flasha ? " flash'a" : " kalıba") + " yazılacak" : "") + (yaz > 0 && sil > 0 ? " · " : "") + (sil > 0 ? sil + " dosya silinecek" : "");
        guBas.Enabled = yaz + sil > 0;
    }
    void GuBasla()
    {
        var l = GuSecili(); if (l.Count == 0 || kalip == null || mesgul) return;
        bool fl = flasha; string yer = fl ? "flash" : "kalıp";
        var es = new List<string>(); var si = new List<string>();
        foreach (var x in l) { if (x.Eskitir) es.Add(x.Yol + "   (" + x.Not + ")"); if (x.Tur == FarkTur.Silinmis) si.Add(x.Yol); }
        if (es.Count > 0 && !Soru.Sor(this, "Yeni dosyanın üstüne eskisi yazılacak", Kisalt(es) + "\r\n\r\nBunların " + (fl ? "flash'taki" : "kalıptaki") + " hali daha yeni. Yine de eskisiyle değiştirilsin mi?", "Eskisini yaz", true)) return;
        if (si.Count > 0 && !Soru.Sor(this, si.Count + " dosya " + (fl ? "flash'tan" : "kalıptan") + " silinecek", Kisalt(si), "Devam et", true)) return;
        var k = kalip; var f = guFl;
        if (fl) Is("Flash güncelleniyor", delegate(Ilerleme i) { Motor.Guncelle(k, f, l, i); return "Flash güncellendi (" + f.Harf.Substring(0, 2) + ")\r\n" + l.Count + " öğe işlendi."; }, Karsilastir);
        else Is("Kalıp güncelleniyor", delegate(Ilerleme i) { Motor.KalibiGuncelle(k, f, l, i); return "Kalıp güncellendi: " + Path.GetFileName(k.Yol) + "\r\n" + l.Count + " öğe işlendi."; }, delegate { DuYenile(); Karsilastir(); });
    }

    // ---------- 5: test et ----------
    void SayfaTest()
    {
        var p = sayfa[4];
        Koy(p, new Yazi("Test et", 16f, true, 0), 0, 0, 500, 34);
        var k = KartKoy(p, 44, 68);
        teHiz = Koy(k, new Yazi("Hızlandırma denetleniyor…", 11f, true, 0), 16, 11, 620, 24);
        teHizAlt = Koy(k, new Yazi("", 9.5f, false, 1), 16, 36, 620, 22);
        teHizAc = Koy(k, new Dugme("Hızlandırmayı aç", 0), GEN - 196, 14, 180, 40); teHizAc.Visible = false; teHizAc.Click += delegate { TeHizAc(); };
        Koy(p, new Yazi("Hangisi açılsın? Kalıp ya da takılı flash, ikisine de yazılmaz.", 9.5f, false, 1), 2, 128, 600, 24);
        teSec = Koy(p, new Dugme("Kalıp seç", 1), GEN - 124, 118, 124, 36); teSec.Click += delegate { KalipSec(); };
        teListe = Koy(p, new Liste(ListeTur.Radyo, false) { Satir = 56 }, 0, 162, GEN, 236);
        teListe.Degisti += delegate { teBas.Enabled = TeSecili() != null; };
        Koy(p, new Yazi("Açılış türü", 9.5f, false, 1), 2, 418, 200, 24);
        teUefi = Koy(p, new Dugme("UEFI", 0), 0, 444, 140, 42); teUefi.Click += delegate { TeTur(true); };
        teLegacy = Koy(p, new Dugme("Legacy", 1), 150, 444, 140, 42); teLegacy.Click += delegate { TeTur(false); };
        teHizli = Koy(p, new Anahtar("Hızlandırma"), 340, 420, 400, 30); teHizli.Checked = Ayar.Al("testhizli", "1") == "1";
        teHizli.CheckedChanged += delegate { Ayar.Koy("testhizli", teHizli.Checked ? "1" : "0"); };
        teBos = Koy(p, new Anahtar("Boş 64 GB sanal disk tak (kurulum ekranı için)"), 340, 456, 460, 30); teBos.Checked = Ayar.Al("testbos", "1") == "1";
        teBos.CheckedChanged += delegate { Ayar.Koy("testbos", teBos.Checked ? "1" : "0"); };
        teAlt = Koy(p, new Yazi("Test sırasında yazılanlar pencere kapanınca silinir.\r\nBu bilgisayarın kendi diskleri içeride görünmez.", 9.5f, false, 1), 1, 608, 620, 48);
        teBas = Koy(p, new Dugme("Testi başlat", 0), GEN - 180, 606, 180, 50); teBas.Enabled = false; teBas.Click += delegate { TeBasla(); };
        TeTur(Ayar.Al("testuefi", "1") == "1");
    }
    void TeTur(bool u) { uefi = u; Ayar.Koy("testuefi", u ? "1" : "0"); teUefi.Tur = u ? 0 : 1; teLegacy.Tur = u ? 1 : 0; teUefi.Invalidate(); teLegacy.Invalidate(); }
    object TeSecili() { if (teListe.Kok != null) foreach (var c in teListe.Kok.Cocuklar) if (c.Secim == 2) return c.Etiket; return null; }
    void TeDoldur()
    {
        var eski = TeSecili(); var k = new Dugum { Klasor = true, Cocuklar = new List<Dugum>() };
        if (kalipYol != null)
        {
            long b = 0; try { b = new FileInfo(kalipYol).Length; } catch (Exception) { }
            k.Cocuklar.Add(new Dugum { Ad = "Kalıp   ·   " + Path.GetFileName(kalipYol), Ust = k, Secim = eski is string ? 2 : 0, Etiket = kalipYol, Sag = Yaz.Boyut(b) });
        }
        foreach (var f in flashlar)
        {
            var ef = eski as FlashKaynak;
            k.Cocuklar.Add(new Dugum { Ad = "Flash " + FlashAdi(f) + (string.IsNullOrEmpty(f.Etiket) ? "" : "   ·   " + f.Disk.Ad), Ust = k, Secim = ef != null && f.Disk.AyniMi(ef.Disk) ? 2 : 0, Etiket = f, Sag = Yaz.Boyut(f.Disk.Boyut), Kapali = f.Disk.Sektor != 512, Not = f.Disk.Sektor != 512 ? "desteklenmiyor" : "", NotRenk = 1 });
        }
        if (k.Cocuklar.Count > 0 && !k.Cocuklar.Exists(delegate(Dugum d) { return d.Secim == 2; }) && !k.Cocuklar[0].Kapali) k.Cocuklar[0].Secim = 2;
        teListe.BosMetin = "Kalıp seç ya da flash'ını tak."; teListe.Yukle(k); teBas.Enabled = TeSecili() != null;
    }
    void TeHizBak()
    {
#if DEMO
        TeHizYaz(HizDurum.Acik);
#else
        ThreadPool.QueueUserWorkItem(delegate { HizDurum h = HizDurum.Kapali; try { h = Sinama.Hiz(); } catch (Exception e) { Kayit.Yaz("Hızlandırma: " + e.Message); } try { BeginInvoke((Action)delegate { TeHizYaz(h); }); } catch (InvalidOperationException) { } });
#endif
    }
    void TeHizYaz(HizDurum h)
    {
        hizDurum = h; teHizAc.Visible = h == HizDurum.Kapali; teHizli.Enabled = h == HizDurum.Acik;
        if (h == HizDurum.Acik) { Durum(teHiz, "Hızlandırma açık", 3); Durum(teHizAlt, "Sanal bilgisayar gerçek işlemciyi kullanır.", 1); }
        else if (h == HizDurum.BiosKapali) { Durum(teHiz, "Sanallaştırma BIOS'ta kapalı", 2); Durum(teHizAlt, "BIOS'tan Intel VT-x ya da AMD SVM'yi aç. Açmadan test çok yavaş olur.", 1); }
        else if (h == HizDurum.Bekliyor) { Durum(teHiz, "Hızlandırma için yeniden başlat", 2); Durum(teHizAlt, "Özellik açık ama henüz çalışmıyor.", 1); }
        else { Durum(teHiz, "Hızlandırma kapalı", 2); Durum(teHizAlt, "Açmadan test çok yavaş olur. Bir kez yeniden başlatmak gerekir.", 1); }
    }
    void TeHizAc()
    {
        if (mesgul || !Soru.Sor(this, "Hızlandırma açılsın mı?", "Windows'un \"Windows Hipervizör Platformu\" özelliği açılır ve bilgisayarı yeniden başlatman gerekir.\r\n\r\nBu bilgisayarda VMware ya da VirtualBox kullanıyorsan eski sürümleri bundan sonra yavaşlayabilir ya da açılmayabilir.", "Aç", false)) return;
        iptalSoru = null;
        Is("Hızlandırma açılıyor", delegate(Ilerleme i) { Sinama.HizAc(i); return null; }, delegate
        {
            if (!Soru.Sor(this, "Yeniden başlatılsın mı?", "Hızlandırma, bilgisayar yeniden başlayınca çalışır. Açık işlerin varsa önce kaydet.", "Yeniden başlat", "Sonra", true)) return;
            if (!KalipKapat(true)) return;
            try { Process.Start(new ProcessStartInfo("shutdown.exe", "/r /t 5") { UseShellExecute = false, CreateNoWindow = true }); } catch (Exception e) { Soru.Bilgi(this, "Olmadı", e.Message); }
        });
    }
    void TeBasla()
    {
        var s = TeSecili(); if (s == null || mesgul) return;
        bool hizli = hizDurum == HizDurum.Acik && teHizli.Checked, u = uefi, bos = teBos.Checked; var f = s as FlashKaynak; string yol = s as string;
        if (!hizli && !Soru.Sor(this, "Hızlandırma olmadan açılsın mı?", "Menü açılır ama PE ve Windows kurulum ekranı çok yavaş gelir, bazıları hiç açılmayabilir.", "Yine de aç", false)) return;
        if (yol != null) { if (!File.Exists(yol)) { Soru.Bilgi(this, "Kalıp bulunamadı", yol); return; } if (!KalipKapat(true)) return; } // kalıp Windows'ta takılıyken okunamaz
        iptalSoru = "Sanal bilgisayar kapatılır. Kalıp ve flash olduğu gibi kalır.";
        Is("Test", delegate(Ilerleme i)
        {
            if (!Sinama.Hazir) { Sinama.Getir(Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "qemu.zip"), i); i.Toplam = 0; }
            if (f != null)
            {
                if (!f.Disk.AyniMi(DiskBilgi.Al(f.Disk.No))) throw new MbsHata("Flash çıkarılmış ya da değişmiş. Yeniden seç.");
                foreach (var b in Birim.Hepsi(f.Disk.No)) b.Bosalt();
            }
            Sinama.Calistir(Sinama.Arg(f != null ? f.Disk.Yol : yol, f == null, u, hizli, bos), i);
            return null;
        }, null);
    }

    // ---------- iş ekranı ----------
    void IsEkrani()
    {
        pIs.SetBounds(X0, 40, GEN, 668); pIs.Visible = false;
        isBaslik = Koy(pIs, new Yazi("", 18f, true, 0), 0, 150, GEN, 40);
        isAsama = Koy(pIs, new Yazi("", 11f, false, 0), 1, 200, GEN - 120, 100);
        isYuzde = Koy(pIs, new Yazi("", 16f, true, 0) { TextAlign = ContentAlignment.MiddleRight }, GEN - 110, 194, 110, 34);
        isCubuk = Koy(pIs, new Cubuk(), 0, 306, GEN, 14);
        isDosya = Koy(pIs, new Yazi("", 9.5f, false, 1), 1, 332, GEN, 24);
        isHiz = Koy(pIs, new Yazi("", 9.5f, false, 1), 1, 358, GEN, 24);
        isIptal = Koy(pIs, new Dugme("İptal", 1), 0, 410, 150, 46);
        isIptal.Click += delegate
        {
            if (!mesgul) { pIs.Visible = false; for (int i = 0; i < 5; i++) sek[i].Enabled = true; Sayfa(acikSayfa); FlashlariYenile(); return; }
            if (Soru.Sor(this, "İptal edilsin mi?", iptalSoru ?? "Yarım kalan iş kullanılamaz.", "İptal et", "Devam etsin", true) && mesgul) { il.Iptal = true; isIptal.Enabled = false; }
        };
        isKayit = Koy(pIs, new Dugme("Kayıt dosyası", 1), 162, 410, 150, 46); isKayit.Click += delegate { KayitAc(); };
        Controls.Add(pIs);
    }
    void KayitAc() { try { if (File.Exists(Kayit.Yol)) Process.Start("notepad.exe", "\"" + Kayit.Yol + "\""); else Soru.Bilgi(this, "Kayıt yok", "Henüz kayıt tutulmadı."); } catch (Exception e) { Soru.Bilgi(this, "Açılamadı", e.Message); } }

    // Uzun işler. sonuc null dönerse ekran kendiliğinden kapanır.
    void Is(string baslik, Func<Ilerleme, string> isi, Action tamam)
    {
        if (baslik != "Test") iptalSoru = null;
        mesgul = true; il = new Ilerleme(); int no = ++isNo; isBas = DateTime.UtcNow; sonYap = 0; hiz = 0;
        for (int i = 0; i < 5; i++) { sek[i].Enabled = false; sayfa[i].Visible = false; }
        Durum(isBaslik, baslik, 0); isAsama.Text = "Hazırlanıyor"; isDosya.Text = isHiz.Text = isYuzde.Text = ""; isCubuk.Deger = 0; isCubuk.Visible = true;
        isIptal.Text = "İptal"; isIptal.Tur = 1; isIptal.Enabled = true; isKayit.Visible = false; pIs.Visible = true; pIs.BringToFront();
        zaman.Start();
        var ben = il;
        var th = new Thread(delegate()
        {
            string s = null; Exception h = null;
            if (Environment.OSVersion.Platform == PlatformID.Win32NT) SetThreadExecutionState(0x80000001);
            try { lock (diskKilit) s = isi(ben); } catch (Exception e) { h = e; Kayit.Yaz(e is MbsHata ? "HATA: " + e.Message : e.ToString()); }
            try { BeginInvoke((Action)delegate { IsBitti(s, h, tamam); }); } catch (InvalidOperationException) { }
        });
        th.IsBackground = true; th.Start();
    }
    void IsGoster()
    {
        if (!mesgul) return;
        isAsama.Text = il.Asama; isDosya.Text = il.Dosya;
        long y = Interlocked.Read(ref il.Yapilan), t = il.Toplam;
        double anlik = (y - sonYap) / 0.25; sonYap = y;
        hiz = hiz == 0 ? anlik : hiz * 0.94 + anlik * 0.06;
        if (t <= 0) { isCubuk.Deger = 0; isYuzde.Text = isHiz.Text = ""; }
        else
        {
            isCubuk.Deger = (double)y / t; isYuzde.Text = "%" + Math.Min(100, y * 100 / t);
            string k = "";
            if (hiz > 100000 && y < t && (DateTime.UtcNow - isBas).TotalSeconds > 5) { var s = TimeSpan.FromSeconds((t - y) / hiz); k = "  ·  yaklaşık " + (s.TotalMinutes >= 1 ? Math.Ceiling(s.TotalMinutes) + " dakika" : Math.Ceiling(s.TotalSeconds) + " saniye") + " kaldı"; }
            isHiz.Text = Yaz.Boyut(y) + " / " + Yaz.Boyut(t) + (hiz > 100000 ? "  ·  " + Yaz.Boyut((long)hiz) + "/sn" : "") + k;
        }
    }
    void IsBitti(string s, Exception h, Action tamam)
    {
        zaman.Stop(); mesgul = false;
        isDosya.Text = isHiz.Text = isYuzde.Text = ""; isCubuk.Visible = false; isIptal.Enabled = true; isIptal.Text = "Tamam"; isIptal.Tur = 0; isIptal.Invalidate();
        if (h == null && s == null) { isIptal.PerformClick(); if (tamam != null) tamam(); return; }
        if (h == null) { Durum(isBaslik, "Bitti", 3); isAsama.Text = s; }
        else if (h is IptalHata) { Durum(isBaslik, "İptal edildi", 2); isAsama.Text = iptalSoru != null ? "" : "Flash'a yükleme sırasında iptal ettiysen flash yarım kaldı, yeniden yüklemen gerekir."; }
        else { Durum(isBaslik, "Olmadı", 4); isAsama.Text = h.Message; isKayit.Visible = true; }
        isIptal.Focus();
        if (tamam != null && h == null) { int n = isNo; EventHandler g = null; g = delegate { isIptal.Click -= g; if (n == isNo) tamam(); }; isIptal.Click += g; }
        if (!ContainsFocus) try { System.Media.SystemSounds.Asterisk.Play(); } catch { }
    }

    // ---------- pencere ----------
    void Kapanis(object s, FormClosingEventArgs e)
    {
        if (mesgul)
        {
            e.Cancel = true;
            Soru.Bilgi(this, "İşlem sürüyor", "Bitmeden kapatma. Durdurmak istersen önce İptal'e bas.");
            return;
        }
        if (!KalipKapat(e.CloseReason == CloseReason.UserClosing && !kapaniyor)) { e.Cancel = true; return; }
        kapaniyor = true;
    }
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x219) { tak.Stop(); tak.Start(); }
        if (otoMesaj != 0 && m.Msg == (int)otoMesaj && mesgul) { m.Result = (IntPtr)1; return; } // Gezgin'in "biçimlendir" penceresi çıkmasın
        base.WndProc(ref m);
    }

#if DEMO
    public void DemoYon() { YonSec(true); }
    public void DemoSayfa(int n) { kalipYol = @"E:\MultibootGuncel\Multiboot 7.3.vhdx"; Sayfa(n); }
#endif
}
