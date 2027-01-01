# Gerçek PE ile açılan sahte flash: MBR + NTFS + UEFI:NTFS, takılı bırakılır
$ErrorActionPreference='Stop'
$k="$env:RUNNER_TEMP\mbs"; mkdir $k -Force | Out-Null
"create vdisk file=`"$k\pe.vhdx`" maximum=3000 type=expandable
attach vdisk
convert mbr
create partition primary size=2900
format fs=ntfs label=PETEST quick
active
assign letter=S
create partition primary size=1 id=ef" | Set-Content "$k\d.txt"; diskpart /s "$k\d.txt" | Out-Null; if($LASTEXITCODE){exit 1}
$n=(Get-Partition -DriveLetter S).DiskNumber
C:\Windows\System32\bootsect.exe /nt60 S: /force /mbr | Out-Null
mkdir S:\boot,S:\sources,S:\efi\boot,S:\efi\microsoft\boot | Out-Null
$w=@('C:\Windows\System32\Recovery\Winre.wim','C:\Recovery\WindowsRE\Winre.wim') | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
"PE: $w"; if(!$w){ Get-ChildItem C:\Windows\System32\Recovery -Force; reagentc /info }
if($w){ [IO.File]::Copy($w,'S:\sources\boot.wim',$true); "boot.wim $((Get-Item S:\sources\boot.wim -Force).Length)" }
Copy-Item C:\Windows\Boot\PCAT\bootmgr S:\bootmgr; Copy-Item C:\Windows\Boot\DVD\PCAT\* S:\boot\ -Recurse -Force; Copy-Item C:\Windows\Boot\DVD\EFI\* S:\efi\microsoft\boot\ -Recurse -Force
Copy-Item C:\Windows\Boot\EFI\bootmgfw.efi S:\efi\boot\bootx64.efi; if(!(Test-Path S:\boot\boot.sdi)){ Get-ChildItem C:\Windows\Boot\DVD -Recurse | % FullName }
Invoke-WebRequest https://raw.githubusercontent.com/pbatard/rufus/master/res/uefi/uefi-ntfs.img -OutFile "$k\u.img"; $u=[IO.File]::ReadAllBytes("$k\u.img")
$f=New-Object IO.FileStream("\\.\PhysicalDrive$n",'Open','ReadWrite','ReadWrite'); $f.Position=(Get-Partition -DiskNumber $n | Sort-Object Offset | Select-Object -Last 1).Offset; $f.Write($u,0,1MB); $f.Flush(); $f.Close()
Write-VolumeCache S; "$n" | Set-Content "$k\pe.no"
