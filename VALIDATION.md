# Validation record — v0.1.7

## Locally checked on Linux x64

- 82 .NET tests, including player-name validation/persistence, stable offline identity, launch gating, performance option preservation and memory headroom: path traversal rejection, nested extraction, authoritative metadata requirements, duplicate/paginated recursive indexing, cached-catalog survival on refresh failure, removed files, resumable transfers, cancellation, Java version selection, preserving saves, fresh-copy backups, redaction, offline local profile and bundled catalog consistency.
- Six packaging tests: one Windows executable, one Linux executable, one macOS bundle with matching metadata, rejection of sidecar files, version validation, and removal of optional native debug symbols.
- Actual Avalonia UI rendering and navigation through Installed, Browse, Downloads, Player, Settings and back to Browse; map detail selection. `preview.png` is a rendering of the application, not a mockup.
- Official MediaFire API indexing: 186 ZIPs across all creator/subfolders.
- User's existing local 7z archive listed read-only: all 186 catalog filenames matched. Source archive unchanged. Selective extraction uses the installed 7-Zip tool; full collection is never unpacked automatically.
- Downloaded and inspected TNT Simulator, Donut Factory Tycoon, Pet Simulator 2, and Super Hero Tycoon. Exact Forge metadata recovered from original logs and current world FML ModList.
- TNT Simulator installed with Minecraft 1.12.2, Java 8 and Forge 14.23.5.2816. Its game client launched, initialized OpenGL and loaded mods. Main-menu/world gameplay was not verified, so no platform is marked Verified.
- Local version-only loading is used when launching prepared instances; dependency installation is a separate online step.

- Friends-mod tests cover verified online download, cache-only offline installation, disabling managed files, preserving user-provided mods/saves, duplicate detection, missing offline cache, modified file protection and unsupported loader/version combinations.

- Linux x64 client startup with TNT Simulator / Forge 14.23.5.2816: all 38 mods loaded, including LAN Server Properties, CustomSkinLoader and voice chat. Voice chat initialized Opus, RNNoise, Speex and LAME. This is a startup check; a second-player LAN join, microphone audio, skin rendering and other OS game launches have not been tested.

- Hosting-switch tests verify replacing/restoring the managed LAN helper and preserving conflicting user files. Party-size tests distinguish documented examples, explicit limits, unknown information and resource packs. Headless UI checks exercise the 2-player, 3-player, unknown-count and include-unknown filters and e4all setting persistence.

- e4all tests cover opt-in defaults, managed LAN-helper replacement/restoration and preserving conflicting user-provided JARs. Party-size tests distinguish documented counts, unknown counts, explicit maximums and resource packs. UI checks exercise two-player, three-player, include-unknown and unknown-only filtering and hosting-setting persistence.
- Linux x64 / TNT Simulator / Forge 14.23.5.2816 started with e4all Legacy 2.5.0, CustomSkinLoader and voice chat together; Forge reported all 38 mods loaded. Old Forge emitted nonfatal ASM scanning warnings for a bundled newer Mixin integration class. No LAN world was opened or remote relay connection/two-player join tested. e4all remains experimental and opt-in.

- Tailscale tests cover status/peer parsing, login/approval/stopped states, missing CLI/service errors, vendor-only HTTPS link handling, installer metadata and setup dispatch, preserving connection preferences, disconnect, IPv4/IPv6 game addresses and auth-link/key redaction. Native installers/elevated commands use test doubles and do not modify the CI machines.
- Headless UI checks exercise the Tailscale sidebar, device/address rendering, port helper, rejecting untrusted links, opening valid invitations, disconnect/reconnect and install/setup states. Published Tailscale screenshots contain only fixture devices and addresses.
- Read-only Linux check against an existing Tailscale installation returned Running and an online-peer count through the packaged CLI entry point. No sign-in, disconnect, reinstall or route changes were performed on that system during verification. Native OS installer/UAC/VPN approval flows and a two-computer Minecraft/voice session have not been tested.

## GitHub release checks

The versioned release workflow tests and packages on native Windows x64, Linux x64, macOS Intel and macOS Apple Silicon runners. It smoke-tests the self-contained native executable's bundled catalog before publishing. All four assets must finish successfully and pass SHA-256 verification before the draft release is published. Release v0.1.1 passed all four native build/test/package/CLI smoke checks and checksum validation: https://github.com/yousif51811/lubcubs-launcher/actions/runs/46164613006 . The release contains Windows x64 and Linux x64 standalone executables, plus macOS Intel and ARM64 app bundles.

## Limitations

Local player selection, launch gating, persistence, settings updates and restart behavior are exercised in the headless UI preview. Microsoft sign-in has been removed. No map is marked Verified on Windows/macOS or Linux. Native packaging/CLI checks do not prove legacy mod compatibility, world gameplay, or multiplayer support. Legacy ARM64 maps require an x64 environment (Intel launcher under Rosetta on Apple Silicon). macOS builds are ad-hoc signed, not notarized. Solid local 7z extraction may spend time seeking through the archive. Graphical desktop/driver requirements and optional 7-Zip are external prerequisites.
