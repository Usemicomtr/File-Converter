Name:           usemi-file-converter
Version:        1.0.0
Release:        1%{?dist}
Summary:        Lightweight cross-platform media converter
License:        MIT
URL:            https://github.com/USEMI_ORGANIZATION/UsemiFileConverter
Source0:        %{name}-%{version}.tar.gz

Requires:       fontconfig libX11 libICE libSM libXrandr libXi
Recommends:     ffmpeg

%description
Usemi File Converter is a lightweight desktop and CLI media converter
built with C#, .NET 10, Avalonia UI, and FFmpeg.

%prep
%setup -q

%build
# Pre-built via dotnet publish

%install
rm -rf %{buildroot}
mkdir -p %{buildroot}/opt/usemi-file-converter
mkdir -p %{buildroot}/usr/bin
mkdir -p %{buildroot}/usr/share/applications

cp -r * %{buildroot}/opt/usemi-file-converter/
rm -f %{buildroot}/opt/usemi-file-converter/usemi-file-converter.desktop
install -m 644 usemi-file-converter.desktop %{buildroot}/usr/share/applications/usemi-file-converter.desktop
ln -s /opt/usemi-file-converter/UsemiFileConverter %{buildroot}/usr/bin/usemi-file-converter
ln -s /opt/usemi-file-converter/usemi-converter %{buildroot}/usr/bin/usemi-converter

%files
/opt/usemi-file-converter
/usr/bin/usemi-file-converter
/usr/bin/usemi-converter
/usr/share/applications/usemi-file-converter.desktop

%changelog
* Wed Dec 30 2026 Usemi <support@usemi.example> - 1.0.0-1
- Initial release of Usemi File Converter.
