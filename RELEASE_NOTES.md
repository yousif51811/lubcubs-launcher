# v0.1.8

- Fix default voice chat crashing maps with older bundled Mixin libraries. Automatically install a pinned, early-loading MixinBooter compatibility runtime for all Forge 1.12.2 instances using voice chat or e4all; no map-ID exceptions.
- Use the legacy-compatible Mixin 0.8.2 runtime, avoiding newer local-variable capture changes that break older map mods. Keep original mods and saves intact and respect user-provided MixinBooter copies.
- Existing installations receive the dependency on their next online Play; cache it once for subsequent offline launches. No fresh copy or world reset needed.
- Add regression coverage for old libraries in root/version-specific mod folders, dependency ordering, both consumers, offline cache recovery, disabling addons, modified files, and user-provided runtimes.
- Validation: 89 .NET tests and six packaging tests pass. Bubble Gum Simulator startup on Linux x64 loads all 38 mods with voice chat, both offline and alongside optional e4all. Remote voice/gameplay was not tested.

# v0.1.7

- Add an integrated Tailscale page: official installer/setup, service start, browser sign-in, connect/disconnect and live status.
- Show visible devices with online/offline state, available direct/relay indicators, copyable IPs and Minecraft IP:port helpers.
- Open Tailscale invite/share links and the official device-sharing controls. No launcher passwords, API keys or backend account system.
- Reuse existing installations and saved sessions; keep VPN configuration and credentials under Tailscale's control. OS administrator/VPN approval is still required.
- Add sign-in/key redaction and tests for parsing, trusted links, installer selection, setup dispatch, address validation and UI flows using example devices.

# v0.1.6

- Add optional e4all internet hosting for Forge 1.12.2: enable in Settings, open to LAN with Online Mode off, and share the generated address. No separate VPN setup required.
- Pin the legacy beta download/checksum and replace only the managed LAN helper while hosting is enabled. User-provided conflicting helpers are preserved with clear guidance.
- Add exact party-size and unknown-count filters, player labels and source links. Two-player examples are not treated as maximum capacities; explicit limits remain excluded even when unknowns are included.
- Rewrite the README with setup, hosting, compatibility, troubleshooting and build documentation, plus a prominent warning that this is an experimental vibecoded hobby project.
- e4all 1.12.2 does not tunnel voice chat. No end-to-end remote joining or relay availability guarantee is claimed.

# v0.1.6

- Add opt-in e4all internet hosting for Forge 1.12.2, with pinned downloads, offline cache support and automatic switching from the managed LAN helper.
- Explain how to share the address, the beta status and the lack of voice tunneling on this legacy build.
- Add party-size filtering, an Include unknown counts option, card labels and source links. Keep documented examples separate from explicit maximums; do not invent three-player support.
- Add five sourced player-count records and tests for filtering, hosting conflicts and switching back to LAN.
- Rewrite the README with setup, troubleshooting, compatibility details and a prominent vibecoded/experimental warning; prepare the repository for public access.

# v0.1.5

- Automatically install LAN Server Properties, CustomSkinLoader and Simple Voice Chat for Forge 1.12.2, including existing instances on online Play.
- Add host/join instructions: the host chooses Open to LAN → Online mode OFF, then friends join using different local names. Voice chat setup uses V.
- Add individual Settings toggles. Pin download checksums, cache mods for offline use, avoid duplicate map-provided mods and preserve modified files.
- Keep third-party mod downloads outside the launcher package. Unsupported game/loader versions remain unchanged.

# v0.1.4

- Replace Accounts with a local Player chooser: inline validation, clear saved-name feedback, keyboard support and first-launch setup.
- Require an explicitly chosen local name before Play; preserve stable Minecraft offline UUIDs and resume the selected map after setup.
- Remove Microsoft sign-in and its authentication dependencies.
- Enable conservative graphics defaults on each map’s first launch, preserving resource packs, controls and later in-game edits. Add opt-out and explicit reapply controls.
- Leave system-memory headroom when selecting the game heap and use a smaller initial heap.
- Test profile persistence, launch gating, options preservation and restart behavior.

# v0.1.3

- Choose the highest pixel-resolution gallery image as each map’s default.
- Include the supplied 1240 × 800 Breeding Simulator screenshot.
- Remove readiness labels and filtering from Browse.
- Put Play above the gallery, group maintenance under World options, and hide idle progress/Cancel. Once Minecraft opens, show in-game instructions instead of a filled progress bar.
- Reduce self-contained executable size with partial trimming while preserving launcher metadata and reflection-based JSON.

# v0.1.2

- Replace category placeholders with images for all 186 listings: original save icons, published covers and matching screenshots.
- Add image galleries, source attribution, summaries, searchable theme tags and archive details.
- Identify 17 resource packs as companion downloads and prevent standalone installation from their detail panels.
- Mark title-based descriptions clearly; omit unrelated screenshots found in some archives.

# Lubcubs Launcher v0.1.1

First private preview for friends. Includes a Minecraft-inspired desktop UI, 186-map offline catalog, recursive MediaFire refresh, local 7z archive import, isolated game instances, exact starter Forge recipes, Microsoft/local profiles and save-preserving fresh copies.

## Downloads

- **Windows x64:** download the `.exe` and run it. No .NET installation required.
- **Linux x64:** download the `linux-x64` executable, run `chmod +x <filename>`, then launch it. A graphical desktop and graphics drivers are required.
- **macOS:** download the matching `.app.zip` and extract the single `.app`. Builds are ad-hoc signed, not Apple notarized. Use macOS Privacy & Security if Gatekeeper requests approval. For legacy 1.12.2 maps on Apple Silicon, choose the **Intel/x64 app under Rosetta 2**.
- Check download integrity using `SHA256SUMS.txt`.

Online initial installation is needed for Minecraft, Java and Forge even when map ZIPs come from a local archive. Local `.7z` import needs 7-Zip (`7z` or `7zz`). Windows/Linux executables unpack their embedded native runtime internally on first run; no DLL sidecars need to be carried alongside the app.

Microsoft sign-in requires a registered public-client application ID with Minecraft API access. Local profiles work immediately. Unknown map requirements remain experimental or need setup; no universal map compatibility is claimed. See README and VALIDATION for testing coverage and limitations.
