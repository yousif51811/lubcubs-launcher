# Dependencies and content

CmlLib.Core and related CmlLib libraries: MIT. Avalonia: MIT. HtmlAgilityPack: MIT. SharpZipLib: MIT. LZMA SDK: public domain (see package notices). Other transitive dependencies retain their published licenses. Resolve exact versions from the project files and NuGet lockfiles. NuGet package metadata contains full license references.

The application does not bundle Minecraft, Forge, Java runtimes, map ZIPs or mod JARs. These are retrieved at runtime from their original sources or copied from the user's local archive and remain under their original terms. The Forge installer library may open Forge's support/advertising page after successful installation. Terrain textures are original procedural art. Bundled map previews, screenshots and gameplay thumbnails belong to their original creators (Lubcubs, collaborating builders and credited video publishers). Source URLs and archive paths are recorded in ARTWORK-SOURCES.json and shown in the image gallery. Inclusion in this personal launcher does not transfer their rights.

## Optional game mods downloaded at runtime

The launcher downloads unmodified official mod files directly from publisher distribution URLs; they are not included in this repository or launcher packages. Their own licenses apply:

- MixinBooter 4.2 (Mixin 0.8.2), Rongmario and contributors: [official file](https://www.curseforge.com/minecraft/mc-mods/mixin-booter/files/3687785), [LGPL-2.1 source/license](https://github.com/CleanroomMC/MixinBooter). Pinned for legacy mod compatibility; downloaded unmodified at runtime.
- LAN Server Properties 1.0, Rikka0_0 / CISM: [official file](https://www.curseforge.com/minecraft/mc-mods/lan-server-properties/files/2994188), [source branch](https://github.com/rikka0w0/LanServerProperties/tree/1.12.2). All rights retained by the author.
- CustomSkinLoader Universal 15.1, xfl03 and contributors: [official file](https://modrinth.com/mod/customskinloader/version/yyYvYfZI), [GPL-3.0 source/license](https://github.com/xfl03/MCCustomSkinLoader).
- Simple Voice Chat Forge 1.12.2-2.6.27, Max Henkel: [official file](https://modrinth.com/mod/simple-voice-chat/version/YCa5DHCu), [source/license](https://github.com/henkelmax/simple-voice-chat). All rights reserved; upstream beta for this Minecraft version.

- e4all Legacy Forge 2.5.0+1.12.2, Synquox/JustPixel, Skye and xhyrom: [official file](https://modrinth.com/mod/e4all/version/uiDLAdOe), [MIT source/license](https://github.com/Synquox/e4all). Dependencies bundled in the upstream JAR retain their own notices. Downloaded unmodified, not redistributed in launcher packages.

- Optional e4all Legacy Forge 2.5.0+1.12.2, JustPixel / Synquox, skyevg and xhyrom: [official build](https://modrinth.com/mod/e4all/version/uiDLAdOe), [MIT source/license](https://github.com/Synquox/e4all). Downloaded unmodified at runtime, not redistributed in launcher packages; legacy beta limitations apply.

## Tailscale integration

Tailscale is separate software downloaded from [Tailscale's official distribution](https://tailscale.com/download), not included in launcher packages. Its own licenses and service terms apply. The integration uses its local CLI and official sign-in/sharing pages; it is not affiliated with or endorsed by Tailscale. [Source and license](https://github.com/tailscale/tailscale).
