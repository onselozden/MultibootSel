// MultibootSel - disk katmanı: fiziksel disk, birim, sanal disk (VHDX), MBR
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Microsoft.Win32.SafeHandles;

class MbsHata : Exception { public MbsHata(string m) : base(m) { } }
class BicimHata : MbsHata { public BicimHata(string m) : base(m) { } }
class IptalHata : Exception { public IptalHata() : base("İptal edildi.") { } }

static class Kayit
{
    static readonly object kilit = new object();
    public static readonly string Klasor = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MultibootSel");
    public static readonly string Yol = Path.Combine(Klasor, "kayit.txt");
    public static bool Ekrana;
    public static void Yaz(string m)
    {
        lock (kilit)
        {
            string s = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + m;
            if (Ekrana) Console.WriteLine(s);
            try
            {
                Directory.CreateDirectory(Klasor);
                if (File.Exists(Yol) && new FileInfo(Yol).Length > 2000000) File.Delete(Yol);
                File.AppendAllText(Yol, s + "\r\n");
            }
            catch { }
        }
    }
}

static class W
{
    public const uint OKU = 0x80000000, YAZ = 0x40000000;

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern SafeFileHandle CreateFileW(string ad, uint erisim, uint paylasim, IntPtr sd, uint olustur, uint bayrak, IntPtr sablon);
    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern bool ReadFile(SafeFileHandle h, byte[] b, int n, out int okunan, IntPtr o);
    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern bool WriteFile(SafeFileHandle h, byte[] b, int n, out int yazilan, IntPtr o);
    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern bool SetFilePointerEx(SafeFileHandle h, long uzaklik, out long yeni, uint yontem);
    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern bool FlushFileBuffers(SafeFileHandle h);
    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern bool DeviceIoControl(SafeFileHandle h, uint kod, byte[] giris, int gn, byte[] cikis, int cn, out int donen, IntPtr o);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern IntPtr FindFirstVolumeW(StringBuilder ad, int n);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern bool FindNextVolumeW(IntPtr h, StringBuilder ad, int n);
    [DllImport("kernel32.dll")]
    public static extern bool FindVolumeClose(IntPtr h);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern bool GetVolumePathNamesForVolumeNameW(string birim, char[] yollar, int n, out int donen);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern bool SetVolumeMountPointW(string nokta, string birim);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern bool GetVolumeInformationW(string kok, StringBuilder etiket, int en, IntPtr seri, IntPtr maks, IntPtr bayrak, StringBuilder fs, int fn);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern bool GetDiskFreeSpaceExW(string yol, out long bos, out long toplam, out long topBos);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern bool SetVolumeLabelW(string kok, string etiket);
    [DllImport("kernel32.dll")]
    public static extern uint GetLogicalDrives();

    [StructLayout(LayoutKind.Sequential)]
    public struct SanalTur { public uint Aygit; public Guid Satici; }
    public static SanalTur Vhdx { get { return new SanalTur { Aygit = 3, Satici = new Guid("EC984AEC-A0F9-47e9-901F-71415A66345B") }; } }

    [DllImport("virtdisk.dll", CharSet = CharSet.Unicode)]
    public static extern int CreateVirtualDisk(ref SanalTur tur, string yol, uint maske, IntPtr sd, uint bayrak, uint saglayici, IntPtr prm, IntPtr o, out IntPtr h);
    [DllImport("virtdisk.dll", CharSet = CharSet.Unicode)]
    public static extern int OpenVirtualDisk(ref SanalTur tur, string yol, uint maske, uint bayrak, IntPtr prm, out IntPtr h);
    [DllImport("virtdisk.dll")]
    public static extern int AttachVirtualDisk(IntPtr h, IntPtr sd, uint bayrak, uint saglayici, IntPtr prm, IntPtr o);
    [DllImport("virtdisk.dll")]
    public static extern int DetachVirtualDisk(IntPtr h, uint bayrak, uint saglayici);
    [DllImport("virtdisk.dll", CharSet = CharSet.Unicode)]
    public static extern int GetVirtualDiskPhysicalPath(IntPtr h, ref int bayt, StringBuilder yol);
    [DllImport("kernel32.dll")]
    public static extern bool CloseHandle(IntPtr h);

    public static string Mesaj(int kod) { return new Win32Exception(kod).Message + " (" + kod + ")"; }
}

// Fiziksel disk ya da birim üzerinde sektör okuma/yazma
class Ham : IDisposable
{
    public readonly SafeFileHandle H;
    readonly string yol;
    Ham(string yol, SafeFileHandle h) { this.yol = yol; H = h; }

    public static Ham Ac(string yol, bool yaz)
    {
        var h = W.CreateFileW(yol, yaz ? W.OKU | W.YAZ : W.OKU, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
        if (h.IsInvalid)
        {
            int e = Marshal.GetLastWin32Error();
            throw new MbsHata("Disk açılamadı: " + W.Mesaj(e));
        }
        return new Ham(yol, h);
    }

    void Git(long ofs)
    {
        long y;
        if (!W.SetFilePointerEx(H, ofs, out y, 0)) throw new MbsHata("Diskte konumlanılamadı: " + W.Mesaj(Marshal.GetLastWin32Error()));
    }

    public byte[] Oku(long ofs, int n)
    {
        Git(ofs);
        var sonuc = new byte[n];
        int top = 0;
        while (top < n)
        {
            int parca = Math.Min(1 << 20, n - top), ok;
            var b = new byte[parca];
            if (!W.ReadFile(H, b, parca, out ok, IntPtr.Zero)) throw new MbsHata("Diskten okunamadı: " + W.Mesaj(Marshal.GetLastWin32Error()));
            if (ok <= 0) throw new MbsHata("Diskin sonuna gelindi, okuma eksik kaldı.");
            Buffer.BlockCopy(b, 0, sonuc, top, ok);
            top += ok;
        }
        return sonuc;
    }

    public void Yaz(long ofs, byte[] veri)
    {
        Git(ofs);
        int top = 0;
        while (top < veri.Length)
        {
            int parca = Math.Min(1 << 20, veri.Length - top), ok;
            var b = new byte[parca];
            Buffer.BlockCopy(veri, top, b, 0, parca);
            if (!W.WriteFile(H, b, parca, out ok, IntPtr.Zero) || ok != parca)
                throw new MbsHata("Diske yazılamadı: " + W.Mesaj(Marshal.GetLastWin32Error()));
            top += parca;
        }
    }

    public bool Komut(uint kod) { int d; return W.DeviceIoControl(H, kod, null, 0, null, 0, out d, IntPtr.Zero); }
    public bool Komut(uint kod, byte[] giris, byte[] cikis)
    {
        int d;
        return W.DeviceIoControl(H, kod, giris, giris == null ? 0 : giris.Length, cikis, cikis == null ? 0 : cikis.Length, out d, IntPtr.Zero);
    }
    public void Bosalt() { W.FlushFileBuffers(H); }
    public void Dispose() { H.Dispose(); }
}

class DiskBilgi
{
    public int No, Bus, Sektor;
    public string Ad = "", Seri = "";
    public bool Cikarilabilir;
    public long Boyut;
    public string Yol { get { return @"\\.\PhysicalDrive" + No; } }
    public bool Usb { get { return Bus == 7 || Bus == 12 || Bus == 13; } }
    public bool AyniMi(DiskBilgi b) { return b != null && b.No == No && b.Boyut == Boyut && b.Ad == Ad && b.Seri == Seri && b.Bus == Bus; }

    public static DiskBilgi Al(int no)
    {
        var h = W.CreateFileW(@"\\.\PhysicalDrive" + no, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
        if (h.IsInvalid) return null;
        using (h)
        {
            int d;
            var g = new byte[256];
            if (!W.DeviceIoControl(h, 0x700A0, null, 0, g, g.Length, out d, IntPtr.Zero)) return null; // medya yok
            var s = new DiskBilgi { No = no, Sektor = BitConverter.ToInt32(g, 20), Boyut = BitConverter.ToInt64(g, 24) };
            var c = new byte[2048];
            if (W.DeviceIoControl(h, 0x2D1400, new byte[12], 12, c, c.Length, out d, IntPtr.Zero))
            {
                s.Cikarilabilir = c[10] != 0;
                s.Bus = BitConverter.ToInt32(c, 28);
                s.Ad = (Metin(c, 12) + " " + Metin(c, 16)).Trim();
                s.Seri = Metin(c, 24);
            }
            if (s.Ad.Length == 0) s.Ad = "USB disk";
            return s.Boyut > 0 ? s : null;
        }
    }

    static string Metin(byte[] c, int yer)
    {
        int o = BitConverter.ToInt32(c, yer);
        if (o <= 0 || o >= c.Length) return "";
        int e = o;
        while (e < c.Length && c[e] != 0) e++;
        return Encoding.ASCII.GetString(c, o, e - o).Trim();
    }

    public static List<DiskBilgi> UsbDiskler()
    {
        var l = new List<DiskBilgi>();
        int sistem = SistemDiski();
        for (int i = 0; i < 64; i++)
        {
            var d = Al(i);
            if (d != null && d.Usb && d.No != sistem) l.Add(d);
        }
        return l;
    }

    public static int SistemDiski()
    {
        return HarfinDiski(Environment.GetFolderPath(Environment.SpecialFolder.Windows));
    }

    // Verilen yolun bulunduğu diskin numarası (bulunamazsa -1)
    public static int HarfinDiski(string yol)
    {
        try
        {
            if (yol.Length < 2 || yol[1] != ':') return -1;
            int no; long bas, uz;
            return Birim.Yeri(@"\\.\" + yol.Substring(0, 2), out no, out bas, out uz) ? no : -1;
        }
        catch { return -1; }
    }
}

class Birim
{
    public string Guid;       // \\?\Volume{...}\
    public int DiskNo;
    public long Baslangic, Uzunluk;

    public static bool Yeri(string aygit, out int no, out long bas, out long uz)
    {
        no = -1; bas = 0; uz = 0;
        var h = W.CreateFileW(aygit, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
        if (h.IsInvalid) return false;
        using (h)
        {
            int d;
            var c = new byte[1024];
            if (!W.DeviceIoControl(h, 0x560000, null, 0, c, c.Length, out d, IntPtr.Zero)) return false;
            if (BitConverter.ToInt32(c, 0) < 1) return false;
            no = BitConverter.ToInt32(c, 8);
            bas = BitConverter.ToInt64(c, 16);
            uz = BitConverter.ToInt64(c, 24);
            return true;
        }
    }

    public static List<Birim> Hepsi(int diskNo)
    {
        var l = new List<Birim>();
        var sb = new StringBuilder(260);
        IntPtr f = W.FindFirstVolumeW(sb, sb.Capacity);
        if (f == new IntPtr(-1)) return l;
        try
        {
            do
            {
                int no; long b, u;
                if (Yeri(sb.ToString().TrimEnd('\\'), out no, out b, out u) && no == diskNo)
                    l.Add(new Birim { Guid = sb.ToString(), DiskNo = no, Baslangic = b, Uzunluk = u });
                sb.Length = 0;
            } while (W.FindNextVolumeW(f, sb, 260));
        }
        finally { W.FindVolumeClose(f); }
        return l;
    }

    public static Birim Bekle(int diskNo, long baslangic, int saniye)
    {
        var bitis = DateTime.UtcNow.AddSeconds(saniye);
        while (true)
        {
            foreach (var b in Hepsi(diskNo)) if (b.Baslangic == baslangic) return b;
            if (DateTime.UtcNow > bitis) return null;
            Thread.Sleep(300);
        }
    }

    // "K:\" gibi; harf yoksa null
    public string Harf()
    {
        var c = new char[1024]; int d;
        if (!W.GetVolumePathNamesForVolumeNameW(Guid, c, c.Length, out d)) return null;
        foreach (var s in new string(c, 0, Math.Min(d, c.Length)).Split('\0'))
            if (s.Length == 3 && s[1] == ':') return s;
        return null;
    }

    public string HarfVer(int bekleMs)
    {
        for (int t = 0; ; t += 250)
        {
            string h = Harf();
            if (h != null) return h;
            if (t >= bekleMs) break;
            Thread.Sleep(250);
        }
        uint dolu = W.GetLogicalDrives();
        // Yönetici olarak çalışırken görünmeyen ağ sürücülerinin harflerini de kullanma
        try
        {
            using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey("Network"))
                if (k != null) foreach (var a in k.GetSubKeyNames()) if (a.Length == 1) dolu |= 1u << (char.ToUpperInvariant(a[0]) - 'A');
        }
        catch { }
        foreach (char c in "KLMNOPQRSTUVWXYDEFGHIJ")
        {
            if ((dolu & (1u << (c - 'A'))) != 0) continue;
            string n = c + @":\";
            if (W.SetVolumeMountPointW(n, Guid)) { Kayit.Yaz("Harf verildi: " + n); return n; }
        }
        throw new MbsHata("Boş sürücü harfi bulunamadı.");
    }

    public string DosyaSistemi(out string etiket)
    {
        var e = new StringBuilder(261); var f = new StringBuilder(261);
        etiket = "";
        if (!W.GetVolumeInformationW(Guid, e, 261, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, f, 261)) return "";
        etiket = e.ToString();
        return f.ToString();
    }

    public Ham Ac(bool yaz) { return Ham.Ac(Guid.TrimEnd('\\'), yaz); }

    public static bool Kilitle(Ham h, int deneme)
    {
        for (int i = 0; i < deneme; i++)
        {
            if (h.Komut(0x90018)) return true;
            Thread.Sleep(250);
        }
        return false;
    }

    public void Bosalt()
    {
        try { using (var h = Ac(true)) h.Bosalt(); } catch (Exception e) { Kayit.Yaz("Flush: " + e.Message); }
    }
}

class Bolum
{
    public int Sira; public byte Tur; public bool Aktif, Ana;
    public uint Bas, Adet;
    public byte[] Chs = new byte[3];
    public byte[] Veri;          // ana olmayanların birebir içeriği
}

// Flash'ın bölüm düzeni + açılış kodları. Kalıbın sonunda saklanır.
class Yerlesim
{
    const string SIHIR = "MULTIBOOTSEL-KALIP-1";
    const int BLOK = 1 << 20;
    public byte[] Mbr, Bosluk, Vbr;
    public string Etiket = "";
    public List<Bolum> Bolumler = new List<Bolum>();
    public Bolum Ana { get { return Bolumler.Find(delegate(Bolum b) { return b.Ana; }); } }

    static int Yuvarla(int n) { return (n + 511) / 512 * 512; }

    // Var olan bir flash'ı okur. veriOku=false ise yalnız düzeni okur.
    public static Yerlesim Oku(DiskBilgi d, bool veriOku)
    {
        if (d.Sektor != 512) throw new MbsHata("Bu diskin sektör boyutu 512 değil, desteklenmiyor.");
        using (var h = Ham.Ac(d.Yol, false))
        {
            var y = new Yerlesim();
            y.Mbr = h.Oku(0, 512);
            if (y.Mbr[510] != 0x55 || y.Mbr[511] != 0xAA) throw new MbsHata("Diskte bölüm tablosu yok.");
            for (int i = 0; i < 4; i++)
            {
                int o = 446 + i * 16;
                byte tur = y.Mbr[o + 4];
                uint bas = BitConverter.ToUInt32(y.Mbr, o + 8), adet = BitConverter.ToUInt32(y.Mbr, o + 12);
                if (tur == 0 || adet == 0) continue;
                if (tur == 0xEE) throw new MbsHata("Bu disk GPT. Kalıp yalnız MBR flash'tan alınır.");
                if (tur == 5 || tur == 0x0F || tur == 0x85) throw new MbsHata("Diskte uzatılmış bölüm var, desteklenmiyor.");
                if (bas == 0 || ((long)bas + adet) * 512 > d.Boyut) throw new MbsHata("Diskin bölüm tablosu bozuk ya da disk bölümsüz.");
                var b = new Bolum { Sira = i, Tur = tur, Aktif = (y.Mbr[o] & 0x80) != 0, Bas = bas, Adet = adet };
                Buffer.BlockCopy(y.Mbr, o + 1, b.Chs, 0, 3);
                y.Bolumler.Add(b);
            }
            if (y.Bolumler.Count == 0) throw new MbsHata("Diskte bölüm yok.");
            Bolum ana = y.Bolumler[0];
            foreach (var b in y.Bolumler) if (b.Adet > ana.Adet) ana = b;
            ana.Ana = true;
            long kucuk = 0;
            uint ilk = uint.MaxValue;
            foreach (var b in y.Bolumler) { if (!b.Ana) kucuk += (long)b.Adet * 512; ilk = Math.Min(ilk, b.Bas); }
            if (kucuk > 64L << 20) throw new MbsHata("Flash'ta birden fazla büyük bölüm var. Program bir büyük bölüm ve küçük açılış bölümleriyle çalışır.");
            y.Vbr = h.Oku((long)ana.Bas * 512, 8192);
            if (Encoding.ASCII.GetString(y.Vbr, 3, 4) != "NTFS") throw new MbsHata("Büyük bölüm NTFS değil. Kalıp NTFS bölümden alınır.");
            if (veriOku)
            {
                int bosluk = (int)Math.Min((long)(ilk - 1) * 512, 16L << 20);
                y.Bosluk = bosluk > 0 ? h.Oku(512, bosluk) : new byte[0];
                foreach (var b in y.Bolumler) if (!b.Ana) b.Veri = h.Oku((long)b.Bas * 512, checked((int)(b.Adet * 512)));
            }
            return y;
        }
    }

    public bool Uyumlu(Yerlesim o)
    {
        if (o.Bolumler.Count != Bolumler.Count) return false;
        for (int i = 0; i < Bolumler.Count; i++)
            if (Bolumler[i].Ana != o.Bolumler[i].Ana || (!Bolumler[i].Ana && Bolumler[i].Adet != o.Bolumler[i].Adet)) return false;
        return true;
    }

    // Yeni diske göre bölümleri yerleştirir. sonBos: diskin sonunda boş bırakılacak bayt.
    public Yerlesim Uyarla(long diskBoyut, long sonBos)
    {
        var y = new Yerlesim { Mbr = (byte[])Mbr.Clone(), Bosluk = Bosluk, Vbr = Vbr, Etiket = Etiket };
        long son = Math.Min((diskBoyut - sonBos) / 512, uint.MaxValue - 4096L);
        var ana = Ana;
        var sonra = new List<Bolum>();
        foreach (var b in Bolumler)
        {
            var k = new Bolum { Sira = b.Sira, Tur = b.Tur, Aktif = b.Aktif, Ana = b.Ana, Bas = b.Bas, Adet = b.Adet, Chs = b.Chs, Veri = b.Veri };
            y.Bolumler.Add(k);
            if (!k.Ana && b.Bas > ana.Bas) sonra.Add(k);
        }
        sonra.Sort(delegate(Bolum p, Bolum q) { return q.Bas.CompareTo(p.Bas); });
        foreach (var k in sonra)
        {
            son = (son - k.Adet) / 2048 * 2048;
            if (k.Bas != (uint)Math.Max(son, 0)) k.Chs = new byte[] { 0xFE, 0xFF, 0xFF };
            if (son > 0) k.Bas = (uint)son;
        }
        long adet = son / 2048 * 2048 - ana.Bas;
        if (adet < 200L * 2048) throw new MbsHata("Disk çok küçük.");
        y.Ana.Adet = (uint)adet;
        return y;
    }

    // Kalıbın (VHDX) içindeki düzen. Windows sanal diskte 4 KB'a hizalı olmayan bölümü biçimlendirmez,
    // flash'ın bölümü 63. sektörden başlıyorsa kalıpta hizalı yere alınır. Asıl yer bilgisi kalıbın kuyruğunda durur.
    public Yerlesim KalipDuzeni(long diskBoyut) { return Hizali(diskBoyut, KuyrukBoyu()); }
    public Yerlesim Hizali(long diskBoyut, long kuyruk)
    {
        uint asil = Ana.Bas;
        if (asil % 8 == 0) return Uyarla(diskBoyut, kuyruk);
        try { Ana.Bas = (asil + 2047) / 2048 * 2048; var y = Uyarla(diskBoyut, kuyruk); y.Ana.Chs = new byte[] { 0xFE, 0xFF, 0xFF }; return y; }
        finally { Ana.Bas = asil; }
    }

    public byte[] MbrYap(uint imza)
    {
        var m = (byte[])Mbr.Clone();
        Buffer.BlockCopy(BitConverter.GetBytes(imza), 0, m, 440, 4);
        Array.Clear(m, 446, 64);
        foreach (var b in Bolumler)
        {
            int o = 446 + b.Sira * 16;
            m[o] = (byte)(b.Aktif ? 0x80 : 0);
            Buffer.BlockCopy(b.Chs, 0, m, o + 1, 3);
            m[o + 4] = b.Tur;
            m[o + 5] = 0xFE; m[o + 6] = 0xFF; m[o + 7] = 0xFF;
            Buffer.BlockCopy(BitConverter.GetBytes(b.Bas), 0, m, o + 8, 4);
            Buffer.BlockCopy(BitConverter.GetBytes(b.Adet), 0, m, o + 12, 4);
        }
        m[510] = 0x55; m[511] = 0xAA;
        return m;
    }
    public uint Imza { get { return BitConverter.ToUInt32(Mbr, 440); } }

    // FAT açılış sektöründeki "gizli sektör" alanı bölümün yeni yerini göstermeli
    public static byte[] VeriYap(Bolum b, uint eskiBas)
    {
        var v = (byte[])b.Veri.Clone();
        if (v.Length >= 512 && v[510] == 0x55 && v[511] == 0xAA && BitConverter.ToUInt16(v, 11) == 512 && BitConverter.ToUInt32(v, 0x1C) == eskiBas)
            Buffer.BlockCopy(BitConverter.GetBytes(b.Bas), 0, v, 0x1C, 4);
        return v;
    }

    byte[] Paketle()
    {
        var ms = new MemoryStream();
        var w = new BinaryWriter(ms, Encoding.UTF8);
        w.Write(SIHIR); w.Write(Etiket);
        w.Write(Mbr.Length); w.Write(Mbr); w.Write(Bosluk.Length); w.Write(Bosluk); w.Write(Vbr.Length); w.Write(Vbr);
        w.Write(Bolumler.Count);
        foreach (var b in Bolumler)
        {
            w.Write(b.Sira); w.Write(b.Tur); w.Write(b.Aktif); w.Write(b.Ana); w.Write(b.Bas); w.Write(b.Adet); w.Write(b.Chs);
            w.Write(b.Veri == null ? 0 : b.Veri.Length); if (b.Veri != null) w.Write(b.Veri);
        }
        w.Flush();
        return ms.ToArray();
    }

    public long KuyrukBoyu() { return ((long)Paketle().Length + BLOK - 1) / BLOK * BLOK + BLOK; }

    public void KalibaYaz(Ham h, long diskBoyut)
    {
        var p = Paketle();
        var dolgu = new byte[Yuvarla(p.Length)];
        Buffer.BlockCopy(p, 0, dolgu, 0, p.Length);
        long yer = diskBoyut - KuyrukBoyu();
        h.Yaz(yer, dolgu);
        var ms = new MemoryStream();
        var w = new BinaryWriter(ms, Encoding.UTF8);
        w.Write(SIHIR); w.Write(yer); w.Write(p.Length);
        using (var sha = SHA256.Create()) w.Write(sha.ComputeHash(p));
        w.Flush();
        var bas = new byte[512];
        Buffer.BlockCopy(ms.ToArray(), 0, bas, 0, (int)ms.Length);
        h.Yaz(diskBoyut - BLOK, bas);
    }

    public static Yerlesim KaliptanOku(DiskBilgi d)
    {
        const string YOK = "Bu dosya MultibootSel ile alınmış bir kalıp değil.";
        using (var h = Ham.Ac(d.Yol, false))
        {
            var r = new BinaryReader(new MemoryStream(h.Oku(d.Boyut - BLOK, 512)), Encoding.UTF8);
            byte[] p, ozet;
            try
            {
                if (r.ReadString() != SIHIR) throw new MbsHata(YOK);
                long yer = r.ReadInt64(); int n = r.ReadInt32(); ozet = r.ReadBytes(32);
                if (n <= 0 || n > 100 << 20 || yer <= 0 || yer + n > d.Boyut) throw new MbsHata(YOK);
                p = h.Oku(yer, Yuvarla(n));
                Array.Resize(ref p, n);
            }
            catch (EndOfStreamException) { throw new MbsHata(YOK); }
            catch (FormatException) { throw new MbsHata(YOK); }
            using (var sha = SHA256.Create())
            {
                var o = sha.ComputeHash(p);
                for (int i = 0; i < 32; i++) if (o[i] != ozet[i]) throw new MbsHata("Kalıbın açılış bilgileri bozulmuş. Kalıbı yeniden al.");
            }
            r = new BinaryReader(new MemoryStream(p), Encoding.UTF8);
            r.ReadString();
            var y = new Yerlesim();
            y.Etiket = r.ReadString();
            y.Mbr = r.ReadBytes(r.ReadInt32()); y.Bosluk = r.ReadBytes(r.ReadInt32()); y.Vbr = r.ReadBytes(r.ReadInt32());
            int s = r.ReadInt32();
            for (int i = 0; i < s; i++)
            {
                var b = new Bolum { Sira = r.ReadInt32(), Tur = r.ReadByte(), Aktif = r.ReadBoolean(), Ana = r.ReadBoolean(), Bas = r.ReadUInt32(), Adet = r.ReadUInt32(), Chs = r.ReadBytes(3) };
                int n = r.ReadInt32(); if (n > 0) b.Veri = r.ReadBytes(n);
                y.Bolumler.Add(b);
            }
            return y;
        }
    }
}

static class DiskIsi
{
    public static uint YeniImza()
    {
        var b = new byte[4];
        using (var r = RandomNumberGenerator.Create()) r.GetBytes(b);
        return BitConverter.ToUInt32(b, 0) | 1;
    }

    // Diskteki her şeyi siler, bölümleri ve açılış kodlarını yazar, büyük bölümü NTFS yapar.
    // Dönen birim biçimlendirilmiş ve harfi verilmiş büyük bölümdür.
    public static Birim Kur(DiskBilgi d, Yerlesim kaynak, Yerlesim yeni, uint imza, bool kuyrukYaz, out string harf)
    {
        Kayit.Yaz("Disk kuruluyor: " + d.No + " " + d.Ad + " " + d.Boyut);
        var kilitler = new List<Ham>();
        try
        {
            foreach (var b in Birim.Hepsi(d.No))
            {
                Ham v;
                try { v = b.Ac(true); } catch (MbsHata) { continue; }
                kilitler.Add(v);
                if (!Birim.Kilitle(v, 8)) { v.Komut(0x90020); Birim.Kilitle(v, 8); }
                v.Komut(0x90020);
            }
            using (var h = Ham.Ac(d.Yol, true))
            {
                if (!h.Komut(0x70024) && Marshal.GetLastWin32Error() == 19) throw new MbsHata("Flash yazma korumalı.");
                h.Komut(0x7C100);
                var sifir = new byte[1 << 20];
                h.Yaz(0, sifir);
                h.Yaz(d.Boyut / 512 * 512 - sifir.Length, sifir);
                if (yeni.Bosluk.Length > 0) h.Yaz(512, yeni.Bosluk);
                foreach (var b in yeni.Bolumler)
                {
                    if (b.Ana) { h.Yaz((long)b.Bas * 512, sifir); continue; }
                    uint eski = kaynak.Bolumler.Find(delegate(Bolum k) { return k.Sira == b.Sira; }).Bas;
                    h.Yaz((long)b.Bas * 512, Yerlesim.VeriYap(b, eski));
                }
                if (kuyrukYaz) kaynak.KalibaYaz(h, d.Boyut);
                h.Yaz(0, yeni.MbrYap(imza));
                h.Bosalt();
                foreach (var v in kilitler) v.Dispose();
                kilitler.Clear();
                if (!h.Komut(0x70140)) Kayit.Yaz("UPDATE_PROPERTIES: " + Marshal.GetLastWin32Error());
            }
        }
        finally { foreach (var v in kilitler) v.Dispose(); }

        long bas = (long)yeni.Ana.Bas * 512;
        var birim = Birim.Bekle(d.No, bas, 30);
        if (birim == null) throw new MbsHata("Windows yeni bölümü görmedi. Flash'ı çıkarıp tak, yeniden dene.");
        harf = birim.HarfVer(d.Usb ? 5000 : 0);
        Bicimlendir(birim, harf, yeni.Etiket);
        AcilisKoduYaz(birim, yeni.Vbr, (long)yeni.Ana.Adet * 512);
        // Kilit açılınca birim yeniden bağlanır
        string et;
        for (int i = 0; i < 40 && birim.DosyaSistemi(out et) != "NTFS"; i++) Thread.Sleep(250);
        harf = birim.HarfVer(3000);
        return birim;
    }

    static void Bicimlendir(Birim b, string harf, string etiket)
    {
        etiket = etiket.Replace("\"", "");
        if (etiket.Length > 32) etiket = etiket.Substring(0, 32);
        string e;
        // 63. sektörden başlayan bölümü bazı (TRIM destekli) diskler 4 KB kümeyle kabul etmez, o zaman 512 ile denenir
        foreach (int kume in b.Baslangic % 4096 == 0 ? new[] { 4096 } : new[] { 4096, 512 })
        {
            string cikti;
            int kod = Calistir(Path.Combine(Environment.SystemDirectory, "format.com"),
                harf.Substring(0, 2) + " /FS:NTFS /Q /A:" + kume + " /V:MULTIBOOT /X /Y", "\r\n\r\n", 900, out cikti);
            string fs = b.DosyaSistemi(out e);
            Kayit.Yaz("format.com kod " + kod + ", fs=" + fs + ", küme=" + kume + ", başlangıç=" + b.Baslangic / 512);
            if (kod == 0 && fs == "NTFS") { W.SetVolumeLabelW(harf, etiket); return; }
            Kayit.Yaz(cikti);
        }
        try
        {
            using (var ara = new System.Management.ManagementObjectSearcher("SELECT * FROM Win32_Volume"))
                foreach (System.Management.ManagementObject o in ara.Get())
                    if (string.Equals((string)o["DeviceID"], b.Guid, StringComparison.OrdinalIgnoreCase))
                    {
                        object r = o.InvokeMethod("Format", new object[] { "NTFS", true, 4096u, "MULTIBOOT", false });
                        Kayit.Yaz("WMI Format: " + r);
                    }
        }
        catch (Exception ex) { Kayit.Yaz("WMI Format hata: " + ex.Message); }
        if (b.DosyaSistemi(out e) != "NTFS") throw new BicimHata("Büyük bölüm biçimlendirilemedi. Ayrıntı kayıt dosyasında.");
        W.SetVolumeLabelW(harf, etiket);
    }

    // Kaynağın NTFS açılış kodunu ve seri numarasını yeni bölüme geçirir (boyut bilgileri yeninin kalır)
    static void AcilisKoduYaz(Birim b, byte[] vbr, long bolumBoyu)
    {
        using (var h = b.Ac(true))
        {
            bool kilit = Birim.Kilitle(h, 40);
            var s = h.Oku(0, 8192);
            if (Encoding.ASCII.GetString(s, 3, 4) != "NTFS") throw new MbsHata("Yeni bölümün açılış sektörü okunamadı.");
            Buffer.BlockCopy(vbr, 0, s, 0, 3);
            Buffer.BlockCopy(vbr, 0x48, s, 0x48, 8);
            Buffer.BlockCopy(vbr, 0x54, s, 0x54, 8192 - 0x54);
            h.Yaz(0, s);
            try
            {
                h.Komut(0x90083);
                var ilk = new byte[512];
                Buffer.BlockCopy(s, 0, ilk, 0, 512);
                h.Yaz(bolumBoyu - 512, ilk);
            }
            catch (MbsHata e) { Kayit.Yaz("Yedek açılış sektörü yazılamadı: " + e.Message); }
            h.Bosalt();
            h.Komut(0x90020);
            if (kilit) h.Komut(0x9001C);
            Kayit.Yaz("Açılış kodu yazıldı, kilit=" + kilit);
        }
    }

    public static int Calistir(string exe, string arg, string giris, int saniye, out string cikti)
    {
        var p = new Process();
        p.StartInfo = new ProcessStartInfo(exe, arg) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true };
        var sb = new StringBuilder();
        DataReceivedEventHandler al = delegate(object o, DataReceivedEventArgs e) { if (e.Data != null) lock (sb) sb.AppendLine(e.Data); };
        p.OutputDataReceived += al; p.ErrorDataReceived += al;
        p.Start();
        p.BeginOutputReadLine(); p.BeginErrorReadLine();
        try { if (giris != null) p.StandardInput.Write(giris); p.StandardInput.Close(); } catch { }
        if (!p.WaitForExit(saniye * 1000)) { try { p.Kill(); } catch { } cikti = "Zaman aşımı"; return -1; }
        p.WaitForExit();
        lock (sb) cikti = sb.ToString();
        return p.ExitCode;
    }
}

// VHDX dosyasını oluşturur, takar, çıkarır
class SanalDisk : IDisposable
{
    IntPtr h = IntPtr.Zero;
    bool takili;
    public DiskBilgi Disk;

    static IntPtr Bos(int n) { IntPtr p = Marshal.AllocHGlobal(n); for (int i = 0; i < n; i++) Marshal.WriteByte(p, i, 0); return p; }

    static string Aciklama(int e)
    {
        if (e == 32) return "Kalıp dosyası başka bir program tarafından kullanılıyor (Windows'ta takılı olabilir, çıkarıp yeniden dene).";
        if (e == 112) return "Diskte yer kalmadı.";
        return W.Mesaj(e);
    }

    public static SanalDisk Olustur(string yol, long boyut) { return Olustur(yol, boyut, 0); }
    public static SanalDisk Olustur(string yol, long boyut, int fiziksel)
    {
        var s = new SanalDisk();
        var tur = W.Vhdx;
        IntPtr p = Bos(256);
        try
        {
            Marshal.WriteInt32(p, 0, 2);
            Marshal.WriteInt64(p, 24, boyut);
            Marshal.WriteInt32(p, 32, 2 << 20);
            Marshal.WriteInt32(p, 36, 512);
            Marshal.WriteInt32(p, 40, fiziksel);
            int e = W.CreateVirtualDisk(ref tur, yol, 0, IntPtr.Zero, 0, 0, p, IntPtr.Zero, out s.h);
            if (e != 0) throw new MbsHata("Kalıp dosyası oluşturulamadı: " + Aciklama(e));
        }
        finally { Marshal.FreeHGlobal(p); }
        try { s.Tak(); } catch { s.Dispose(); throw; }
        return s;
    }

    public static SanalDisk Ac(string yol)
    {
        var s = new SanalDisk();
        var tur = W.Vhdx;
        IntPtr p = Bos(64);
        try
        {
            Marshal.WriteInt32(p, 0, 2);
            int e = W.OpenVirtualDisk(ref tur, yol, 0, 0, p, out s.h);
            if (e != 0) throw new MbsHata("Kalıp açılamadı: " + Aciklama(e));
        }
        finally { Marshal.FreeHGlobal(p); }
        try { s.Tak(); } catch { s.Dispose(); throw; }
        return s;
    }

    void Tak()
    {
        int e = W.AttachVirtualDisk(h, IntPtr.Zero, 2, 0, IntPtr.Zero, IntPtr.Zero); // 2: harf verme
        if (e != 0) throw new MbsHata("Kalıp takılamadı: " + Aciklama(e));
        takili = true;
        var sb = new StringBuilder(260);
        int n = 520;
        e = W.GetVirtualDiskPhysicalPath(h, ref n, sb);
        if (e != 0) throw new MbsHata("Kalıbın disk numarası alınamadı: " + W.Mesaj(e));
        int no = int.Parse(sb.ToString().Substring(sb.ToString().LastIndexOf("Drive", StringComparison.OrdinalIgnoreCase) + 5));
        for (int i = 0; i < 60 && (Disk = DiskBilgi.Al(no)) == null; i++) Thread.Sleep(250);
        if (Disk == null) throw new MbsHata("Takılan kalıp Windows'ta görünmedi.");
        // Disk çevrimdışı ya da salt okunur geldiyse aç
        try
        {
            using (var d = Ham.Ac(Disk.Yol, true))
            {
                var a = new byte[40];
                a[0] = 40; a[16] = 3; // Attributes=0, Mask=OFFLINE|READ_ONLY
                d.Komut(0x7C0F4, a, null);
                d.Komut(0x70140);
            }
        }
        catch (MbsHata x) { Kayit.Yaz("Çevrimiçi yapma: " + x.Message); }
        Kayit.Yaz("Kalıp takıldı: PhysicalDrive" + no);
    }

    public void Dispose()
    {
        if (h == IntPtr.Zero) return;
        if (takili) { int e = W.DetachVirtualDisk(h, 0, 0); if (e != 0) Kayit.Yaz("Detach: " + e); takili = false; }
        W.CloseHandle(h);
        h = IntPtr.Zero;
    }
}
