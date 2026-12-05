# Vexo Client
![Vexo logo](assets/logo.svg)

**Your Game. Evolved.**

A free, source-available Minecraft client focused on customization, performance and player choice. Built by the Vexo community, founded by **FluffySharky (Project Owner)**.

## 0.7.0 — Native Windows launcher

The Electron desktop application has been replaced by C# and WPF (.NET 8). The launcher renders native XAML controls and a WPF 3D viewport. No Electron, Chromium, HTML, CSS, WebView, Node.js or npm are required to build or run the desktop application.

- Native dark interface, startup splash, compact navigation, and rotatable 3D Minecraft skin.
- Microsoft account required to launch Minecraft. The developer still needs an authorized application ID in config/project.json. No password collection or paid Vexo subscription.
- Native instance management; CmlLib-based Minecraft, Fabric, Forge and NeoForge installation, and Quilt loader metadata.
- Modrinth search, compatible mod/resource pack/shader installation and local imports.
- Cape Studio with 64 x 32 drawing, erasing, fill, undo and PNG import. Per-instance cosmetic choices.
- Native update checking and checksum-verified installer downloads from stable GitHub releases.
- Windows x64 self-contained .NET publish and Inno Setup installer with normal shortcuts and uninstallation.

## Minecraft-side modules
Existing Java source and module versions (0.6.0) are retained. The Fabric 1.21.1 module includes HUD editing, capes, crowns, emotes, equipment information and a local trail map. Fabric 1.20.1 includes a HUD adapter; Forge 1.21.1 includes an experimental HUD adapter. Fabric builds were confirmed by the project owner before the launcher migration. Forge's obsolete reobfJar dependency was removed, but the updated Forge build remains unverified.

Minecraft version selection covers 1.13–26.3 when versions exist in Mojang metadata. Native in-game features are not available across the whole range. See [compatibility](docs/compatibility.md).

## Migration status
The native launcher is a new source preview, not a fully tested release. Microsoft app approval is still unresolved. Native clip capture/trimming, cosmetic service launcher integration, full game-version ports and migration of Electron user data remain outstanding. The optional private service in service/ still uses Node independently; it is not part of the launcher installer. The old Electron launcher is retained in Git history, not in the active source tree.

## Build
Install .NET 8 SDK, JDK 21, Gradle 8.8 and Inno Setup 6. Run `build-windows.cmd` or `build-windows.cmd --all` for all three game modules. See [BUILDING.md](BUILDING.md). No GitHub Actions subscription needed.

The output is `dist/Vexo-Client-Setup-0.7.0.exe`. Build and test locally before publishing. The installer is unsigned.

[License](LICENSE): noncommercial source-available with attribution; not OSI-approved open source. Third-party dependencies retain their licenses. Minecraft is not included in the repository. Unofficial project, not affiliated with Mojang or the other clients.

Launcher UI follow-up: native dark selection controls, page transitions, compact Modrinth cards, custom instance PNG icons, recoverable instance removal, launcher appearance settings and full-body skin preview. The cape builder and HUD editor are in-game in the Fabric 1.21.1 adapter. Version browsing uses official stable releases at or above 1.13, not a hard-coded maximum. Microsoft sign-in still requires an authorized project ID; no ID is bundled. Windows runtime testing remains required.

The Servers page now displays a curated featured selection ranked by available live player counts via mcsrvstat.us, with icons and bookmarks. This is not a comprehensive global ranking. Server address/status requests use that external service. Launcher navigation no longer includes a cosmetic editor.
