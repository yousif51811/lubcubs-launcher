# Lubcubs Launcher

A Minecraft-inspired desktop launcher for browsing and playing Lubcubs’ Java Edition map archive on **Windows, macOS and Linux**.

> [!WARNING]
> **This project is vibecoded.** It is an AI-assisted hobby project, originally made for a small group of friends—not a professionally audited or production-ready launcher. Expect bugs, incomplete compatibility and rough edges. **Back up your worlds before using it.** Passing automated tests or producing a release does not mean every map, mod or operating system has been tested in-game.

**[Download the latest release](https://github.com/yousif51811/lubcubs-launcher/releases/latest)** · [Release notes](RELEASE_NOTES.md) · [What has actually been tested](VALIDATION.md) · [Report an issue](https://github.com/yousif51811/lubcubs-launcher/issues)

![The launcher browsing the map archive](preview.png)

## What it does

- Browse a cached archive of **186 listings: 169 worlds/maps and 17 companion resource packs**, with thumbnails, galleries, descriptions and source links.
- Search by name/theme and filter by category, creator and party size. Player counts distinguish documented support, explicit limits and unknown information.
- Prepare an isolated game instance with the required Minecraft, Java, Forge, mods and world when the requirements can be determined reliably.
- Use an existing `Lubcubs Maps.7z` archive or download individual map archives through public MediaFire interfaces.
- Launch fully prepared instances offline, using a local player name with a stable offline UUID.
- Add compatible LAN support, skin loading and proximity voice chat to Forge 1.12.2 instances. An integrated **Tailscale** page handles VPN setup, sign-in, status and peer addresses; optional **e4all** hosting is also available.
- Keep saves isolated, preserve them during repair, and back up the previous instance when starting a fresh copy.

This is an **unofficial launcher**. It is not affiliated with or endorsed by Lubcubs, the map creators, Mojang or Microsoft. Minecraft and map/mod content retain their respective ownership and licenses. Game/map archives are not bundled with the application.

## Install

Choose the asset for your computer from [Releases](https://github.com/yousif51811/lubcubs-launcher/releases/latest):

| Platform | Download | Run it |
| --- | --- | --- |
| Windows x64 | `LubcubsLauncher-v…-win-x64.exe` | Open the executable. |
| Linux x64 | `LubcubsLauncher-v…-linux-x64` | Make it executable with `chmod +x`, then run it. |
| macOS Intel | `LubcubsLauncher-v…-osx-x64.app.zip` | Unzip and open the `.app`. |
| macOS Apple Silicon | `LubcubsLauncher-v…-osx-arm64.app.zip` | Unzip and open the `.app`; see the legacy-game restriction below. |

The packages include .NET; a system Java installation is not required for supported automatic setup. Minecraft, Java, map files and optional mods still download separately when needed. Internet is required for the initial setup.

**Legacy maps on Apple Silicon:** old Minecraft/native-library combinations are not supported by the ARM64 launcher. Use the **Intel launcher under Rosetta 2** for those maps. A successful ARM64 launcher build is not a claim of legacy Minecraft compatibility.

The builds are unsigned on Windows and ad-hoc signed, **not notarized**, on macOS. If macOS blocks a build you trust, use System Settings → Privacy & Security to allow it. Linux requires a graphical desktop, working graphics drivers and Avalonia's native runtime prerequisites. Download checksums are supplied in `SHA256SUMS.txt`.

## Play your first map

1. On the **Player** page, enter a name and select **Save player**. Use 1–16 letters, numbers or underscores. Each friend needs a different name.
2. Optionally select **Settings → Index local archive** and choose your `Lubcubs Maps.7z`. This requires 7-Zip (`7z`/`7zz`, or a detected standard Windows installation).
3. Browse, select a map and press **Install & Play**. The launcher prefers a matching local archive over a remote download.
4. Once Minecraft opens, select the world from **Singleplayer**. One-click launch prepares and starts Minecraft; it does not universally skip Minecraft's world-selection menu.
5. After preparation, **World options → Play offline** launches using installed/cached files without downloading dependencies.

There is **no Microsoft sign-in**. Local profiles work in singleplayer and with hosts that allow them. They cannot join servers requiring Microsoft authentication. This project does not grant a Minecraft license.

A solid 7z archive can take time to seek through. Indexing does not unpack the whole collection, and the source archive stays unchanged. Keep disk space available for downloads, staging, installed files and backups.

## Play with friends

Everyone needs the same map, Minecraft/Forge versions and compatible gameplay mods.

### Same network: local LAN

For Forge 1.12.2, **LAN Server Properties** installs by default. The host opens a singleplayer world, selects **Escape → Open to LAN → Online mode: OFF → Start**. Friends join from Multiplayer. If discovery fails, use Direct Connect with the host's local IP and the port printed in chat.

Authentication is controlled by the host. Updating only the joining player cannot change your friend's authentication setting. Local names are not authenticated, so keep these sessions on trusted networks.

### Different networks with voice: integrated Tailscale

Open **Tailscale** in the sidebar:

1. Select **Install & set up** if needed. The launcher downloads the official installer/script and starts the OS setup flow. Approve administrator/VPN prompts and complete the official installer when shown. Existing installations are reused.
2. Select **Connect / sign in**. Tailscale's sign-in page opens in your browser; the launcher never asks for your password or stores auth keys. Already signed-in devices reconnect using their saved Tailscale session.
3. Use **Share / invite friend** to open Tailscale's Machines page and create a device-sharing link for the host computer. Send it to your friend yourself. They can paste it into the launcher's invite field to open and accept it in their browser. Alternatively, use devices with access to the same tailnet. Sharing still follows Tailscale's account/permission rules; it is not an anonymous launcher lobby.
4. Host the Minecraft world with **Online mode OFF**. Enter the LAN port from Minecraft chat in the launcher and select **Copy game address** on the host device. Friends join that `Tailscale-IP:port` using Minecraft Direct Connect. LAN discovery usually does not cross Tailscale.
5. Leave Simple Voice Chat enabled on both ends and press **V** for microphone setup. Allow its traffic through the host's firewall and Tailscale rules. Tailscale carries IP traffic, including voice's UDP traffic, so a separate e4all voice bridge is not needed. Turn **e4all off** in Settings when using this path.

Status refreshes every five seconds while the page is open. The device list shows Tailscale-visible computers, their online/offline presence and available direct/relayed connection indicators—not Minecraft player presence or guaranteed service reachability. Copy an IP alone or add the current LAN port for Direct Connect.

Tailscale is **system-wide software**. It stays installed/connected after the launcher closes; **Disconnect device** affects other apps too. Cancelling the launcher wait does not roll back a system installer or browser sign-in already underway. No network configuration is changed just by opening the page. Connect preserves existing route/exit-node preferences and never uses `--reset` or forces reauthentication. On Linux, setup uses `pkexec` and Tailscale's official installation script; Connect may request admin approval to grant the current OS user operator permission. Systems without a graphical privilege helper need manual installation from [Tailscale](https://tailscale.com/download). Windows uses the official EXE installer, and macOS opens the official PKG and app; current Tailscale requires macOS 13 or newer. Native OS approval cannot be bypassed.

Device status and sign-in URLs are kept in memory, not written to launcher settings/logs. Diagnostic redaction also covers Tailscale auth URLs and auth keys. VPN credentials remain under Tailscale's control. Windows/macOS installers are checked against the vendor's published SHA-256 checksum; the Linux script is retrieved over HTTPS and uses the system package manager.

![Tailscale page with example device data](tailscale.png)

### Different networks: e4all, without Tailscale

Enable **Settings → Host over the internet with e4all (experimental)**, save, and launch the map online once. On the host:

1. Load the world and open it to LAN.
2. Set **Online Mode: OFF**, then start the LAN world.
3. Copy the public address printed in chat and share it privately.
4. Friends use **Multiplayer → Direct Connect** and paste that address.

The launcher pins the [e4all Legacy Forge 2.5.0 build for 1.12.2](https://modrinth.com/mod/e4all/version/uiDLAdOe). It is **beta** and relies on external relay infrastructure. Internet hosting ends when the host closes the world. The launcher does not automatically open a world or expose one merely by installing the mod.

Enabling e4all replaces the launcher's managed LAN Server Properties JAR to avoid conflicting LAN screens. Disabling e4all restores the managed LAN helper on the next launch if LAN support is enabled. User-provided mods are preserved; conflicting user-provided LAN helpers require manual removal.

**The 1.12.2 e4all build does not tunnel Simple Voice Chat or support its newer P2P features.** Game joining can work while voice cannot. Use a separate call, or configure voice networking separately. Read the [upstream documentation](https://github.com/Synquox/e4all) for current limitations.

### Skins and voice chat

On Forge 1.12.2, enabling voice chat or e4all also installs a checksum-pinned MixinBooter compatibility runtime before older bundled Mixin libraries. This applies to every supported map, including existing installations on their next **Play**. Go online once after updating to cache the new dependency; subsequent launches work offline. The launcher keeps map mods and worlds intact and respects user-provided MixinBooter copies. Custom mod combinations may still need manual compatibility work.

Forge 1.12.2 instances also install **CustomSkinLoader 15.1** and **Simple Voice Chat 1.12.2-2.6.27** by default. Each addition has its own Settings toggle. Other Minecraft/loader combinations are left unchanged.

- **Skins:** skin providers are queried by player name. A made-up name has no guaranteed skin. Cached/local skins can work offline. For a local skin, place a PNG at `game/CustomSkinLoader/LocalSkin/skins/YourName.png`; friends need that file locally too to see it. [CustomSkinLoader documentation](https://github.com/xfl03/MCCustomSkinLoader).
- **Voice:** press **V** to choose your microphone and configure voice chat. The host and joining players need the mod, and firewalls must permit its traffic. Dedicated-server voice setup is separate from the game port. [Voice chat setup](https://modrepo.de/minecraft/voicechat/wiki/server_setup_self_hosted).

Mod downloads are version-pinned, SHA-256 checked, cached and copied atomically into isolated instances. The launcher avoids duplicating matching map/user-provided mods, including in `mods/1.12.2`. Disabling a feature removes only its unmodified launcher-managed JAR. Modified files are preserved with an actionable error. A newly enabled feature must be downloaded online once before offline installation can use it.

## Can three people play a map?

Choose **3 players** in Browse. By default, the filter shows only maps with documentation for that exact group size. **Include unknown counts** lets you explore maps whose capacity is uncertain, without presenting them as confirmed compatible. Resource packs are excluded from player-count searches.

Two people appearing in a gameplay video establishes a documented two-player example—not a maximum of two and not proof that three will work. Explicit creator limits are treated separately. Cards show the available player information, and details link to its source.

The initial metadata is sparse: **five maps have documented two-player information; none currently has established three-player support**. Unknown maps remain visible in normal browsing. In particular, the published *Crack the Loo!* description says three players do not work properly, so it stays excluded from a three-player search even with unknown counts included. Counts describe source evidence, not testing by this project; archive revisions may differ from the published original.

## Performance, saves and limitations

Performance defaults use fast graphics, a six-chunk view distance, fewer particles and a 120 FPS cap. They apply once per map and preserve resource packs, keybindings and later in-game edits. Settings provides opt-out and explicit reapply controls. Game memory is capped to leave headroom for the OS. **These defaults cannot guarantee lag-free play**, and command-block maps may need a higher render distance specified by their creator.

Instances keep worlds, configs and mods separate while sharing Minecraft assets, libraries and Java runtimes. **Repair** prepares dependencies without replacing saves. **Fresh copy** keeps the whole previous instance in a timestamped backup. Make independent backups too; this is experimental software.

The complete archive is browsable, but **not every entry is launch-ready**. Missing or conflicting requirements need a recipe. Initial exact recipes cover TNT Simulator, Donut Factory Tycoon, Pet Simulator 2 and Super Hero Tycoon. No platform is currently marked Verified. Packaging/CLI checks are not multiplayer, microphone, skin-rendering or full gameplay tests. See [VALIDATION.md](VALIDATION.md).

## Troubleshooting and data

Use **Downloads → Export diagnostics** for a redacted log export. Review it before sharing: logs can still contain local paths, player names and connection addresses. Never post passwords, account tokens or private server credentials.

Application data is stored under the OS's local application-data directory in `LubcubsLauncher`:

| Folder | Contents |
| --- | --- |
| `instances/<map ID>/game` | World saves, mods, config and game options |
| `instances/<ID>.backup-<timestamp>` | Full instance backups from Fresh copy |
| `cache` | Map ZIPs and downloaded friends mods |
| `shared` | Minecraft assets, libraries and Java runtimes |
| `logs` | Launcher/game logs and diagnostic exports |

Settings can change the instance directory. Existing instances stay in their original location. Source ZIP import excludes publisher account files, unrelated executables and old logs; imported Java mods are still executable third-party code.

## Build from source

Install the **.NET 10 SDK**. Python 3 is needed for packaging tests and distribution scripts.

```sh
dotnet restore LubcubsLauncher.sln --locked-mode
dotnet test LubcubsLauncher.sln --no-restore
python3 -m unittest discover -s scripts -p 'test_*.py'
dotnet run --project src/LubcubsLauncher.Desktop
```

Render and exercise the actual Avalonia UI without a desktop session:

```sh
dotnet run --project tools/LubcubsLauncher.Preview -- preview.png
```

CLI examples:

```sh
dotnet run --project src/LubcubsLauncher.Desktop -- --cli --list
dotnet run --project src/LubcubsLauncher.Desktop -- --cli --refresh
dotnet run --project src/LubcubsLauncher.Desktop -- --cli --import "/path/Lubcubs Maps.7z"
dotnet run --project src/LubcubsLauncher.Desktop -- --cli --data /tmp/lubcubs-test --map lc57d6mc6ywwuwr --launch --username YourName
```

`--tailscale-status` prints connection state and an online-peer count without device names, addresses or auth links. `--inspect /path/map.zip` reports detected requirements. Add `--offline` for an already prepared instance, or `--internet-hosting` to enable e4all for that CLI instance. These CLI switches do not change the desktop's saved settings.

## Packages and releases

```sh
python3 scripts/package.py --rid linux-x64
```

Supported RIDs are `win-x64`, `linux-x64`, `osx-x64` and `osx-arm64`. Packages are compressed, self-contained single executables or `.app` bundles, with no DLL sidecars. Native libraries extract internally when necessary. Partial trimming is enabled; full trimming and Native AOT are not used because launcher dependencies rely on reflection. Third-party game mods download separately.

`VERSION` is the version source. A matching `vX.Y.Z` tag triggers native Windows/Linux/macOS builds, tests, packaging, executable smoke checks and checksum validation. The workflow publishes all four assets together. Build on the target OS for native validation, especially macOS signing/bundle behavior. There is no automatic app updater.

## Catalog and attribution

- `src/LubcubsLauncher.Core/Data/catalog.json`: cached MediaFire listing; online refresh retains offline browsing.
- `recipes.json`: exact Minecraft/Forge/Java requirements and verification evidence.
- `presentation.json`: editorial descriptions, gallery sources and structured player-count evidence.
- `FriendsMods.cs`: pinned public mod downloads and checksums.

Use MediaFire IDs as stable identifiers. Add source links for player counts; do not infer capacities from titles or mark a platform verified merely because it compiled. Bundled artwork attribution is recorded in [ARTWORK-SOURCES.json](ARTWORK-SOURCES.json). See [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) for dependency and downloaded-mod notices. Original creators retain rights to their maps, artwork and other content.
