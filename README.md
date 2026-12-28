# MultibootSel

Multiboot flash'ının kalıbını alan, kalıbın içini klasör gibi düzenleten ve istediğin flash'a yükleyen Windows programı.

- **Kalıp al:** Çalışan flash'ından klasör ve dosyaları tikleyerek seçersin (gizli ve sistem dosyaları hep görünür). Tek düğmeyle Windows kurulum WIM'leri dışarıda kalır. Flash'a dokunulmaz.
- **Kalıbı düzenle:** Kalıp sanal disk (VHDX) olarak takılır; dosya ekle, sil, değiştir.
- **Flash'a yükle:** Flash'ı baştan kurar: bölümler, MBR ve NTFS açılış kodu, GRUB alanı, küçük EFI bölümü. Flash boyutu farklı olabilir. Sadece USB diskler listelenir, silmeden önce sorar.
- **Flash'ı güncelle:** Yalnız değişen dosyaları yazar, flash'a sonradan atılanlara dokunmaz.

Kaynak flash: MBR, bir büyük NTFS bölüm ve (varsa) küçük açılış bölümleri. Windows 10 ve 11, yönetici yetkisi gerekir.

**Hazırlayan: Önsel Özden**
