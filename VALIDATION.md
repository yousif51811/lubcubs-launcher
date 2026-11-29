# Validation record — v0.1.4

## Locally checked on Linux x64

- 41 .NET tests, including player-name validation/persistence, stable offline identity, launch gating, performance option preservation and memory headroom: path traversal rejection, nested extraction, authoritative metadata requirements, duplicate/paginated recursive indexing, cached-catalog survival on refresh failure, removed files, resumable transfers, cancellation, Java version selection, preserving saves, fresh-copy backups, redaction, offline local profile and bundled catalog consistency.
- Six packaging tests: one Windows executable, one Linux executable, one macOS bundle with matching metadata, rejection of sidecar files, version validation, and removal of optional native debug symbols.
- Actual Avalonia UI rendering and navigation through Installed, Browse, Downloads, Player, Settings and back to Browse; map detail selection. `preview.png` is a rendering of the application, not a mockup.
- Official MediaFire API indexing: 186 ZIPs across all creator/subfolders.
- User's existing local 7z archive listed read-only: all 186 catalog filenames matched. Source archive unchanged. Selective extraction uses the installed 7-Zip tool; full collection is never unpacked automatically.
- Downloaded and inspected TNT Simulator, Donut Factory Tycoon, Pet Simulator 2, and Super Hero Tycoon. Exact Forge metadata recovered from original logs and current world FML ModList.
- TNT Simulator installed with Minecraft 1.12.2, Java 8 and Forge 14.23.5.2816. Its game client launched, initialized OpenGL and loaded mods. Main-menu/world gameplay was not verified, so no platform is marked Verified.
- Local version-only loading is used when launching prepared instances; dependency installation is a separate online step.

## GitHub release checks

The versioned release workflow tests and packages on native Windows x64, Linux x64, macOS Intel and macOS Apple Silicon runners. It smoke-tests the self-contained native executable's bundled catalog before publishing. All four assets must finish successfully and pass SHA-256 verification before the draft release is published. Release v0.1.1 passed all four native build/test/package/CLI smoke checks and checksum validation: https://github.com/yousif51811/lubcubs-launcher/actions/runs/46164613006 . The release contains Windows x64 and Linux x64 standalone executables, plus macOS Intel and ARM64 app bundles.

## Limitations

Local player selection, launch gating, persistence, settings updates and restart behavior are exercised in the headless UI preview. Microsoft sign-in has been removed. No map is marked Verified on Windows/macOS or Linux. Native packaging/CLI checks do not prove legacy mod compatibility, world gameplay, or multiplayer support. Legacy ARM64 maps require an x64 environment (Intel launcher under Rosetta on Apple Silicon). macOS builds are ad-hoc signed, not notarized. Solid local 7z extraction may spend time seeking through the archive. Graphical desktop/driver requirements and optional 7-Zip are external prerequisites.
