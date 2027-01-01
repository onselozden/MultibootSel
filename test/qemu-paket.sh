#!/bin/bash
# MSYS2'nin resmi QEMU paketinden yalnız gereken dosyaları toplar
set -e
pacman -S --noconfirm --needed mingw-w64-ucrt-x86_64-qemu mingw-w64-ucrt-x86_64-ntldd >/dev/null 2>&1 || pacman -S --noconfirm --needed mingw-w64-ucrt-x86_64-qemu mingw-w64-ucrt-x86_64-ntldd
pacman -Q mingw-w64-ucrt-x86_64-qemu
K=/ucrt64; H=$1; rm -rf $H; mkdir -p $H/share
cp $K/bin/qemu-system-x86_64.exe $H/
ntldd -R $H/qemu-system-x86_64.exe | tr '\\' '/' | grep -oiE '[a-z]:/[^ ]*ucrt64/bin/[^ ]*\.dll' | sort -u | while read f; do cp "$(cygpath -u "$f")" $H/; done
S=$K/share/qemu; [ -d $S ] || S=$(dirname $(pacman -Ql mingw-w64-ucrt-x86_64-qemu | awk '{print $2}' | grep 'bios-256k.bin$'))
echo "firmware $S"; ls $S | head -100
for f in bios-256k.bin vgabios-stdvga.bin vgabios-virtio.bin kvmvapic.bin edk2-x86_64-code.fd edk2-i386-vars.fd edk2-licenses.txt; do cp $S/$f $H/share/ || true; done
strip $H/*.exe || true
ls -laS $H | head -90; du -sh $H
