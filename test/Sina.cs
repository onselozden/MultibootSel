// "Test et"in gerçek Windows'ta denemesi: Sina.exe kalip|flash uefi|legacy saniye
using System; using System.Collections.Generic; using System.IO; using System.Security.Cryptography; using System.Threading;
static class Sina
{
    static string Oz(DiskBilgi d) { using (var s = SHA256.Create()) using (var h = Ham.Ac(d.Yol, false)) { long n = d.Boyut / (1 << 20); for (long i = 0; i < n; i++) { var b = h.Oku(i << 20, 1 << 20); s.TransformBlock(b, 0, b.Length, null, 0); } s.TransformFinalBlock(new byte[0], 0, 0); return BitConverter.ToString(s.Hash).Substring(0, 23); } }
    static string OzD(string y) { using (var s = SHA256.Create()) using (var f = File.OpenRead(y)) return BitConverter.ToString(s.ComputeHash(f)).Substring(0, 23); }
    static int Main(string[] a)
    {
        string k = Path.Combine(Environment.GetEnvironmentVariable("RUNNER_TEMP"), "mbs"), kal = Path.Combine(k, "Çok Kalıp, ğüş 7.3.vhdx");
        try
        {
            Console.WriteLine("hız: " + Sinama.Hiz() + " hazır: " + Sinama.Hazir);
            var d = DiskBilgi.Al(int.Parse(File.ReadAllText(Path.Combine(k, "pe.no")).Trim()));
            if (a[0] == "hazirla")
            {
                var f = FlashKaynak.Al(d); if (f.Sorun != null) throw new Exception(f.Sorun);
                Motor.KalipAl(f, Dosya.Tara(f.Harf, null, null), kal, new Ilerleme());
                var t = DateTime.UtcNow; Sinama.Getir(null, new Ilerleme()); Console.WriteLine("indirme " + (DateTime.UtcNow - t).TotalSeconds.ToString("0") + " sn, hazır: " + Sinama.Hazir); return Sinama.Hazir ? 0 : 1;
            }
            bool v = a[0] == "kalip"; string once = v ? OzD(kal) : Oz(d);
            if (!v) foreach (var b in Birim.Hepsi(d.No)) b.Bosalt();
            var il = new Ilerleme(); new Thread(delegate() { Thread.Sleep(int.Parse(a[2]) * 1000); il.Iptal = true; }) { IsBackground = true }.Start();
            var bas = DateTime.UtcNow; string ar = Sinama.Arg(v ? kal : d.Yol, v, a[1] == "uefi", a.Length < 4 || a[3] != "yavas", true), dg = Environment.GetEnvironmentVariable("MBS_DEGIS");
            if (!string.IsNullOrEmpty(dg)) foreach (var x in dg.Split('|')) { var y = x.Split('>'); ar = ar.Replace(y[0], y[1]); }
            Sinama.Calistir(ar, il);
            double sn = (DateTime.UtcNow - bas).TotalSeconds; string sonra = v ? OzD(kal) : Oz(d);
            Console.WriteLine("çalıştı " + sn.ToString("0") + " sn, özet " + once + " / " + sonra + (once == sonra ? "  AYNI" : "  DEĞİŞTİ") + ", geçici kaldı: " + Directory.Exists(Sinama.Kok + "-gecici"));
            return once == sonra && sn >= int.Parse(a[2]) - 1 && !Directory.Exists(Sinama.Kok + "-gecici") ? 0 : 1;
        }
        catch (Exception e) { Console.WriteLine("HATA " + e); return 1; }
    }
}
