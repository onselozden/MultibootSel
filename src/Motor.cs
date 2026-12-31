// MultibootSel - iş katmanı: dosya ağacı, kopyalama, kalıp alma, yükleme, güncelleme
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

class Ilerleme
{
    public long Toplam, Yapilan;
    public volatile string Asama = "", Dosya = "";
    public volatile bool Iptal;
    public void Bak() { if (Iptal) throw new IptalHata(); }
}

class Dugum
{
    public string Ad;
    public bool Klasor, Acik, Gizli;
    public long Boyut, Zaman;
    public uint Oznitelik;
    public Dugum Ust;
    public List<Dugum> Cocuklar;
    public int Secim = 2;           // 0 yok, 1 kısmen, 2 tam
    public string Not = "", Sag;    // ekranda gösterilen ek bilgi
    public int NotRenk;             // 0 soluk, 1 turuncu, 2 yeşil, 3 mavi
    public bool Kapali;             // seçilemez
    public object Etiket;

    public string Yol { get { return Ust == null || Ust.Ad == null ? Ad : Ust.Yol + "\\" + Ad; } }

    public void Sec(bool v)
    {
        Alta(v ? 2 : 0);
        for (var u = Ust; u != null; u = u.Ust)
        {
            bool hep = true, hic = true;
            foreach (var c in u.Cocuklar) { if (c.Secim != 2) hep = false; if (c.Secim != 0) hic = false; }
            u.Secim = hep ? 2 : hic ? 0 : 1;
        }
    }
    void Alta(int s) { Secim = s; if (Cocuklar != null) foreach (var c in Cocuklar) c.Alta(s); }
    public long SeciliBoyut()
    {
        if (!Klasor) return Secim == 0 ? 0 : Boyut;
        long t = 0; foreach (var c in Cocuklar) t += c.SeciliBoyut(); return t;
    }
    public void SeciliDosyalar(List<Dugum> l)
    {
        if (!Klasor) { if (Ad != null && Secim != 0) l.Add(this); return; }
        foreach (var c in Cocuklar) c.SeciliDosyalar(l);
    }
    public void SeciliKlasorler(List<Dugum> l)
    {
        if (!Klasor || Secim == 0) return;
        if (Ad != null) l.Add(this);
        foreach (var c in Cocuklar) c.SeciliKlasorler(l);
    }
    // Tamamı dışarıda bırakılanların en üstleri
    public void Haricler(List<string> l)
    {
        if (Ad != null && Secim == 0) { l.Add(Yol); return; }
        if (Cocuklar != null) foreach (var c in Cocuklar) c.Haricler(l);
    }
    public Dugum Bul(string yol)
    {
        Dugum d = this;
        foreach (var p in yol.Split('\\'))
        {
            if (d.Cocuklar == null) return null;
            d = d.Cocuklar.Find(delegate(Dugum c) { return string.Equals(c.Ad, p, StringComparison.OrdinalIgnoreCase); });
            if (d == null) return null;
        }
        return d;
    }
}

static class Dosya
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct Bulgu
    {
        public uint Oz; public uint O1, O2, E1, E2, Y1, Y2; public uint BoyUst, BoyAlt, R0, R1;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string Ad;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 14)] public string Kisa;
    }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern IntPtr FindFirstFileW(string yol, out Bulgu b);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool FindNextFileW(IntPtr h, out Bulgu b);
    [DllImport("kernel32.dll")]
    static extern bool FindClose(IntPtr h);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool CreateDirectoryW(string yol, IntPtr sd);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool RemoveDirectoryW(string yol);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool DeleteFileW(string yol);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool MoveFileExW(string a, string b, uint f);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool SetFileAttributesW(string yol, uint a);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern uint GetFileAttributesW(string yol);
    delegate uint KopyaGeri(long toplam, long yapilan, long a, long b, uint c, uint neden, IntPtr h1, IntPtr h2, IntPtr veri);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool CopyFileExW(string a, string b, KopyaGeri g, IntPtr veri, IntPtr iptal, uint bayrak);

    public static string Uzun(string y) { return y.StartsWith(@"\\") ? (y.StartsWith(@"\\?\") ? y : @"\\?\UNC\" + y.Substring(2)) : @"\\?\" + y; }
    static MbsHata Hata(string ne, string yol)
    {
        int e = Marshal.GetLastWin32Error();
        return new MbsHata(ne + ": " + yol + "\r\n" + (e == 32 ? "Dosya başka bir programda açık." : W.Mesaj(e)));
    }

    public const string Liste = "MultibootSel.dat";
    public static bool Cop(string ad)
    {
        return string.Equals(ad, "System Volume Information", StringComparison.OrdinalIgnoreCase) || string.Equals(ad, "$RECYCLE.BIN", StringComparison.OrdinalIgnoreCase);
    }

    // kok: "K:\" ya da klasör. Okunamayan klasörler hatalar listesine yazılır.
    public static Dugum Tara(string kok, Ilerleme il, List<string> hatalar)
    {
        var d = new Dugum { Ad = null, Klasor = true, Cocuklar = new List<Dugum>(), Acik = true };
        Ic(kok.TrimEnd('\\'), d, il, hatalar);
        foreach (var c in d.Cocuklar.ToArray())
        {
            if (string.Equals(c.Ad, Liste, StringComparison.OrdinalIgnoreCase)) { d.Cocuklar.Remove(c); d.Boyut -= c.Boyut; }
            else if (Cop(c.Ad)) c.Sec(false);
        }
        return d;
    }

    static void Ic(string yol, Dugum d, Ilerleme il, List<string> hatalar)
    {
        Bulgu b;
        IntPtr h = FindFirstFileW(Uzun(yol) + "\\*", out b);
        if (h == new IntPtr(-1))
        {
            int e = Marshal.GetLastWin32Error();
            if (e != 2 && hatalar != null && !(d.Ust != null && d.Ust.Ad == null && Cop(d.Ad))) hatalar.Add(yol + ": " + W.Mesaj(e));
            return;
        }
        try
        {
            do
            {
                if (il != null) il.Bak();
                if (b.Ad == "." || b.Ad == "..") continue;
                bool kl = (b.Oz & 0x10) != 0;
                if ((b.Oz & 0x400) != 0 && kl) { if (hatalar != null) hatalar.Add(yol + "\\" + b.Ad + ": bağlantı klasörü, atlandı"); continue; }
                var c = new Dugum
                {
                    Ad = b.Ad, Klasor = kl, Ust = d, Oznitelik = b.Oz & 0x27, Gizli = (b.Oz & 6) != 0,
                    Boyut = kl ? 0 : ((long)b.BoyUst << 32) | b.BoyAlt, Zaman = ((long)b.Y2 << 32) | b.Y1
                };
                if (kl) c.Cocuklar = new List<Dugum>();
                d.Cocuklar.Add(c);
            } while (FindNextFileW(h, out b));
        }
        finally { FindClose(h); }
        d.Cocuklar.Sort(delegate(Dugum p, Dugum q) { return p.Klasor != q.Klasor ? (p.Klasor ? -1 : 1) : string.Compare(p.Ad, q.Ad, StringComparison.CurrentCultureIgnoreCase); });
        foreach (var c in d.Cocuklar)
        {
            if (c.Klasor) Ic(yol + "\\" + c.Ad, c, il, hatalar);
            d.Boyut += c.Boyut;
        }
    }

    public static bool Var(string y) { return GetFileAttributesW(Uzun(y)) != 0xFFFFFFFF; }

    public static void KlasorYap(string y)
    {
        if (CreateDirectoryW(Uzun(y), IntPtr.Zero)) return;
        if (Marshal.GetLastWin32Error() == 183 && Directory.Exists(y)) return;
        if (Var(y) && (GetFileAttributesW(Uzun(y)) & 0x10) != 0) return;
        throw Hata("Klasör oluşturulamadı", y);
    }
    public static void Oznitelik(string y, uint a) { SetFileAttributesW(Uzun(y), a == 0 ? 0x80u : a); }

    // Tek dosya kopyalar. Var olanın üzerine önce geçici adla yazar (yer varsa), yarım kalırsa eskisi bozulmaz.
    public static void Kopyala(string a, string b, long boyut, Ilerleme il)
    {
        il.Bak();
        il.Dosya = b.Length > 3 ? b.Substring(3) : b;
        string hedef = b;
        bool var = Var(b);
        if (var)
        {
            if (!SetFileAttributesW(Uzun(b), 0x80) && Marshal.GetLastWin32Error() == 5) { IzinAl(b); Oznitelik(b, 0); }
            long bos, x, y2;
            if (W.GetDiskFreeSpaceExW(Path.GetPathRoot(b), out bos, out x, out y2) && bos > boyut + (8 << 20)) hedef = b + ".mbsyeni";
        }
        long onceki = 0;
        KopyaGeri g = delegate(long t, long y, long p, long q, uint s, uint n, IntPtr h1, IntPtr h2, IntPtr v)
        {
            Interlocked.Add(ref il.Yapilan, y - onceki); onceki = y;
            return il.Iptal ? 1u : 0u;
        };
        bool ok = CopyFileExW(Uzun(a), Uzun(hedef), g, IntPtr.Zero, IntPtr.Zero, boyut > 64L << 20 ? 0x1000u : 0u);
        int e = Marshal.GetLastWin32Error();
        GC.KeepAlive(g);
        if (!ok)
        {
            if (hedef != b) DeleteFileW(Uzun(hedef));
            if (il.Iptal || e == 1235) throw new IptalHata();
            throw new MbsHata("Kopyalanamadı: " + a + "\r\n" + (e == 112 ? "Hedefte yer kalmadı." : W.Mesaj(e)));
        }
        if (hedef != b && !MoveFileExW(Uzun(hedef), Uzun(b), 1 | 8))
        {
            var h = Hata("Eski dosyanın yerine konamadı", b);
            Oznitelik(hedef, 0); DeleteFileW(Uzun(hedef));
            throw h;
        }
        Interlocked.Add(ref il.Yapilan, boyut - onceki);
    }

    // bootmgr gibi dosyalar bcdboot ile gelmişse sahibi TrustedInstaller olur, yönetici bile değiştiremez
    static void IzinAl(string y)
    {
        string c, sys = Environment.SystemDirectory;
        Kayit.Yaz("İzin alınıyor: " + y);
        DiskIsi.Calistir(Path.Combine(sys, "takeown.exe"), "/f \"" + y + "\" /a", null, 60, out c);
        DiskIsi.Calistir(Path.Combine(sys, "icacls.exe"), "\"" + y + "\" /grant *S-1-5-32-544:F", null, 60, out c);
    }

    public static void Sil(string y)
    {
        uint a = GetFileAttributesW(Uzun(y));
        if (a == 0xFFFFFFFF) return;
        if (!SetFileAttributesW(Uzun(y), 0x80) && Marshal.GetLastWin32Error() == 5) { IzinAl(y); Oznitelik(y, 0); }
        if ((a & 0x10) == 0) { if (!DeleteFileW(Uzun(y))) throw Hata("Silinemedi", y); return; }
        if ((a & 0x400) == 0)
        {
            var d = new Dugum { Klasor = true, Cocuklar = new List<Dugum>() };
            Ic(y, d, null, null);
            foreach (var c in d.Cocuklar) Sil(y + "\\" + c.Ad);
        }
        if (!RemoveDirectoryW(Uzun(y))) throw Hata("Silinemedi", y);
    }

    public static void Adlandir(string a, string b) { if (!MoveFileExW(Uzun(a), Uzun(b), 0)) throw Hata("Adı değiştirilemedi", a); }

    // Ağaçtaki tikli her şeyi kopyalar
    public static void AgacKopyala(string kaynak, Dugum agac, string hedef, Ilerleme il)
    {
        kaynak = kaynak.TrimEnd('\\'); hedef = hedef.TrimEnd('\\');
        var kl = new List<Dugum>(); var ds = new List<Dugum>();
        agac.SeciliKlasorler(kl); agac.SeciliDosyalar(ds);
        foreach (var k in kl) KlasorYap(hedef + "\\" + k.Yol);
        foreach (var d in ds) Kopyala(kaynak + "\\" + d.Yol, hedef + "\\" + d.Yol, d.Boyut, il);
        // Klasörün gizli/sistem özellikleri en son: kopyalama sırasında engel olmasın
        foreach (var k in kl) if (k.Oznitelik != 0) Oznitelik(hedef + "\\" + k.Yol, k.Oznitelik);
    }

    // Kopyadan sonra hedefi tarayıp eksik/yanlış boyutlu dosya var mı bakar
    public static void Denetle(Dugum agac, string hedef, Ilerleme il)
    {
        var ds = new List<Dugum>(); agac.SeciliDosyalar(ds);
        var h = Tara(hedef, il, null);
        foreach (var d in ds)
        {
            var k = h.Bul(d.Yol);
            if (k == null || k.Boyut != d.Boyut) throw new MbsHata("Kontrolde sorun çıktı: " + d.Yol + (k == null ? " eksik." : " boyutu tutmuyor."));
        }
    }

    // NTFS'te kaplayacağı yaklaşık yer
    public static long Gereken(Dugum agac)
    {
        var ds = new List<Dugum>(); var kl = new List<Dugum>();
        agac.SeciliDosyalar(ds); agac.SeciliKlasorler(kl);
        long t = 150L << 20;
        foreach (var d in ds) t += (d.Boyut + 4095) / 4096 * 4096 + 1536;
        return t + kl.Count * 5120L;
    }
}

enum FarkTur { Yeni, Degisti, Silinmis }
class Fark { public string Yol; public FarkTur Tur; public long Boyut; public Dugum Kaynak; public bool FlashYeni;
    public Dugum Flash;         // flash'taki karşılığı (varsa)
    public string Not;          // ekranda gösterilecek ek bilgi
    public bool Tikli = true, Eskitir;  // Eskitir: hedefteki dosya daha yeni, yazılırsa eskisi gelir
}

// İki yönlü karşılaştırma sonucu
class Kiyas
{
    public List<Fark> FlashaYaz = new List<Fark>(), KalibaYaz = new List<Fark>();
    public List<Dugum> Kalanlar = new List<Dugum>();
    public int FlashYeni, KalipYeni;    // değişen dosyalardan kaçı hangi tarafta daha yeni
    public bool FlashaDogru = true;     // önerilen yön
    public bool Ayni;                   // yazmaya değer bir fark yok
}

class Kalip : IDisposable
{
    public string Yol, Harf;
    public Yerlesim Y;
    SanalDisk sd;
    Birim birim;
    public long DiskBoyut { get { return sd.Disk.Boyut; } }

    public static void YerUygun(string yol)
    {
        string kok = Path.GetPathRoot(Path.GetFullPath(yol));
        if (kok.StartsWith(@"\\") || new DriveInfo(kok).DriveType == DriveType.Network)
            throw new MbsHata("Kalıp dosyası bu bilgisayardaki bir diskte durmalı, ağ sürücüsünde olmaz.");
    }

    public static Kalip Ac(string yol)
    {
        YerUygun(yol);
        if (!File.Exists(yol)) throw new MbsHata("Kalıp dosyası bulunamadı: " + yol);
        var k = new Kalip { Yol = yol, sd = SanalDisk.Ac(yol) };
        try
        {
            k.Y = Yerlesim.KaliptanOku(k.sd.Disk);
            k.birim = Birim.Bekle(k.sd.Disk.No, (long)k.Y.KalipDuzeni(k.sd.Disk.Boyut).Ana.Bas * 512, 30);
            if (k.birim == null) throw new MbsHata("Kalıbın içindeki bölüm Windows'ta görünmedi.");
            k.Harf = k.birim.HarfVer(0);
            string et;
            for (int i = 0; i < 20 && k.birim.DosyaSistemi(out et) == ""; i++) Thread.Sleep(250);
        }
        catch { k.Dispose(); throw; }
        return k;
    }

    public void Bosalt() { birim.Bosalt(); }
    // İçinden bir dosya kullanılıyor mu?
    public bool Kullanimda()
    {
        try { using (var h = birim.Ac(true)) { bool ok = Birim.Kilitle(h, 6); if (ok) h.Komut(0x9001C); return !ok; } }
        catch (MbsHata) { return true; }
    }

    public void Dispose()
    {
        if (sd == null) return;
        if (birim != null)
        {
            birim.Bosalt();
            try { using (var h = birim.Ac(true)) { Birim.Kilitle(h, 4); h.Komut(0x90020); } } catch (MbsHata) { }
        }
        sd.Dispose(); sd = null;
    }
}

class FlashKaynak
{
    public DiskBilgi Disk; public string Harf, Etiket = "", Sorun; public Yerlesim Y;

    public static FlashKaynak Al(DiskBilgi d)
    {
        var f = new FlashKaynak { Disk = d };
        try
        {
            f.Y = Yerlesim.Oku(d, false);
            foreach (var b in Birim.Hepsi(d.No))
                if (b.Baslangic == (long)f.Y.Ana.Bas * 512) { b.DosyaSistemi(out f.Etiket); f.Harf = b.HarfVer(1500); }
            if (f.Harf == null) f.Sorun = "Büyük bölümün sürücü harfi yok.";
            f.Y.Etiket = f.Etiket;
        }
        catch (MbsHata e) { f.Sorun = e.Message; }
        if (f.Harf == null)
            foreach (var b in Birim.Hepsi(d.No)) { string h = b.Harf(); if (h != null) { f.Harf = h; b.DosyaSistemi(out f.Etiket); break; } }
        return f;
    }
}

static class Motor
{
    // sources içindeki Windows kurulum dosyaları (install.wim ve benzerleri); boot.wim ve PE dosyaları değil
    public static bool KurulumWimi(Dugum d)
    {
        if (d.Klasor) return false;
        string a = d.Ad.ToLowerInvariant();
        if (!a.EndsWith(".wim") && !a.EndsWith(".esd") && !a.EndsWith(".swm")) return false;
        if (a.StartsWith("boot") || a.StartsWith("winre") || a.Contains("pe.wim")) return false;
        for (var u = d.Ust; u != null && u.Ad != null; u = u.Ust) if (string.Equals(u.Ad, "sources", StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }
    public static void WimSec(Dugum d, bool sec)
    {
        if (KurulumWimi(d)) d.Sec(sec);
        if (d.Cocuklar != null) foreach (var c in d.Cocuklar) WimSec(c, sec);
    }

    public static void KalipAl(FlashKaynak k, Dugum agac, string hedef, Ilerleme il)
    {
        Kayit.Yaz("KALIP AL " + k.Disk.Ad + " -> " + hedef);
        Kalip.YerUygun(hedef);
        long veri = agac.SeciliBoyut();
        if (veri == 0) throw new MbsHata("Kalıba girecek dosya seçilmedi.");
        var di = new DriveInfo(Path.GetPathRoot(hedef));
        if (DiskBilgi.HarfinDiski(hedef) == k.Disk.No) throw new MbsHata("Kalıp dosyası aynı flash'ın içine kaydedilemez. Bilgisayardaki bir diski seç.");
        if (di.DriveFormat.StartsWith("FAT", StringComparison.OrdinalIgnoreCase)) throw new MbsHata("Seçilen disk FAT32. Kalıp dosyası NTFS bir diskte olmalı.");
        long gerek = Dosya.Gereken(agac) + (400L << 20);
        if (di.AvailableFreeSpace < gerek) throw new MbsHata("Diskte yer yok: " + Yaz.Boyut(gerek) + " gerekiyor, " + Yaz.Boyut(di.AvailableFreeSpace) + " boş.");
        if (!k.Disk.AyniMi(DiskBilgi.Al(k.Disk.No))) throw new MbsHata("Flash çıkarılmış ya da değişmiş. Listeyi yenileyip tekrar seç.");

        il.Asama = "Açılış bilgileri okunuyor";
        il.Toplam = veri;
        var y = Yerlesim.Oku(k.Disk, true);
        y.Etiket = k.Etiket;
        foreach (var b in y.Bolumler) Kayit.Yaz("Bölüm " + b.Sira + ": tür=" + b.Tur.ToString("X2") + " baş=" + b.Bas + " adet=" + b.Adet + (b.Aktif ? " aktif" : "") + (b.Ana ? " ana" : ""));
        long tail = y.KuyrukBoyu();
        long boyut = Math.Max(k.Disk.Boyut, Math.Max(gerek * 3 / 2, 16L << 30)) + tail;
        boyut = (boyut + (1 << 20) - 1) / (1 << 20) * (1 << 20);
        KalipYaz(y, k.Harf, agac, boyut, hedef, il, null);
        Kayit.Yaz("KALIP AL bitti");
    }

    // Yeni kalıbı ".yarim" adıyla hazırlar, her şey tamamsa asıl adına çevirir. Yarım kalırsa eski kalıba dokunulmaz.
    static void KalipYaz(Yerlesim y, string kaynak, Dugum agac, long boyut, string hedef, Ilerleme il, Action degistirmeden)
    {
        string gecici = hedef + ".yarim";
        if (File.Exists(gecici)) File.Delete(gecici);
        SanalDisk sd = null;
        bool tamam = false;
        try
        {
            il.Asama = "Kalıp dosyası hazırlanıyor";
            sd = SanalDisk.Olustur(gecici, boyut);
            string harf;
            var birim = DiskIsi.Kur(sd.Disk, y, y.KalipDuzeni(boyut), DiskIsi.YeniImza(), true, out harf);
            il.Asama = "Dosyalar kalıba alınıyor";
            Dosya.AgacKopyala(kaynak, agac, harf, il);
            il.Asama = "Kontrol ediliyor"; il.Dosya = "";
            Dosya.Denetle(agac, harf, il);
            birim.Bosalt();
            try { using (var h = birim.Ac(true)) { Birim.Kilitle(h, 8); h.Komut(0x90020); } } catch (MbsHata) { }
            sd.Dispose(); sd = null;
            if (degistirmeden != null) degistirmeden();
            for (int i = 0; ; i++)
            {
                try
                {
                    if (File.Exists(hedef)) File.Delete(hedef);
                    File.Move(gecici, hedef);
                    break;
                }
                catch (IOException) { if (i > 20) throw; Thread.Sleep(500); }
            }
            tamam = true;
        }
        finally
        {
            if (sd != null) sd.Dispose();
            if (!tamam) for (int i = 0; i < 10 && File.Exists(gecici); i++) { try { File.Delete(gecici); } catch { Thread.Sleep(500); } }
        }
    }

    public static void SigarMi(Yerlesim y, Dugum agac, DiskBilgi d)
    {
        long eksik = Eksik(y, agac, d);
        if (eksik > 0) throw new MbsHata("Kalıp bu flash'a sığmıyor, " + Yaz.Boyut(eksik) + " eksik.");
    }
    public static long Eksik(Yerlesim y, Dugum agac, DiskBilgi d)
    {
        long gerek = Dosya.Gereken(agac);
        long yer;
        try { yer = (long)y.Uyarla(d.Boyut, 1 << 20).Ana.Adet * 512; } catch (MbsHata) { yer = d.Boyut; }
        yer -= yer / 1000;
        return Math.Max(0, gerek - yer);
    }

    public static string Yukle(Kalip k, Dugum agac, DiskBilgi d, Ilerleme il)
    {
        Kayit.Yaz("YUKLE " + k.Yol + " -> " + d.Ad + " " + d.Boyut);
        if (d.No == DiskBilgi.SistemDiski()) throw new MbsHata("Windows'un kurulu olduğu disk seçilemez.");
        if (DiskBilgi.HarfinDiski(k.Yol) == d.No) throw new MbsHata("Kalıp dosyası bu flash'ın içinde duruyor. Önce bilgisayara kopyala.");
        if (d.Sektor != 512) throw new MbsHata("Bu flash'ın sektör boyutu desteklenmiyor.");
        SigarMi(k.Y, agac, d);
        if (!d.AyniMi(DiskBilgi.Al(d.No))) throw new MbsHata("Flash çıkarılmış ya da değişmiş. Listeden yeniden seç.");
        il.Toplam = agac.SeciliBoyut();
        il.Bak();
        il.Asama = "Flash biçimlendiriliyor";
        var yeni = k.Y.Uyarla(d.Boyut, 1 << 20);
        string harf;
        // Kopyalama sürerken farklı imza: kaynak flash da takılıysa çakışmasın. Asıl imza en son yazılır.
        Birim birim;
        try { birim = DiskIsi.Kur(d, k.Y, yeni, DiskIsi.YeniImza(), false, out harf); }
        catch (BicimHata)
        {
            if (yeni.Ana.Bas % 8 == 0) throw;
            // Bu flash 63. sektörden başlayan bölümü kabul etmiyor: 1 MB'tan başlat
            Kayit.Yaz("Hizalı düzenle yeniden deneniyor");
            yeni = k.Y.Hizali(d.Boyut, 1 << 20);
            birim = DiskIsi.Kur(d, k.Y, yeni, DiskIsi.YeniImza(), false, out harf);
        }
        il.Asama = "Dosyalar yazılıyor";
        Dosya.AgacKopyala(k.Harf, agac, harf, il);
        il.Asama = "Kontrol ediliyor"; il.Dosya = "";
        Dosya.Denetle(agac, harf, il);
        ListeYaz(harf, agac);
        il.Asama = "Son veriler flash'a yazılıyor, çıkarma";
        birim.Bosalt();
        using (var h = Ham.Ac(d.Yol, true))
        {
            var m = yeni.MbrYap(k.Y.Imza);
            h.Yaz(0, m);
            h.Bosalt();
            var o = h.Oku(0, 512);
            for (int i = 0; i < 512; i++) if (o[i] != m[i]) throw new MbsHata("Açılış sektörü flash'a yazılamadı. Flash bozuk olabilir.");
        }
        Kayit.Yaz("YUKLE bitti");
        return harf;
    }

    // Flash'ta neyin bizden geldiğini tutan gizli liste. "-" ile başlayanlar bilerek çıkarılanlar.
    static void ListeYaz(string harf, Dugum agac)
    {
        var ds = new List<Dugum>(); agac.SeciliDosyalar(ds);
        var h = new List<string>(); agac.Haricler(h);
        var sb = new StringBuilder();
        foreach (var d in ds) sb.Append(d.Yol).Append("\r\n");
        foreach (var x in h) sb.Append("-").Append(x).Append("\r\n");
        ListeKaydet(harf, sb.ToString());
    }
    static void ListeKaydet(string harf, string metin)
    {
        string y = harf + Dosya.Liste;
        if (File.Exists(y)) File.SetAttributes(y, FileAttributes.Normal);
        File.WriteAllText(y, metin, new UTF8Encoding(false));
        File.SetAttributes(y, FileAttributes.Hidden | FileAttributes.System);
    }
    static HashSet<string> ListeOku(string harf)
    {
        var s = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try { if (File.Exists(harf + Dosya.Liste)) foreach (var l in File.ReadAllLines(harf + Dosya.Liste, Encoding.UTF8)) if (l.Length > 0) s.Add(l); }
        catch (IOException) { }
        return s;
    }

    public static bool Guncellenebilir(Kalip k, FlashKaynak f, out string neden)
    {
        neden = null;
        if (f.Sorun != null) neden = f.Sorun;
        else if (!k.Y.Uyumlu(f.Y)) neden = "Bölüm yapısı kalıpla aynı değil.";
        return neden == null;
    }

    // Kalıp ile flash'ı karşılaştırır. kalanlar: yalnız flash'ta olan, dokunulmayacaklar
    public static List<Fark> Karsilastir(Kalip k, FlashKaynak f, List<Dugum> kalanlar, HashSet<string> haric, Ilerleme il)
    {
        il.Asama = "Kalıp ile flash karşılaştırılıyor";
        var hatalar = new List<string>();
        var a = Dosya.Tara(k.Harf, il, hatalar);
        var b = Dosya.Tara(f.Harf, il, hatalar);
        if (hatalar.Count > 0) throw new MbsHata("Okunamayan yer var:\r\n" + string.Join("\r\n", hatalar.ToArray()));
        var liste = ListeOku(f.Harf);
        foreach (var l in liste) if (l[0] == '-') haric.Add(l.Substring(1));
        var sonuc = new List<Fark>();
        var ds = new List<Dugum>(); a.SeciliDosyalar(ds);
        foreach (var d in ds)
        {
            var e = b.Bul(d.Yol);
            if (e == null) sonuc.Add(new Fark { Yol = d.Yol, Tur = FarkTur.Yeni, Boyut = d.Boyut, Kaynak = d });
            else if (e.Klasor) throw new MbsHata("Kalıpta dosya olan \"" + d.Yol + "\" flash'ta klasör. Önce flash'takini kaldır.");
            else if (e.Boyut != d.Boyut || Math.Abs(e.Zaman - d.Zaman) > 20000000L)
                sonuc.Add(new Fark { Yol = d.Yol, Tur = FarkTur.Degisti, Boyut = d.Boyut, Kaynak = d, Flash = e, FlashYeni = e.Zaman > d.Zaman });
        }
        var silinmis = new List<Fark>();
        foreach (var l in liste)
        {
            if (l[0] == '-' || a.Bul(l) != null) continue;
            var e = b.Bul(l);
            if (e != null && !e.Klasor) { silinmis.Add(new Fark { Yol = e.Yol, Tur = FarkTur.Silinmis, Boyut = e.Boyut, Flash = e }); e.Etiket = "s"; }
        }
        silinmis.Sort(delegate(Fark p, Fark q) { return string.Compare(p.Yol, q.Yol, StringComparison.CurrentCultureIgnoreCase); });
        sonuc.AddRange(silinmis);
        Kalanlar(b, a, kalanlar);
        return sonuc;
    }

    static string Tarih(long ft) { try { return DateTime.FromFileTime(ft).ToString("dd.MM.yyyy HH:mm"); } catch (ArgumentOutOfRangeException) { return ""; } }

    // Karşılaştırır, hangi tarafın daha güncel olduğunu ve yönü belirler
    public static Kiyas Kiyasla(Kalip k, FlashKaynak f, Ilerleme il)
    {
        var r = new Kiyas(); var haric = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var l = Karsilastir(k, f, r.Kalanlar, haric, il);
        long enYeniFlash = 0, enYeniKalip = 0; int yeni = 0;
        foreach (var x in l)
        {
            if (x.Tur == FarkTur.Degisti)
            {
                bool fy = x.FlashYeni;
                if (fy) { r.FlashYeni++; enYeniFlash = Math.Max(enYeniFlash, x.Flash.Zaman); } else { r.KalipYeni++; enYeniKalip = Math.Max(enYeniKalip, x.Kaynak.Zaman); }
                string not = fy ? "Flash'taki daha yeni · " + Tarih(x.Flash.Zaman) : "Kalıptaki daha yeni · " + Tarih(x.Kaynak.Zaman);
                x.Not = not; x.Eskitir = fy; x.Tikli = !fy; r.FlashaYaz.Add(x);
                r.KalibaYaz.Add(new Fark { Yol = x.Yol, Tur = FarkTur.Degisti, Boyut = x.Flash.Boyut, Kaynak = x.Flash, Flash = x.Flash, FlashYeni = fy, Not = not, Eskitir = !fy, Tikli = fy });
            }
            else if (x.Tur == FarkTur.Yeni)
            {
                bool cik = false; for (string s = x.Yol; s.Length > 0; s = s.Contains("\\") ? s.Substring(0, s.LastIndexOf('\\')) : "") if (haric.Contains(s)) cik = true;
                if (cik) { x.Tikli = false; x.Not = "Yüklerken çıkarmıştın"; r.FlashaYaz.Add(x); continue; }
                yeni++; x.Not = "Flash'ta yok"; r.FlashaYaz.Add(x);
                r.KalibaYaz.Add(new Fark { Yol = x.Yol, Tur = FarkTur.Silinmis, Boyut = x.Boyut, Tikli = false, Not = "Flash'ta yok, tiklersen kalıptan silinir" });
            }
            else
            {
                x.Tikli = false; x.Not = "Kalıptan silinmiş, tiklersen flash'tan da silinir"; r.FlashaYaz.Add(x);
                r.KalibaYaz.Add(new Fark { Yol = x.Yol, Tur = FarkTur.Yeni, Boyut = x.Boyut, Kaynak = x.Flash, Tikli = false, Not = "Kalıptan silinmişti" });
            }
        }
        // Yalnız flash'ta olanlar: kalıpta bulunan bir klasörün içindeki yeni dosyalar tikli, kökteki SDI gibi klasörler ve Windows WIM'leri tiksiz
        int flashFazla = 0;
        foreach (var d in r.Kalanlar)
        {
            bool wim = KurulumWimi(d), kayit = d.Ad.StartsWith("BCD.LOG", StringComparison.OrdinalIgnoreCase);
            if (d.Klasor)
            {   // içindeki Windows WIM'leri dışarıda kalır; klasörde başka dosya yoksa klasör tiksiz gelir
                WimSec(d, false); var kalan = new List<Dugum>(); d.SeciliDosyalar(kalan);
                if (kalan.Count == 0 && d.Boyut > 0) { WimSec(d, true); wim = true; }
            }
            bool t = d.Yol.Contains("\\") && !wim && !kayit;
            if (t) flashFazla++;
            r.KalibaYaz.Add(new Fark { Yol = d.Yol, Tur = FarkTur.Yeni, Boyut = d.Klasor ? d.SeciliBoyut() : d.Boyut, Kaynak = d, Tikli = t, Not = d.Klasor && d.SeciliBoyut() < d.Boyut ? "Kalıpta yok · Windows WIM'leri hariç" : "Kalıpta yok" });
        }
        r.KalibaYaz.Sort(delegate(Fark p, Fark q) { int a = Sira(p), b = Sira(q); return a != b ? a.CompareTo(b) : string.Compare(p.Yol, q.Yol, StringComparison.CurrentCultureIgnoreCase); });
        r.FlashaYaz.Sort(delegate(Fark p, Fark q) { int a = Sira(p), b = Sira(q); return a != b ? a.CompareTo(b) : string.Compare(p.Yol, q.Yol, StringComparison.CurrentCultureIgnoreCase); });
        if (r.FlashYeni > 0 && r.KalipYeni > 0) r.FlashaDogru = enYeniKalip >= enYeniFlash;
        else if (r.FlashYeni + r.KalipYeni > 0) r.FlashaDogru = r.KalipYeni > 0;
        else r.FlashaDogru = yeni > 0 || flashFazla == 0;
        r.Ayni = r.FlashYeni + r.KalipYeni + yeni + flashFazla == 0;
        return r;
    }
    static int Sira(Fark x) { return x.Tikli ? 0 : x.Tur == FarkTur.Degisti ? 1 : x.Tur == FarkTur.Yeni ? 2 : 3; }

    static void AyniFlashMi(Kalip k, FlashKaynak f)
    {
        if (!f.Disk.AyniMi(DiskBilgi.Al(f.Disk.No))) throw new MbsHata("Flash çıkarılmış ya da değişmiş. Listeden yeniden seç.");
        var simdi = FlashKaynak.Al(f.Disk); string neden;
        if (simdi.Harf != f.Harf || !Guncellenebilir(k, simdi, out neden) || simdi.Y.Imza != f.Y.Imza) throw new MbsHata("Flash değişmiş. Yeniden karşılaştır.");
    }

    // Ters yön: flash'taki yenileri kalıba yazar. Flash'a hiçbir şey yazılmaz.
    public static void KalibiGuncelle(Kalip k, FlashKaynak f, List<Fark> isler, Ilerleme il)
    {
        Kayit.Yaz("KALIBI GUNCELLE " + isler.Count + " iş, " + f.Harf + " -> " + k.Yol);
        AyniFlashMi(k, f);
        string kay = f.Harf.TrimEnd('\\'), hed = k.Harf.TrimEnd('\\');
        long top = 0; foreach (var i in isler) if (i.Tur != FarkTur.Silinmis) top += i.Boyut;
        long bos = new DriveInfo(Path.GetPathRoot(k.Yol)).AvailableFreeSpace, ic, x, y;
        if (bos < top + (100 << 20)) throw new MbsHata("Kalıbın durduğu diskte yer yok: " + Yaz.Boyut(top) + " gerekiyor, " + Yaz.Boyut(bos) + " boş.");
        if (W.GetDiskFreeSpaceExW(k.Harf, out ic, out x, out y) && ic < top + (50 << 20)) throw new MbsHata("Kalıbın içinde bu kadar yer yok: " + Yaz.Boyut(top) + " gerekiyor, " + Yaz.Boyut(ic) + " boş.");
        il.Toplam = top; il.Asama = "Değişenler kalıba yazılıyor";
        foreach (var i in isler) if (i.Tur == FarkTur.Silinmis) { il.Bak(); Dosya.Sil(hed + "\\" + i.Yol); }
        foreach (var i in isler)
        {
            if (i.Tur == FarkTur.Silinmis) continue;
            UstKlasorler(i.Kaynak, hed);
            if (!i.Kaynak.Klasor) { Dosya.Kopyala(kay + "\\" + i.Yol, hed + "\\" + i.Yol, i.Boyut, il); continue; }
            var kl = new List<Dugum>(); var ds = new List<Dugum>(); i.Kaynak.SeciliKlasorler(kl); i.Kaynak.SeciliDosyalar(ds);
            foreach (var d in kl) Dosya.KlasorYap(hed + "\\" + d.Yol);
            foreach (var d in ds) Dosya.Kopyala(kay + "\\" + d.Yol, hed + "\\" + d.Yol, d.Boyut, il);
            foreach (var d in kl) if (d.Oznitelik != 0) Dosya.Oznitelik(hed + "\\" + d.Yol, d.Oznitelik);
        }
        il.Asama = "Son veriler kalıba yazılıyor"; il.Dosya = "";
        k.Bosalt();
        Kayit.Yaz("KALIBI GUNCELLE bitti");
    }
    static void UstKlasorler(Dugum d, string hed)
    {
        var ust = new List<Dugum>();
        for (var u = d.Ust; u != null && u.Ad != null; u = u.Ust) ust.Insert(0, u);
        foreach (var u in ust)
            if (!Dosya.Var(hed + "\\" + u.Yol)) { Dosya.KlasorYap(hed + "\\" + u.Yol); if (u.Oznitelik != 0) Dosya.Oznitelik(hed + "\\" + u.Yol, u.Oznitelik); }
    }

    static void Kalanlar(Dugum flash, Dugum kalip, List<Dugum> l)
    {
        foreach (var c in flash.Cocuklar)
        {
            if (c.Secim == 0 || "s".Equals(c.Etiket)) continue;
            var k = kalip.Bul(c.Yol);
            if (k == null) { if (!c.Klasor || !HepsiSilinmis(c)) l.Add(c); }
            else if (c.Klasor && k.Klasor) Kalanlar(c, kalip, l);
        }
    }
    static bool HepsiSilinmis(Dugum d)
    {
        var l = new List<Dugum>(); d.SeciliDosyalar(l);
        foreach (var x in l) if (!"s".Equals(x.Etiket)) return false;
        return l.Count > 0;
    }

    public static void Guncelle(Kalip k, FlashKaynak f, List<Fark> isler, Ilerleme il)
    {
        Kayit.Yaz("GUNCELLE " + isler.Count + " iş -> " + f.Harf);
        AyniFlashMi(k, f);
        string kay = k.Harf.TrimEnd('\\'), hed = f.Harf.TrimEnd('\\');
        var liste = ListeOku(f.Harf);
        long top = 0, artis = 0;
        foreach (var i in isler)
        {
            if (i.Tur == FarkTur.Silinmis) { artis -= i.Boyut; continue; }
            top += i.Boyut; artis += i.Boyut + 8192;
            if (i.Tur == FarkTur.Degisti) { var fi = new FileInfo(hed + "\\" + i.Yol); if (fi.Exists) artis -= fi.Length; }
        }
        il.Toplam = top;
        long bos, x, y;
        if (!W.GetDiskFreeSpaceExW(f.Harf, out bos, out x, out y)) throw new MbsHata("Flash'ın boş yeri okunamadı.");
        if (artis > bos) throw new MbsHata("Flash'ta yer yetmiyor, " + Yaz.Boyut(artis - bos) + " eksik.");
        il.Asama = "Değişenler flash'a yazılıyor";
        foreach (var i in isler) if (i.Tur == FarkTur.Silinmis) { il.Bak(); Dosya.Sil(hed + "\\" + i.Yol); liste.Remove(i.Yol); }
        foreach (var i in isler)
        {
            if (i.Tur == FarkTur.Silinmis) continue;
            UstKlasorler(i.Kaynak, hed);
            Dosya.Kopyala(kay + "\\" + i.Yol, hed + "\\" + i.Yol, i.Boyut, il);
            liste.Add(i.Yol);
            for (string s = i.Yol; s.Length > 0; s = s.Contains("\\") ? s.Substring(0, s.LastIndexOf('\\')) : "") liste.Remove("-" + s);
        }
        // Zaten aynı olan kalıp dosyalarını da listeye al (AOMEI ile hazırlanmış flash'lar için)
        var a = Dosya.Tara(k.Harf, il, null); var fa = Dosya.Tara(f.Harf, il, null);
        var ds = new List<Dugum>(); a.SeciliDosyalar(ds);
        foreach (var d in ds) if (fa.Bul(d.Yol) != null) liste.Add(d.Yol);
        ListeKaydet(f.Harf, string.Join("\r\n", new List<string>(liste).ToArray()) + "\r\n");
        il.Asama = "Son veriler flash'a yazılıyor, çıkarma"; il.Dosya = "";
        foreach (var b in Birim.Hepsi(f.Disk.No)) if (b.Harf() == f.Harf) b.Bosalt();
        Kayit.Yaz("GUNCELLE bitti");
    }

    // Silinen dosyalardan kalan boşluğu atmak için kalıbı yeni bir dosyaya temiz olarak aktarır
    public static string Kucult(string yol, Ilerleme il)
    {
        Kayit.Yaz("KUCULT " + yol);
        Kalip.YerUygun(yol);
        long once = new FileInfo(yol).Length;
        il.Asama = "Kalıp açılıyor";
        using (var k = Kalip.Ac(yol))
        {
            var hatalar = new List<string>();
            var agac = Dosya.Tara(k.Harf, il, hatalar);
            if (hatalar.Count > 0) throw new MbsHata("Kalıpta okunamayan yer var:\r\n" + string.Join("\r\n", hatalar.ToArray()));
            long gerek = Dosya.Gereken(agac) + (400L << 20), bos = new DriveInfo(Path.GetPathRoot(yol)).AvailableFreeSpace;
            if (bos < gerek) throw new MbsHata("Küçültmek için diskte geçici olarak " + Yaz.Boyut(gerek) + " boş yer gerekiyor, " + Yaz.Boyut(bos) + " var.");
            il.Toplam = agac.SeciliBoyut();
            KalipYaz(k.Y, k.Harf, agac, k.DiskBoyut, yol, il, k.Dispose);
        }
        Kayit.Yaz("KUCULT bitti");
        return Yaz.Boyut(once) + " → " + Yaz.Boyut(new FileInfo(yol).Length);
    }
}

static class Yaz
{
    public static string Boyut(long b)
    {
        if (b < 1024) return b + " B";
        string[] n = { "KB", "MB", "GB", "TB" };
        double d = b / 1024.0; int i = 0;
        while (d >= 1000 && i < 3) { d /= 1024; i++; }
        return d.ToString(d >= 100 ? "0" : "0.0", new System.Globalization.CultureInfo("tr-TR")) + " " + n[i];
    }
}
