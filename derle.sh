#!/bin/sh
# Linux'ta derleme: mono-mcs, binutils-mingw-w64-x86-64, gcc, NuGet başvuruları
cd "$(dirname "$0")" && set -e
printf '#!/bin/sh\nexec gcc -E -xc -DRC_INVOKED "$@"\n' > /tmp/rcpp && chmod +x /tmp/rcpp
(cd assets && x86_64-w64-mingw32-windres --preprocessor=/tmp/rcpp -c 65001 -O res app.rc /tmp/app.res)
# Gerçek .NET Framework 4.5 başvuruları: mono'nunkiyle derlenirse Windows'ta olmayan metotlar seçilebiliyor
R=${NETREF:-$HOME/ref/build/.NETFramework/v4.5}
[ -f "$R/mscorlib.dll" ] || { echo "NuGet: microsoft.netframework.referenceassemblies.net45 gerekli"; exit 1; }
mcs -noconfig -nostdlib -r:$R/mscorlib.dll -r:$R/System.dll -r:$R/System.Management.dll -r:$R/System.Core.dll -r:$R/System.Windows.Forms.dll -r:$R/System.Drawing.dll -r:$R/System.IO.Compression.dll \
-codepage:utf8 -langversion:5 -optimize -target:winexe -win32res:/tmp/app.res -resource:assets/logo96.png,logo96.png -resource:assets/logo.ico,logo.ico -out:"${1:-MultibootSel.exe}" src/*.cs
