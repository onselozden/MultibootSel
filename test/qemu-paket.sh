#!/bin/bash
# MSYS2'nin resmi QEMU paketinden yalnız gereken dosyaları toplar: $1 hedef klasör
set -e
P=mingw-w64-ucrt-x86_64
pacman -S --noconfirm --needed $P-qemu $P-ncurses $P-binutils >/dev/null 2>&1
pacman -Q $P-qemu
K=/ucrt64; H=$1; rm -rf $H; mkdir -p $H/share
cp $K/bin/qemu-system-x86_64.exe $H/
[ -f $K/bin/SDL3.dll ] && cp $K/bin/SDL3.dll $H/ || true   # SDL2.dll bunu sonradan yükler
# Bağımlılıkların tamamı: ad ad, hepsi bitene kadar
yeni=1; while [ $yeni = 1 ]; do yeni=0
  for d in $(for f in $H/*.exe $H/*.dll; do [ -f $f ] && objdump -p $f | awk '/DLL Name:/{print $3}'; done | sort -u); do
    [ -f "$K/bin/$d" ] && [ ! -f "$H/$d" ] && { cp "$K/bin/$d" $H/; yeni=1; } || true
  done
done
for d in $(for f in $H/*.exe $H/*.dll; do objdump -p $f | awk '/DLL Name:/{print $3}'; done | sort -u); do
  [ -f "$H/$d" ] || [ -f "/c/Windows/System32/$d" ] || case "$d" in api-ms-*|ext-ms-*) ;; *) echo "EKSIK $d: $(grep -l "$d" $H/* | tr '\n' ' ')";; esac
done
S=$K/share/qemu
for f in bios-256k.bin vgabios-stdvga.bin kvmvapic.bin edk2-x86_64-code.fd edk2-i386-vars.fd edk2-licenses.txt; do cp $S/$f $H/share/; done
cp $K/share/licenses/qemu/COPYING $H/COPYING.txt 2>/dev/null || ls $K/share/licenses/qemu
printf 'QEMU (GPL-2.0), MSYS2 paketi: %s\r\nhttps://www.qemu.org  Kaynak kod: https://github.com/msys2/MINGW-packages/tree/master/mingw-w64-qemu ve https://download.qemu.org\r\n' "$(pacman -Q $P-qemu)" > $H/BENIOKU.txt
strip $H/*.exe || true
ls $H | wc -l; du -sh $H
