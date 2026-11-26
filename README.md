# DNS Changer

A fast, modern Windows desktop **DNS Changer & Live Ping Monitor** built with **.NET 9 (WPF)** in a dark obsidian and emerald-green theme.

## Showcase

### Main Dashboard
![DNS Changer Main UI](docs/showcase-main.gif)

### Manage Providers (`+ Add` & `✎ Edit`)
![Manage DNS Providers](docs/showcase-manage.gif)

## Features
- **Pre-configured Main DNS**: Ships with **Google DNS** (`8.8.8.8 / 8.4.4.8`) and **Cloudflare** (`1.1.1.1 / 1.0.0.1`) pinned at the top.
- **One-Click DNS Switching**: Apply DNS, **Clear DNS** (restore automatic DHCP), and **Flush DNS** cache.
- **Live Ping & Sparkline**: Real-time latency monitoring with color-coded pills and an animated live latency sparkline.
- **Custom Neon-Green Pinning**: Pin your favorite DNS providers to the top of the list.
- **Separated Add & Edit**: Dedicated `+ Add` and `✎ Edit` modes in the Manage Providers window.

## Installation
Download the latest Windows installer (`DnsChanger-Setup-1.0.0.exe`) from the [Releases](../../releases) page and run it as Administrator.

## Build from Source
```powershell
dotnet build DnsChanger.csproj -c Release
```

To build the Inno Setup installer:
```powershell
dotnet publish DnsChanger.csproj -c Release -r win-x64 --self-contained true -o publish\win-x64
"C:\Program Files (x86)\Inno Setup 6\ISCC.exe" installer\DnsChanger.iss
```
