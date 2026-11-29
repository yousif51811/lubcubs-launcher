# Lubcubs Launcher

A Minecraft-style, personal desktop launcher for Lubcubs’ Java Edition maps. Built with C#/.NET 10 and Avalonia 12. Includes a snapshot of **186 maps**, recursive MediaFire refresh, local 7z indexing, isolated game instances, automatic Minecraft/Java/Forge setup, and local player profiles.

## Run

Download the release asset matching your OS. Windows ships one `.exe`; Linux ships one executable (run `chmod +x` after downloading); macOS ships a ZIP containing one `.app` bundle. No .NET or system Java installation is required. Linux needs a graphical desktop, OpenGL drivers and the native libraries Avalonia requires. macOS packages are ad-hoc signed, not Apple-notarized: use System Settings → Privacy & Security to allow the app if you trust this build. No signing or notarization credentials are included.

From source, install the .NET 10 SDK, then:

```sh
dotnet run --project src/LubcubsLauncher.Desktop
```

## First play

1. On first launch, choose a local player name on the **Player** page and select **Save player**. Play requires an explicitly saved name; no automatic Player identity or Microsoft sign-in is used. Each friend should choose a different name.
2. Optionally open **Settings**, enter the path to your `Lubcubs Maps.7z`, and click **Index local archive**. Install 7-Zip first (`7z` or `7zz` on PATH; the standard Windows installation is also detected). Indexing lists ZIPs without extracting the collection. Local import works on all three operating systems with 7-Zip installed.
3. Browse or search, choose a map and click **Install & Play**. Local ZIPs are preferred over downloads. The exact archive SHA-256 must match the catalog. Minecraft assets and Java still require internet on first installation.
4. Select the map world in Minecraft’s Singleplayer menu. Existing LAN/server controls remain inside Minecraft.
5. Later, use **Play offline** to launch a fully prepared instance without installing/downloading dependencies. Local profiles do not need an account. Their offline UUIDs are stable and match Minecraft’s name-based identity algorithm.

A solid 7z archive may need to decompress gigabytes internally to reach one ZIP. Only the selected ZIP is written to disk. Cancellation stops extraction. The original archive is never edited. Keep enough disk space for the cached ZIP, temporary unpacking, game, and any fresh-copy backups.

## Readiness and compatibility

- **Verified** is specific to OS and architecture and requires an actual in-game startup check recorded in the recipe.
- **Experimental** recipes are provided for TNT Simulator, Donut Factory Tycoon, Pet Simulator 2, and Super Hero Tycoon. Exact Forge versions were read from bundled original logs or world FML metadata.
- **Needs setup** maps can attempt archive inspection. Launch proceeds only if authoritative metadata or a recipe yields a complete configuration. Filename versions alone are insufficient. Some archives may need additional recipes, loaders, resources or compatibility work.
- Legacy ARM64 maps are blocked with guidance to use an x64 environment; on Apple Silicon use the Intel launcher under Rosetta 2. Modern ARM64 map compatibility is not assumed verified.
- **Repair game files** restores Minecraft/loader dependencies and leaves worlds/mods/config unchanged. It does not repair custom map content. **Fresh copy** backs up the entire old instance and installs the original map anew.
- Changing the instance directory selects another library; it does not move existing saves.

## Player names and performance

The Player page validates and saves names independently of game settings, shows the active identity, and resumes a pending launch after setup. Local profiles work in singleplayer, LAN and servers that permit local profiles. Servers requiring Microsoft authentication cannot be joined using this launcher.

Performance defaults are enabled in Settings. Before the first launch of each map, the launcher applies fast graphics, a six-chunk view distance, reduced particles, disabled clouds/entity shadows, two mipmap levels and a 120 FPS cap. Original options are backed up as `options.txt.before-lubcubs`; resource-pack selections, key bindings and mod-specific settings are preserved. Later in-game changes are retained. Disable the option to manage graphics yourself, or explicitly reapply it to installed maps. No optimization mods are added to archived packs.

The Java heap leaves at least 2 GB of total system memory outside the configured heap (with a 1 GB heap floor); the initial heap is 512 MB. This reduces memory pressure but does not guarantee a particular frame rate. World complexity, legacy mods, graphics drivers and hardware still matter.

## Data

The application uses the OS LocalApplicationData/LubcubsLauncher directory. On this Linux host that resolves to `~/.local/share/LubcubsLauncher`.

- `cache/`: catalog, indexed local archive reference, ZIPs, resumable transfers.
- `shared/`: immutable Minecraft assets, libraries and Java runtime.
- `instances/<MediaFire ID>/game/`: isolated maps, saves, mods and configuration.
- `instances/<ID>.backup-<timestamp>/`: prior full instances from fresh copies.
- `logs/`: redacted launcher/game logs and diagnostic exports.

No publisher login files, unrelated executables or legacy logs are imported from map ZIPs. Map mods themselves are executable Java code. Catalog source URLs and published SHA-256 hashes come from Lubcubs’ official archive.

## Developer commands

```sh
dotnet test tests/LubcubsLauncher.Tests
dotnet run --project tools/LubcubsLauncher.Preview -- preview.png
dotnet run --project src/LubcubsLauncher.Desktop -- --cli --list
dotnet run --project src/LubcubsLauncher.Desktop -- --cli --refresh
dotnet run --project src/LubcubsLauncher.Desktop -- --cli --import "/path/Lubcubs Maps.7z"
dotnet run --project src/LubcubsLauncher.Desktop -- --cli --data /tmp/lubcubs-test --map lc57d6mc6ywwuwr
```

Add `--launch --username YourName` to the last command to select a local profile and start Minecraft. `--inspect /path/map.zip` reports detected archive requirements. The preview tool renders the actual desktop UI and exercises all sidebar pages without needing a desktop session.

## Build and package

```sh
python3 scripts/package.py
```

Creates a self-contained single Windows `.exe`, single Linux executable, and macOS Intel/Apple Silicon `.app` ZIPs under `releases/`. Native runtime dependencies are embedded and extracted internally; there are no DLL sidecars. A Python 3 host and .NET 10 SDK are required only for building. The CI matrix builds/tests on native Windows, Linux and macOS runners. `VERSION` is the version source. Push a matching `vX.Y.Z` tag to automatically create a GitHub release and upload all four platform assets plus SHA-256 checksums. Manual release runs accept an existing tag and validate that it matches the source version. Cross-publishing is a build check, not proof that Minecraft works on another OS. See `VALIDATION.md` for the actual test record.

## Extending the catalog

`src/LubcubsLauncher.Core/Data/catalog.json` is the offline snapshot. `recipes.json` overlays exact Minecraft/Forge/Java requirements, evidence, descriptions and platform verification. Use MediaFire IDs as stable identities. Never set `verifiedPlatforms` merely because an archive installs or compiles. Unknown player counts remain unknown.

All 186 archive listings include bundled images and editorial summaries. World save icons, selected matching screenshots, and published project/gameplay covers replace category placeholders. Galleries show attribution and source links; ARTWORK-SOURCES.json records provenance. Descriptions based only on archive titles are identified explicitly. The 17 resource packs are labeled as companion content rather than playable worlds. This is an unofficial personal launcher, not a Mojang/Microsoft or Lubcubs product. Third-party dependencies and downloaded game/mod content retain their own licenses. No game or map archives are redistributed in the app packages.

Release builds use compressed self-contained single-file publishing with partial trimming. Avalonia and framework code can be trimmed; the launcher Core assembly is rooted and reflection-based JSON remains enabled. Native AOT/full trimming are not enabled because Forge dependencies use reflection. Linux v0.1.3 measured about 28 MB versus v0.1.2’s 53 MB (decimal); sizes vary by platform.

## LAN, skins and voice chat

Forge 1.12.2 instances install three friends mods by default, including existing installations on their next online Play: **LAN Server Properties 1.0**, **CustomSkinLoader 15.1**, and **Simple Voice Chat 1.12.2-2.6.27** (upstream beta). Their public download URLs and SHA-256 checksums are pinned in `FriendsMods.cs`. Downloads are cached and copied atomically into each isolated map. No mod binaries are bundled in the launcher executable. Other Minecraft/loader combinations are left unchanged.

1. Everyone updates the launcher, selects a different local name, and launches the same map online once.
2. The host loads the world in Singleplayer, presses Escape → **Open to LAN**, sets **Online mode: OFF**, then starts the LAN world. This setting is on the host; updating only the joining player cannot change authentication on a friend's game. Repeat the toggle when reopening the LAN world.
3. Friends on the same network select **Multiplayer** and join the advertised world. If discovery fails, use Direct Connect with the host's local IP and the port printed in chat. Match Minecraft, Forge and map mods. LAN authentication settings do not bypass authentication on someone else's server.
4. Press **V** for voice chat setup and microphone selection. The host and joining clients need voice chat installed. Allow Java's game and voice traffic through the local firewall. This provides LAN play; it does not create an internet tunnel. See the [voice chat FAQ](https://dev.modrepo.de/minecraft/voicechat/faq) and [network setup](https://modrepo.de/minecraft/voicechat/wiki/server_setup_self_hosted).

CustomSkinLoader restores skins by player name from its configured skin providers and caches them. A made-up name has no guaranteed online skin. For a local skin, put a PNG at `game/CustomSkinLoader/LocalSkin/skins/YourName.png`; other friends need that file too to see a local-only skin. See [CustomSkinLoader documentation](https://github.com/xfl03/MCCustomSkinLoader). Skin retrieval initially needs internet; cached/local textures can work offline.

The three Settings switches apply on the next launch. Only unmodified launcher-managed JARs are removed when disabled; map/user-provided versions are retained. Existing matching mods are detected by their classes, including in `mods/1.12.2`, to avoid duplicate installations. If a managed JAR was edited, move it aside manually; it is never silently overwritten. Offline Play uses installed/cached mods and never downloads. If a newly enabled mod is missing, the launcher explains how to download it online or disable it. Keep offline-mode LAN games on trusted networks: names are not authenticated.
