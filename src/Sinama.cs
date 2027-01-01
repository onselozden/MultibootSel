// MultibootSel - Test Et: kalıbı ya da takılı flash'ı QEMU sanal bilgisayarında açar.
// Kaynak diske yazılmaz: bütün değişiklikler geçici dosyaya gider, pencere kapanınca silinir.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

enum HizDurum { Acik, Kapali, BiosKapali, Bekliyor }

static class Sinama
{
    public const string Adres = "https://raw.githubusercontent.com/onselozden/MultibootSel/qemu/qemu.zip";
    public const string Ozet = "dab43712bbd512cc0659da70c763a4796f11243a3527ff1cdfd95309a8a20151"; // qemu.zip SHA-256
    public const long ZipBoyu = 44988856;
    // Program yönetici yetkisiyle çalıştırdığı için yalnız yöneticinin yazabildiği yerde durur
    public static string Kok = Path.Combine(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "MultibootSel"), "qemu");
    static string Exe { get { return Path.Combine(Kok, "qemu-system-x86_64.exe"); } }
    static string Isaret { get { return Path.Combine(Kok, "ozet.txt"); } }
    public static bool Hazir { get { try { return File.Exists(Exe) && File.ReadAllText(Isaret).Trim() == Ozet; } catch (Exception) { return false; } } }

    // ---------- QEMU'yu getir ----------
    static string OzetAl(string y) { using (var s = SHA256.Create()) using (var f = File.OpenRead(y)) return BitConverter.ToString(s.ComputeHash(f)).Replace("-", "").ToLowerInvariant(); }

    public static void Getir(string yandaki, Ilerleme il)
    {
        string ust = Path.GetDirectoryName(Kok), zip = Path.Combine(ust, "qemu.indir"), yeni = Kok + ".yeni";
        Directory.CreateDirectory(ust);
        try
        {
            if (yandaki != null && File.Exists(yandaki) && OzetAl(yandaki) == Ozet) File.Copy(yandaki, zip, true);
            else Indir(zip, il);
            if (OzetAl(zip) != Ozet) throw new MbsHata("İnen test motoru doğrulanamadı. Biraz sonra yeniden dene.");
            il.Asama = "Test motoru açılıyor"; il.Dosya = "";
            if (Directory.Exists(yeni)) Directory.Delete(yeni, true);
            Directory.CreateDirectory(yeni);
            string kok = Path.GetFullPath(yeni) + "\\";
            using (var a = new ZipArchive(File.OpenRead(zip), ZipArchiveMode.Read))
                foreach (var e in a.Entries)
                {
                    il.Bak();
                    string ad = e.FullName.Replace('/', '\\'); if (ad.StartsWith("qemu\\")) ad = ad.Substring(5);
                    if (ad.Length == 0 || ad.EndsWith("\\")) continue;
                    string h = Path.GetFullPath(Path.Combine(yeni, ad));
                    if (!h.StartsWith(kok, StringComparison.OrdinalIgnoreCase)) throw new MbsHata("Test motorunun zip'i bozuk.");
                    Directory.CreateDirectory(Path.GetDirectoryName(h));
                    using (var i = e.Open()) using (var o = File.Create(h)) i.CopyTo(o);
                }
            File.WriteAllText(Path.Combine(yeni, "ozet.txt"), Ozet);
            if (Directory.Exists(Kok)) Directory.Delete(Kok, true);
            Directory.Move(yeni, Kok);
        }
        catch (UnauthorizedAccessException e) { throw new MbsHata("Test motoru yerine konamadı: " + e.Message); }
        finally
        {
            try { File.Delete(zip); } catch (Exception) { }
            try { if (Directory.Exists(yeni)) Directory.Delete(yeni, true); } catch (Exception) { }
        }
    }

    static void Indir(string hedef, Ilerleme il)
    {
        il.Asama = "Test motoru (QEMU) indiriliyor. Yalnız ilk testte olur."; il.Toplam = ZipBoyu;
        try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | (SecurityProtocolType)12288; } catch (Exception) { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; }
        for (int deneme = 0; ; deneme++)
            try
            {
                var r = (HttpWebRequest)WebRequest.Create(Adres); r.UserAgent = "MultibootSel"; r.Timeout = 20000; r.ReadWriteTimeout = 30000;
                try { if (r.Proxy != null) r.Proxy.Credentials = CredentialCache.DefaultCredentials; } catch (Exception) { }
                Interlocked.Exchange(ref il.Yapilan, 0);
                using (var c = r.GetResponse()) using (var s = c.GetResponseStream()) using (var o = File.Create(hedef))
                {
                    if (c.ContentLength > 0) il.Toplam = c.ContentLength;
                    var b = new byte[65536]; int n;
                    while ((n = s.Read(b, 0, b.Length)) > 0) { il.Bak(); o.Write(b, 0, n); Interlocked.Add(ref il.Yapilan, n); }
                }
                return;
            }
            catch (WebException e)
            {
                Kayit.Yaz("QEMU indirme: " + e.Message);
                if (deneme >= 2) throw new MbsHata("Test motoru indirilemedi. İnterneti kontrol et.\r\n" + e.Message);
                Thread.Sleep(1500);
            }
            catch (IOException e)
            {
                Kayit.Yaz("QEMU indirme: " + e.Message);
                if (deneme >= 2) throw new MbsHata("Test motoru indirilemedi: " + e.Message);
                Thread.Sleep(1500);
            }
    }

    // ---------- Hızlandırma (Windows Hipervizör Platformu) ----------
    [DllImport("WinHvPlatform.dll")] static extern int WHvGetCapability(int kod, byte[] b, int n, out int yazilan);
    public static HizDurum Hiz()
    {
        bool dll = false;
        try { var b = new byte[16]; int n; dll = true; if (WHvGetCapability(0, b, b.Length, out n) == 0 && BitConverter.ToInt32(b, 0) != 0) return HizDurum.Acik; }
        catch (DllNotFoundException) { dll = false; }
        catch (EntryPointNotFoundException) { dll = false; }
        // Hipervizör çalışmıyorsa BIOS ayarı okunabilir
        try
        {
            using (var a = new System.Management.ManagementObjectSearcher("SELECT VirtualizationFirmwareEnabled FROM Win32_Processor"))
                foreach (System.Management.ManagementObject o in a.Get()) { object v = o["VirtualizationFirmwareEnabled"]; if (v is bool && !(bool)v && !HipervizorVar()) return HizDurum.BiosKapali; }
        }
        catch (Exception e) { Kayit.Yaz("Sanallaştırma sorgusu: " + e.Message); }
        return dll ? HizDurum.Bekliyor : HizDurum.Kapali;
    }
    static bool HipervizorVar()
    {
        using (var a = new System.Management.ManagementObjectSearcher("SELECT HypervisorPresent FROM Win32_ComputerSystem"))
            foreach (System.Management.ManagementObject o in a.Get()) { object v = o["HypervisorPresent"]; if (v is bool && (bool)v) return true; }
        return false;
    }
    public static void HizAc(Ilerleme il)
    {
        il.Asama = "Windows'un sanallaştırma özelliği açılıyor. Birkaç dakika sürebilir."; string c;
        int k = DiskIsi.Calistir(Path.Combine(Environment.SystemDirectory, "dism.exe"), "/online /enable-feature /featurename:HypervisorPlatform /all /norestart /quiet", null, 1200, out c);
        Kayit.Yaz("HypervisorPlatform: " + k + " " + c.Trim());
        if (k != 0 && k != 3010) throw new MbsHata("Özellik açılamadı (kod " + k + "). Ayrıntı kayıt dosyasında.");
        k = DiskIsi.Calistir(Path.Combine(Environment.SystemDirectory, "bcdedit.exe"), "/set hypervisorlaunchtype auto", null, 60, out c);
        Kayit.Yaz("hypervisorlaunchtype: " + k + " " + c.Trim());
    }

    // ---------- Çalıştır ----------
    [StructLayout(LayoutKind.Sequential)] class Bellek { public int Boy = 64; public uint Yuk; public ulong Top, Bos, a, b, c, d, e; }
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx([In, Out] Bellek b);
    static int BellekMb()
    {
        var m = new Bellek(); if (!GlobalMemoryStatusEx(m)) return 2048;
        long bos = (long)(m.Bos >> 20); return bos > 7000 ? 4096 : bos > 5000 ? 3072 : bos > 3000 ? 2048 : 1536;
    }
    static string T(string y) { return "\"" + y.Replace(",", ",,") + "\""; }

    static string Gecici { get { return Kok + "-gecici"; } }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern byte CreateSymbolicLinkW(string bag, string hedef, uint tur);
    // QEMU dosya adındaki Türkçe harfleri her Windows'ta tanımaz: öyleyse düz adlı bir bağ üzerinden açılır
    static string DuzAd(string y)
    {
        try { if (Directory.Exists(Gecici)) Directory.Delete(Gecici, true); } catch (Exception) { }
        bool duz = true; foreach (char c in y) if (c > 126) duz = false; if (duz) return y;
        Directory.CreateDirectory(Gecici); string b = Path.Combine(Gecici, "kalip.vhdx");
        if (CreateSymbolicLinkW(b, y, 0) == 0) throw new MbsHata("Kalıbın adındaki Türkçe harfler yüzünden test açılamadı. Kalıp dosyasının adını sade yap.\r\n" + W.Mesaj(Marshal.GetLastWin32Error()));
        return b;
    }

    // disk: \\.\PhysicalDriveN ya da .vhdx yolu
    public static string Arg(string disk, bool vhdx, bool uefi, bool hizli, bool bosDisk)
    {
        if (vhdx) disk = DuzAd(disk); string s = Path.Combine(Kok, "share"); var a = new StringBuilder();
        a.Append("-name \"MultibootSel Test\" -L " + T(s).Replace(",,", ",") + " -machine q35 -m " + BellekMb());
        a.Append(" -smp " + Math.Max(1, Math.Min(4, Environment.ProcessorCount / 2)));
        a.Append(hizli ? " -accel whpx -cpu host" : " -accel tcg,thread=multi -cpu Westmere");
        a.Append(" -rtc base=localtime -vga std -display gtk -nic none -monitor none -serial none -parallel none -boot menu=off");
        if (uefi) a.Append(" -drive if=pflash,format=raw,readonly=on,file=" + T(Path.Combine(s, "edk2-x86_64-code.fd")) + " -drive if=pflash,format=raw,snapshot=on,file=" + T(Path.Combine(s, "edk2-i386-vars.fd")));
        a.Append(" -device qemu-xhci -device usb-tablet");
        a.Append(" -drive if=none,id=d,snapshot=on,format=" + (vhdx ? "vhdx" : "raw") + ",file=" + T(disk));
        a.Append(" -device usb-storage,drive=d,removable=on,bootindex=1");
        // Boş 64 GB disk: dosya tutmaz, yazılan geçici dosyaya gider
        if (bosDisk) a.Append(" -drive if=none,id=b,driver=null-co,size=64G,read-zeroes=on,snapshot=on -device ide-hd,drive=b,bus=ide.1,bootindex=9");
        return a.ToString();
    }

    // Pencere kapanana kadar bekler. Açılamazsa MbsHata.
    public static void Calistir(string arg, Ilerleme il)
    {
        string gecici = Gecici; Directory.CreateDirectory(gecici);
        Kayit.Yaz("Test: " + arg);
        var p = new Process(); var hata = new StringBuilder();
        p.StartInfo = new ProcessStartInfo(Exe, arg) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true, RedirectStandardOutput = true, WorkingDirectory = Kok };
        p.StartInfo.EnvironmentVariables["TEMP"] = gecici; p.StartInfo.EnvironmentVariables["TMP"] = gecici;
        DataReceivedEventHandler al = delegate(object o, DataReceivedEventArgs e) { if (e.Data != null) lock (hata) if (hata.Length < 8000) hata.AppendLine(e.Data); };
        p.ErrorDataReceived += al; p.OutputDataReceived += al;
        try
        {
            p.Start(); p.BeginErrorReadLine(); p.BeginOutputReadLine();
            il.Asama = "Sanal bilgisayar açık.\r\nPenceresini kapatınca test biter.";
            while (!p.WaitForExit(200)) if (il.Iptal) { try { p.Kill(); } catch (Exception) { } p.WaitForExit(5000); return; }
            p.WaitForExit();
            string h; lock (hata) h = hata.ToString().Trim();
            Kayit.Yaz("Test bitti, kod " + p.ExitCode + (h.Length > 0 ? "\r\n" + h : ""));
            if (p.ExitCode != 0) throw new MbsHata(Acikla(h, p.ExitCode));
        }
        finally { p.Dispose(); for (int i = 0; i < 10; i++) try { Directory.Delete(gecici, true); break; } catch (Exception) { Thread.Sleep(200); } }
    }
    static string Acikla(string h, int kod)
    {
        if (h.IndexOf("WHPX", StringComparison.OrdinalIgnoreCase) >= 0 && h.IndexOf("warning", StringComparison.OrdinalIgnoreCase) < 0 || h.Contains("Unexpected VP exit")) return "Hızlandırma bu bilgisayarda sorun çıkardı.\r\n\"Hızlandırma\"yı kapatıp yeniden dene (yavaş açılır).";
        string son = "kod " + kod; foreach (var s in h.Split('\n')) { var x = s.Trim(); if (x.Length > 0 && x.IndexOf("warning", StringComparison.OrdinalIgnoreCase) < 0) son = x; }
        int i = son.IndexOf(".exe: "); if (i >= 0) son = son.Substring(i + 6);
        return "Sanal bilgisayar açılamadı ya da kapandı.\r\n" + son;
    }
}
