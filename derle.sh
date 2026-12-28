#!/bin/sh
# Linux'ta derleme: mono-mcs, binutils-mingw-w64-x86-64, gcc
cd "$(dirname "$0")" && set -e
printf '#!/bin/sh\nexec gcc -E -xc -DRC_INVOKED "$@"\n' > /tmp/rcpp && chmod +x /tmp/rcpp
(cd assets && x86_64-w64-mingw32-windres --preprocessor=/tmp/rcpp -c 65001 -O res app.rc /tmp/app.res)
mcs -codepage:utf8 -langversion:5 -optimize -target:winexe -win32res:/tmp/app.res -r:System.Management.dll -r:System.Core.dll -r:System.Windows.Forms.dll -r:System.Drawing.dll -resource:assets/logo96.png,logo96.png -resource:assets/logo.ico,logo.ico -out:"${1:-MultibootSel.exe}" src/*.cs
