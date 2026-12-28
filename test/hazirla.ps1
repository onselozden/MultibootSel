$ErrorActionPreference='Stop'
$k="$env:RUNNER_TEMP\mbs"; mkdir $k -Force | Out-Null
"create vdisk file=`"$k\kaynak.vhdx`" maximum=6000 type=expandable
attach vdisk
convert mbr
create partition primary size=5900
format fs=ntfs label=MultiBOOTEFIv7 quick
active
assign letter=S
create partition primary size=1 id=ef
create vdisk file=`"$k\gpt.vhdx`" maximum=9000 type=expandable
attach vdisk
convert gpt
create partition primary size=4000
format fs=ntfs label=ESKI quick
assign letter=T
create partition primary size=3000
format fs=fat32 label=ESKI2 quick" | Set-Content "$k\d.txt"
diskpart /s "$k\d.txt"; if($LASTEXITCODE){exit 1}
"eski" | Set-Content T:\eski.txt
Copy-Item C:\Windows\Boot\PCAT\bootmgr S:\bootmgr -Force
mkdir S:\boot,S:\sources,S:\SDI,S:\Araçlar\ğüşİöç,S:\bos | Out-Null
bcdboot C:\Windows /s S: /f ALL; mkdir S:\efi\boot -Force | Out-Null; Copy-Item C:\Windows\Boot\EFI\bootmgfw.efi S:\efi\boot\bootx64.efi -Force
C:\Windows\System32\bootsect.exe /nt60 S: /force /mbr
$r=New-Object Random; $b=New-Object byte[] (1MB)
function D($y,$mb){$f=[IO.File]::Create($y);for($i=0;$i -lt $mb;$i++){$r.NextBytes($b);$f.Write($b,0,$b.Length)};$f.Close()}
D S:\sources\install.wim 700; D S:\boot\boot.wim 90; D S:\Dosbil11PE.wim 40; D S:\SDI\surucu.7z 200
"<x/>" | Set-Content S:\autounattend.xml; "a" | Set-Content "S:\Araçlar\ğüşİöç\dosya ı.txt"
$u='S:\Araçlar\'+('uzunklasor'*8)+'\'+('uzunklasor'*8)+'\'+('uzunklasor'*8); [IO.Directory]::CreateDirectory("\\?\$u")|Out-Null; [IO.File]::WriteAllText("\\?\$u\son.txt","uzun")
takeown /f S:\bootmgr /a; icacls S:\bootmgr /grant '*S-1-5-32-544:F'; attrib +h +s +r S:\bootmgr; attrib +h +s S:\boot; attrib +r S:\boot\boot.wim
# MBR ile ilk bölüm arasına GRUB benzeri veri
$n=(Get-Partition -DriveLetter S).DiskNumber
$f=New-Object IO.FileStream("\\.\PhysicalDrive$n",'Open','ReadWrite','ReadWrite'); $g=New-Object byte[] (32KB); $r.NextBytes($g); $f.Position=512; $f.Write($g,0,$g.Length)
Invoke-WebRequest https://raw.githubusercontent.com/pbatard/rufus/master/res/uefi/uefi-ntfs.img -OutFile "$k\u.img"; $u=[IO.File]::ReadAllBytes("$k\u.img"); "uefi-ntfs $($u.Length)"
$f.Position=(Get-Partition -DiskNumber $n | Sort Offset | Select -Last 1).Offset; $f.Write($u,0,1MB); $f.Flush(); $f.Close()
"select vdisk file=`"$k\kaynak.vhdx`"
detach vdisk
select vdisk file=`"$k\gpt.vhdx`"
detach vdisk" | Set-Content "$k\d.txt"; diskpart /s "$k\d.txt"
