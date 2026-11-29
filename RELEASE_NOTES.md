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
