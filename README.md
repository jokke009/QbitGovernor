# QbitGovernor

[![Build](https://img.shields.io/github/actions/workflow/status/jokke009/QbitGovernor/build.yml?branch=master&label=build&logo=github)](https://github.com/jokke009/QbitGovernor/actions/workflows/build.yml)
[![Tests](https://img.shields.io/github/actions/workflow/status/jokke009/QbitGovernor/test.yml?branch=master&label=tests&logo=github)](https://github.com/jokke009/QbitGovernor/actions/workflows/test.yml)
[![Latest release](https://img.shields.io/github/v/release/jokke009/QbitGovernor?label=release&logo=github)](https://github.com/jokke009/QbitGovernor/releases/latest)
[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet)](https://dotnet.microsoft.com/download/dotnet/10.0)
[![License](https://img.shields.io/badge/license-MIT-blue)](LICENSE.txt)

QbitGovernor monitors multiple qBittorrent clients from one local Blazor dashboard. Give each client its own filters to skip unwanted files, see live transfer speeds, and remove completed torrents while keeping the downloaded files.

[Install](#install) · [Connect a client](#connect-a-client) · [File rules](#file-rules) · [Service controls](#service-controls) · [Development](#development) · [Releases](#releases)

## Install

Choose one method and open **[http://127.0.0.1:5000](http://127.0.0.1:5000)** after startup. The portable builds include the .NET runtime. The [release page](https://github.com/jokke009/QbitGovernor/releases) lists all downloads and SHA-256 checksums. Until the first release, use the [source build](#development) or the Compose source option.

| Platform | Package | Settings location |
| --- | --- | --- |
| Windows x64 | [Portable ZIP](https://github.com/jokke009/QbitGovernor/releases/latest/download/QbitGovernor-win-x64.zip) | Beside the executable |
| Linux x86-64 | [AppImage](https://github.com/jokke009/QbitGovernor/releases/latest/download/QbitGovernor-linux-x86_64.AppImage) | `~/.local/share/qbitgovernor` or `$XDG_DATA_HOME/qbitgovernor` |
| Linux x86-64 | [User systemd service](#linux-service) | `~/.local/share/qbitgovernor` |
| Docker Compose | [Compose file](https://github.com/jokke009/QbitGovernor/releases/latest/download/compose.yaml) | Named volume mounted at `/data` |

### Windows portable

Extract the ZIP into a writable folder and run **QbitGovernor.Service.exe**. Keep the console open while using the app. For upgrades, retain `governor-settings.json` in the new folder.

### Linux portable

Download the AppImage and run it from a terminal.

```bash
chmod +x QbitGovernor-linux-x86_64.AppImage
./QbitGovernor-linux-x86_64.AppImage
```

On a machine without FUSE, use `./QbitGovernor-linux-x86_64.AppImage --appimage-extract-and-run`. The app stores settings outside the AppImage so you can replace it during upgrades.

### Linux service

Run this as your regular user on a Linux system with a user systemd session, Bash, curl, tar and sha256sum.

```bash
curl -fsSLo install.sh https://github.com/jokke009/QbitGovernor/releases/latest/download/install.sh
bash install.sh
```

The installer verifies the archive, installs the app under `~/.local/lib/qbitgovernor`, and enables the service for your user. Run it again to upgrade. To install a specific release, set `QBITGOVERNOR_VERSION` to its tag before running the script. For an offline install, place `install.sh`, `SHA256SUMS` and `QbitGovernor-linux-x64.tar.gz` in the same directory and run `bash install.sh --local`.

```bash
systemctl --user status qbitgovernor
journalctl --user -u qbitgovernor -f
systemctl --user restart qbitgovernor
systemctl --user stop qbitgovernor
```

The service starts with your user session. To run it before login and after logout, enable lingering for your account with `loginctl enable-linger "$USER"` if permitted by your system.

### Docker Compose

Install Docker with the Compose plugin. In an empty directory, download the release configuration and start the container.

```bash
curl -fsSLo compose.yaml https://github.com/jokke009/QbitGovernor/releases/latest/download/compose.yaml
docker compose up -d
```

The default image is `ghcr.io/jokke009/qbitgovernor:latest`. Set `QBITGOVERNOR_VERSION` to a release tag to pin a version, or `QBITGOVERNOR_PORT` to change the host port. To build locally from a checkout, run these commands in the repository root.

```bash
docker build -t ghcr.io/jokke009/qbitgovernor:latest .
docker compose up -d --pull never
```

In Settings, enter a qBittorrent address reachable **from the container**. Use the other container's service name on a shared network, a LAN address, or `host.docker.internal` on Docker Desktop. Inside the container, `127.0.0.1` points to QbitGovernor itself.

Use `docker compose logs -f` for logs, `docker compose pull && docker compose up -d` to upgrade and `docker compose down` to stop. The named volume preserves settings. Removing it with `down -v` deletes those settings.

## Connect a client

1. Enable the Web UI in qBittorrent and open **Settings** in QbitGovernor.
2. Enter the protocol, IP address or hostname, port and a descriptive name. Use **Add instance** for another client.
3. Choose username and password or **API key**. API keys require qBittorrent 5.2.0 or later. Generate one under **Preferences → Web UI → API Key**, then use **Paste from clipboard** or paste manually. [qBittorrent API key guide](https://github.com/qbittorrent/qBittorrent/wiki/API-Key-Authentication-%28%E2%89%A5v5.2.0%29)
4. Select **Test connection** to check the entered credentials without saving or modifying torrents.
5. Turn on **Enable connection** and select **Save settings**. Check **Status** for the last successful check, transfer speeds and errors.

QbitGovernor stores credentials in `governor-settings.json` in the settings directory. Keep that file private. The UI leaves saved secrets blank and reuses them for the same connection. For remote qBittorrent servers, use HTTPS or a trusted private network.

The dashboard has no separate login. Keep it on loopback. For remote access, use an SSH tunnel to the host. A login error such as HTTP 403 can indicate a Web UI access restriction or a temporary ban after failed logins. Check the server address and qBittorrent logs before retrying.

## File rules

Each instance has its own rules. A match sets the file priority to **Do Not Download** in an incomplete torrent.

| Rule | Example | Effect |
| --- | --- | --- |
| Extension | `.txt` | Matches `notes.TXT` but leaves `notes.txt.mp4` alone |
| Filename text | `sample` | Matches the text anywhere in the filename |
| Minimum size | `5` MB | Skips files below 5,000,000 bytes. Zero disables this rule |

Enter one extension or text pattern per line. Matching ignores case. Any matching rule is enough. **Automatically skip matching files** checks incomplete torrents and new downloads. Review the default rules before enabling it. Disabling a rule leaves existing file priorities in place.

**Status** shows completed torrents (including seeding), remaining download size across all torrents, and free space on the qBittorrent server’s default download drive. Sizes use decimal GB. A dash means the value is unavailable.

Hover over the column headers and action icons for details.

- **Skip files once** checks all incomplete torrents on that client, including previously scanned ones. It also works when automatic filtering is off.
- **Remove completed torrents** asks for confirmation, then removes completed entries, including seeding torrents, from that client. Downloaded files remain on disk.

Use **Logs** to see connection events and action results.

## Service controls

**Stop monitoring** pauses polling and filtering. **Resume monitoring** starts them again. A process restart also resumes monitoring. **Shut down QbitGovernor** exits the app and disconnects the dashboard. qBittorrent continues running.

These controls require a local connection. With Docker bridge networking, use `docker compose stop` and `docker compose start` to manage the container.

## Development

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). From the repository root, run the following commands.

```bash
dotnet restore QbitGovernor.sln
dotnet build QbitGovernor.sln -c Release --no-restore
dotnet test QbitGovernor.sln -c Release --no-build
dotnet run --project QbitGovernor.Service --no-launch-profile
```

The integration tests use temporary settings, a local qBittorrent simulator and real SignalR connections. No live qBittorrent credentials are needed. Set `QBITGOVERNOR_DATA_DIR` to a separate directory for an isolated local run.

The [Build workflow](.github/workflows/build.yml) checks portable packages and Docker Compose. The [Tests workflow](.github/workflows/test.yml) runs the suite on Windows and Linux. Both run on pull requests and pushes to `master`. Test reports and preview packages are available from the corresponding Actions runs.

## Releases

A stable tag such as `v1.0.0` on a commit in `master` starts the [release workflow](.github/workflows/release.yml). It reruns both workflows before publishing the Windows ZIP, AppImage, Linux archive, installer, Compose file and `SHA256SUMS`. It also pushes the tagged and `latest` images to GitHub Container Registry.

For the first release, make the GHCR package public in GitHub Packages if anonymous pulls are needed. Verify downloads on Linux with `sha256sum --check --ignore-missing SHA256SUMS` in the download directory.

[MIT license](LICENSE.txt)
