# Fedora / Bazzite / openSUSE (RPM aus dem fertig gebauten Ordner)
# Bauen: siehe build-rpm.sh
%global debug_package %{nil}
%global __strip /bin/true
%global __brp_strip %{nil}

Name:           die-geile-insel
Version:        %{insel_version}
Release:        1
Summary:        Dynamic Island für den Linux-Desktop
License:        Proprietary
URL:            https://github.com/SNIWI/DieGeileInsel
Source0:        die-geile-insel.tar.gz
AutoReqProv:    no
Requires:       libX11, libICE, libSM, fontconfig
Recommends:     bluez, pipewire-pulseaudio, wmctrl, xdotool, brightnessctl
Suggests:       playerctl, ddcutil, tesseract, tesseract-langpack-deu, espeak-ng

%description
Die Geile Insel: eine schwarze Pille oben in der Mitte des Bildschirms mit
gleicher Oberfläche wie die Windows-Version: Musik, Spotify, Wetter, Kalender,
To Do, Notiz, Gemini, Mitteilungen mit Antworten, AirPods, Bluetooth und Katzen.

%prep
%setup -q -n die-geile-insel

%install
install -Dm755 die-geile-insel %{buildroot}/opt/die-geile-insel/die-geile-insel
install -Dm644 die-geile-insel.svg %{buildroot}%{_datadir}/icons/hicolor/scalable/apps/die-geile-insel.svg
install -Dm644 die-geile-insel.desktop %{buildroot}%{_datadir}/applications/die-geile-insel.desktop
install -dm755 %{buildroot}%{_bindir}
ln -s /opt/die-geile-insel/die-geile-insel %{buildroot}%{_bindir}/die-geile-insel

%files
/opt/die-geile-insel
%{_bindir}/die-geile-insel
%{_datadir}/applications/die-geile-insel.desktop
%{_datadir}/icons/hicolor/scalable/apps/die-geile-insel.svg
