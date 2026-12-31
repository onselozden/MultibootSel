// Gerçek sanal disklerle uçtan uca deneme (GitHub Actions'ta çalışır)
using System; using System.Collections.Generic; using System.IO; using System.Security.Cryptography; using System.Text;
static class Test
{
    static int hata;
    static void Bak(bool ok, string ne) { Console.WriteLine((ok ? "  OK   " : "  HATA ") + ne); if (!ok) hata++; }
    static string Oz(string y) { using (var s = SHA256.Create()) using (var f = new FileStream(y, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) return BitConverter.ToString(s.ComputeHash(f)); }
    static bool Esit(byte[] a, int ao, byte[] b, int bo, int n) { for (int i = 0; i < n; i++) if (a[ao + i] != b[bo + i]) return false; return true; }
    static void Yazdir(List<Fark> l, List<Dugum> k) { foreach (var x in l) Console.WriteLine("    " + x.Tur + " " + x.Yol + (x.FlashYeni ? " (flash yeni)" : "")); foreach (var x in k) Console.WriteLine("    kalır " + x.Yol); }
    static int Main(string[] a)
    {
        Kayit.Ekrana = true;
        try { Console.WriteLine("##### 2048 #####"); Calis(a[0], false); Console.WriteLine("##### 63 #####"); Calis(a[0], true); } catch (Exception e) { Console.WriteLine(e); hata++; }
        Console.WriteLine(hata == 0 ? "TAMAMI GEÇTİ" : hata + " HATA");
        return hata == 0 ? 0 : 1;
    }
    static void Calis(string kl, bool eski)
    {
        string kalip = Path.Combine(kl, "Çok Kalıp 7.3.vhdx");
        Yerlesim ky; string srcHarf;
        using (var src = SanalDisk.Ac(Path.Combine(kl, "kaynak.vhdx")))
        {
            Birim.Bekle(src.Disk.No, 1 << 20, 20);
            var f = FlashKaynak.Al(src.Disk);
            Bak(f.Sorun == null, "kaynak flash okundu " + f.Sorun + " harf=" + f.Harf + " etiket=" + f.Etiket);
            srcHarf = f.Harf;
            ky = Yerlesim.Oku(src.Disk, true);
            SanalDisk e63 = null;
            if (eski)
            {
                // Eski usul: büyük bölüm 63. sektörden başlar
                foreach (var x in Directory.GetFiles(kl, "bos.vhdx")) File.Delete(x);
                e63 = SanalDisk.Olustur(Path.Combine(kl, "e63.vhdx"), 6L << 30, 512);
                ky.Etiket = f.Etiket; ky.Ana.Bas = 63; Array.Resize(ref ky.Bosluk, 62 * 512);
                string h63; var b63 = DiskIsi.Kur(e63.Disk, ky, ky.Uyarla(e63.Disk.Boyut, 1 << 20), ky.Imza ^ 0x55, false, out h63);
                Dosya.AgacKopyala(srcHarf, Dosya.Tara(srcHarf, null, null), h63, new Ilerleme());
                b63.Bosalt();
                f = FlashKaynak.Al(e63.Disk); srcHarf = f.Harf; ky = Yerlesim.Oku(e63.Disk, true);
                Bak(f.Sorun == null && ky.Ana.Bas == 63, "63'ten başlayan kaynak " + f.Sorun);
            }
            using (e63)
            {
            var h = new List<string>();
            var ag = Dosya.Tara(f.Harf, null, h);
            foreach (var x in h) Console.WriteLine("    tarama: " + x);
            foreach (var c in ag.Cocuklar) Console.WriteLine("    " + c.Ad + " " + Yaz.Boyut(c.Boyut) + (c.Gizli ? " gizli" : "") + " tik=" + c.Secim);
            Bak(ag.Bul("bootmgr") != null && ag.Bul("bootmgr").Gizli, "gizli sistem dosyası listede");
            ag.Bul("SDI").Sec(false);
            Bak(Motor.KurulumWimi(ag.Bul(@"sources\install.wim")) && !Motor.KurulumWimi(ag.Bul(@"boot\boot.wim")) && !Motor.KurulumWimi(ag.Bul("Dosbil11PE.wim")), "kurulum WIM ayrımı");
            var il = new Ilerleme();
            Motor.KalipAl(f, ag, kalip, il);
            Bak(il.Yapilan == il.Toplam, "ilerleme " + il.Yapilan + "/" + il.Toplam);
            Console.WriteLine("    kalıp dosyası " + Yaz.Boyut(new FileInfo(kalip).Length));
            // iptal
            il = new Ilerleme { Iptal = true };
            try { Motor.KalipAl(f, ag, Path.Combine(kl, "iptal.vhdx"), il); Bak(false, "iptal"); } catch (IptalHata) { Bak(!File.Exists(Path.Combine(kl, "iptal.vhdx.yarim")) && !File.Exists(Path.Combine(kl, "iptal.vhdx")), "iptal temiz bıraktı"); }

            string[] hedefler = { "bos.vhdx", "gpt.vhdx" };
            foreach (var hd in hedefler)
            {
                Console.WriteLine("== hedef " + hd);
                using (var t = hd == "bos.vhdx" ? SanalDisk.Olustur(Path.Combine(kl, hd), 3L << 30, 512) : SanalDisk.Ac(Path.Combine(kl, hd)))
                using (var k = Kalip.Ac(kalip))
                {
                    var ka = Dosya.Tara(k.Harf, null, null);
                    Bak(ka.Bul("SDI") == null && ka.Bul("sources") != null, "kalıpta SDI yok, sources var");
                    il = new Ilerleme();
                    string harf = Motor.Yukle(k, ka, t.Disk, il);
                    Denetim(ky, t.Disk, srcHarf, harf);
                    if (hd != "bos.vhdx") continue;
                    // --- güncelleme ---
                    var ff = FlashKaynak.Al(t.Disk);
                    string n; Bak(Motor.Guncellenebilir(k, ff, out n), "güncellenebilir " + n);
                    var kal = new List<Dugum>(); var har = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    var l = Motor.Karsilastir(k, ff, kal, har, new Ilerleme());
                    Yazdir(l, kal);
                    Bak(l.Count == 0 && kal.Count == 0, "yeni yüklenen flash'ta fark yok");
                    Directory.CreateDirectory(harf + "SDI"); File.WriteAllText(harf + @"SDI\benim.txt", "x"); File.WriteAllText(harf + @"sources\benim2.txt", "x");
                    File.SetAttributes(k.Harf + @"boot\boot.wim", FileAttributes.Normal);
                    File.WriteAllText(k.Harf + @"boot\boot.wim", "yeni boot");
                    File.SetAttributes(k.Harf + @"boot\boot.wim", FileAttributes.ReadOnly);
                    Directory.CreateDirectory(k.Harf + @"yeni\alt"); File.WriteAllText(k.Harf + @"yeni\alt\dosya.txt", "1");
                    Dosya.Sil(k.Harf + "autounattend.xml");
                    string cc; DiskIsi.Calistir("icacls.exe", harf + "boot\\boot.wim /inheritance:r /grant *S-1-5-32-545:R", null, 60, out cc);
                    DiskIsi.Calistir("icacls.exe", harf + "boot\\boot.wim /setowner *S-1-5-18", null, 60, out cc);
                    kal.Clear();
                    l = Motor.Karsilastir(k, ff, kal, har, new Ilerleme());
                    Yazdir(l, kal);
                    Bak(l.Count == 3 && kal.Count == 2, "3 fark, 2 dokunulmayacak");
                    Motor.Guncelle(k, ff, l, new Ilerleme());
                    Bak(File.ReadAllText(harf + @"boot\boot.wim") == "yeni boot" && File.Exists(harf + @"yeni\alt\dosya.txt") && !File.Exists(harf + "autounattend.xml") && File.Exists(harf + @"SDI\benim.txt"), "güncelleme doğru");
                    kal.Clear();
                    l = Motor.Karsilastir(k, ff, kal, har, new Ilerleme());
                    Bak(l.Count == 0 && kal.Count == 2, "ikinci karşılaştırmada fark yok");
                    // --- iki yön: hangisi güncel? ---
                    var ky2 = Motor.Kiyasla(k, ff, new Ilerleme());
                    Bak(ky2.Ayni == false && !ky2.FlashaDogru && ky2.FlashYeni == 0 && ky2.KalipYeni == 0, "yalnız flash'ta yeni dosya: yön flash -> kalıp");
                    Bak(ky2.KalibaYaz.Exists(delegate(Fark x) { return x.Yol == @"sources\benim2.txt" && x.Tikli; }) && ky2.KalibaYaz.Exists(delegate(Fark x) { return x.Yol == "SDI" && !x.Tikli; }), "bilinen klasördeki yeni dosya tikli, SDI tiksiz");
                    File.WriteAllText(harf + @"boot\yeni.txt", "flash"); File.WriteAllText(harf + "Dosbil11PE.wim", "flashta yeni pe"); File.SetLastWriteTime(harf + "Dosbil11PE.wim", DateTime.Now.AddMinutes(5));
                    File.WriteAllText(harf + @"sources\install11.wim", "w"); Directory.CreateDirectory(harf + @"sources\alt"); File.WriteAllText(harf + @"sources\alt\a.txt", "a"); File.WriteAllText(harf + @"sources\alt\install.esd", "b");
                    ky2 = Motor.Kiyasla(k, ff, new Ilerleme());
                    foreach (var x in ky2.KalibaYaz) Console.WriteLine("    " + (x.Tikli ? "[x] " : "[ ] ") + x.Yol + " | " + x.Not);
                    Bak(!ky2.FlashaDogru && ky2.FlashYeni == 1, "flash daha güncel bulundu");
                    var ters = ky2.FlashaYaz.Find(delegate(Fark x) { return x.Yol == "Dosbil11PE.wim"; });
                    Bak(!ters.Tikli && ters.Eskitir, "eskiyi yeniye yazma tiksiz");
                    var tik = ky2.KalibaYaz.FindAll(delegate(Fark x) { return x.Tikli; });
                    Motor.KalibiGuncelle(k, ff, tik, new Ilerleme());
                    Bak(File.ReadAllText(k.Harf + "Dosbil11PE.wim") == "flashta yeni pe" && File.Exists(k.Harf + @"boot\yeni.txt") && File.Exists(k.Harf + @"sources\benim2.txt") && File.Exists(k.Harf + @"sources\alt\a.txt")
                        && !File.Exists(k.Harf + @"sources\alt\install.esd") && !File.Exists(k.Harf + @"sources\install11.wim") && !Directory.Exists(k.Harf + "SDI"), "kalıp flash'tan güncellendi, WIM ve SDI girmedi");
                    ky2 = Motor.Kiyasla(k, ff, new Ilerleme());
                    foreach (var x in ky2.KalibaYaz) Console.WriteLine("    " + (x.Tikli ? "[x] " : "[ ] ") + x.Yol + " | " + x.Not);
                    Bak(ky2.Ayni, "ikinci karşılaştırma: ikisi de güncel");
                    File.WriteAllText(k.Harf + "Dosbil11PE.wim", "kalıpta daha yeni"); File.SetLastWriteTime(k.Harf + "Dosbil11PE.wim", DateTime.Now.AddMinutes(9));
                    ky2 = Motor.Kiyasla(k, ff, new Ilerleme());
                    Bak(ky2.FlashaDogru && ky2.KalipYeni == 1 && ky2.FlashaYaz[0].Tikli, "kalıp daha güncel bulundu");
                    foreach (var z in new[] { @"boot\yeni.txt", @"sources\benim2.txt", @"sources\alt" }) Dosya.Sil(k.Harf + z);
                    Dosya.Kopyala(srcHarf + "Dosbil11PE.wim", k.Harf + "Dosbil11PE.wim", new FileInfo(srcHarf + "Dosbil11PE.wim").Length, new Ilerleme());
                    Dosya.Kopyala(srcHarf + "autounattend.xml", k.Harf + "autounattend.xml", 6, new Ilerleme());
                    Dosya.Kopyala(srcHarf + @"boot\boot.wim", k.Harf + @"boot\boot.wim", new FileInfo(srcHarf + @"boot\boot.wim").Length, new Ilerleme());
                    using (var fs = File.OpenRead(k.Harf + "bootmgr")) Bak(k.Kullanimda(), "açık dosya fark edildi");
                    Bak(!k.Kullanimda(), "açık dosya yokken boşta");
                    // sığmama
                    try { Motor.SigarMi(k.Y, ka, new DiskBilgi { Boyut = 300 << 20, Sektor = 512 }); Bak(false, "sığmama"); } catch (MbsHata e) { Bak(true, e.Message); }
                }
            }
        }
        }
        using (var k = Kalip.Ac(kalip)) { Dosya.Sil(k.Harf + "sources"); Bak(!Directory.Exists(k.Harf + "sources"), "kalıptan klasör silindi"); }
        Console.WriteLine("    küçült: " + Motor.Kucult(kalip, new Ilerleme()));
        Bak(new FileInfo(kalip).Length < 350L << 20, "küçültme işe yaradı");
        using (var k = Kalip.Ac(kalip)) Bak(File.Exists(k.Harf + "bootmgr"), "küçültülen kalıp açılıyor");
        try { Kalip.Ac(Path.Combine(kl, "kaynak.vhdx")).Dispose(); Bak(false, "yabancı vhdx"); } catch (MbsHata e) { Bak(true, "yabancı vhdx: " + e.Message); }
    }
    static void Denetim(Yerlesim k, DiskBilgi d, string srcHarf, string harf)
    {
        var y = Yerlesim.Oku(d, true);
        Bak(y.Imza == k.Imza, "disk imzası aynı");
        Bak(Esit(y.Mbr, 0, k.Mbr, 0, 440), "MBR açılış kodu aynı");
        Bak(y.Bosluk.Length >= k.Bosluk.Length && Esit(y.Bosluk, 0, k.Bosluk, 0, k.Bosluk.Length), "GRUB alanı aynı (" + k.Bosluk.Length + ")");
        Bak((y.Ana.Bas == k.Ana.Bas || (k.Ana.Bas == 63 && y.Ana.Bas == 2048)) && y.Ana.Aktif == k.Ana.Aktif && y.Ana.Tur == k.Ana.Tur, "ana bölüm yeri/aktifliği (" + k.Ana.Bas + " -> " + y.Ana.Bas + ")");
        Bak(Esit(y.Vbr, 0x54, k.Vbr, 0x54, 8192 - 0x54) && Esit(y.Vbr, 0x48, k.Vbr, 0x48, 8), "NTFS açılış kodu ve seri no aynı");
        var a = y.Bolumler.Find(delegate(Bolum b) { return !b.Ana; }); var c = k.Bolumler.Find(delegate(Bolum b) { return !b.Ana; });
        Bak(a != null && a.Adet == c.Adet && Esit(a.Veri, 512, c.Veri, 512, c.Veri.Length - 512), "küçük bölüm aynı");
        Bak(((long)a.Bas + a.Adet) * 512 <= d.Boyut && ((long)y.Ana.Bas + y.Ana.Adet) <= a.Bas, "bölümler taşmıyor, çakışmıyor");
        Bak(new DriveInfo(harf).VolumeLabel == "MultiBOOTEFIv7", "etiket " + new DriveInfo(harf).VolumeLabel);
        var s = Dosya.Tara(srcHarf, null, null); s.Bul("SDI").Sec(false);
        var h = Dosya.Tara(harf, null, null);
        var l = new List<Dugum>(); s.SeciliDosyalar(l);
        int kotu = 0;
        foreach (var x in l)
        {
            var z = h.Bul(x.Yol);
            if (z == null || z.Zaman != x.Zaman || (z.Oznitelik & 7) != (x.Oznitelik & 7) || z.Boyut != x.Boyut) { kotu++; Console.WriteLine("    farklı: " + x.Yol); continue; }
            if (x.Yol.Length < 200 && Oz(srcHarf + x.Yol) != Oz(harf + x.Yol)) { kotu++; Console.WriteLine("    içerik farklı: " + x.Yol); }
        }
        Bak(kotu == 0, l.Count + " dosya: içerik, tarih, gizli/sistem özelliği aynı");
        string ck; int kod = DiskIsi.Calistir(Path.Combine(Environment.SystemDirectory, "chkdsk.exe"), harf.Substring(0, 2), null, 300, out ck);
        Bak(kod == 0, "chkdsk kod " + kod); if (kod != 0) Console.WriteLine(ck);
    }
}
