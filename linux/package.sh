#!/bin/bash
# Makes TopNotch-Linux.deb in this folder. Runs on Ubuntu, after linux/app was built (see build.ps1).
set -euo pipefail
cd "$(dirname "$0")"
version=$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' TopNotch.Linux/TopNotch.Linux.csproj)
root=$(mktemp -d)
trap 'rm -rf "$root"' EXIT
chmod 755 "$root"

install -d "$root"/usr/{lib,bin,share/applications,share/icons/hicolor/scalable/apps,share/doc/topnotch} "$root/DEBIAN"
cp -r app "$root/usr/lib/topnotch"
find "$root/usr/lib/topnotch" -type d -exec chmod 755 {} + -o -type f -exec chmod 644 {} +
chmod 755 "$root/usr/lib/topnotch/topnotch"
ln -s ../lib/topnotch/topnotch "$root/usr/bin/topnotch"
install -m 644 ../website/public/logo.svg "$root/usr/share/icons/hicolor/scalable/apps/topnotch.svg"
install -m 644 THIRD-PARTY.txt "$root/usr/share/doc/topnotch/copyright"
cat > "$root/usr/share/applications/topnotch.desktop" <<X
[Desktop Entry]
Type=Application
Name=TopNotch
Comment=Music, timer, clipboard and more at the top of your screen
Exec=/usr/lib/topnotch/topnotch
Icon=topnotch
Categories=Utility;
Keywords=notch;music;timer;clipboard;
X
chmod 644 "$root/usr/share/applications/topnotch.desktop"

cat > "$root/DEBIAN/control" <<X
Package: topnotch
Version: $version
Architecture: amd64
Maintainer: TopNotch <https://github.com/Nitishroy-7033/TopNotch>
Installed-Size: $(du -sk "$root/usr" | cut -f1)
Depends: libc6 (>= 2.35), libgcc-s1, libstdc++6, libicu78 | libicu76 | libicu74 | libicu72 | libicu70, libfontconfig1, libx11-6, libxext6, libxfixes3, libxi6, libxrandr2, libxcursor1, libice6, libsm6, pulseaudio-utils, xdg-utils
Section: utils
Priority: optional
Homepage: https://nitishroy-7033.github.io/TopNotch/
Description: Notch for the top of your screen
 Shows music, a timer, the clipboard, AI coding sessions, Git, development
 servers, a file tray, calls and system switches. Made for Ubuntu with GNOME.
X
dpkg-deb --root-owner-group -Zxz --build "$root" TopNotch-Linux.deb
