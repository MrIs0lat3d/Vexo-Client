<p align="center"><img src="assets/logo.svg" width="160" alt="Vexo"></p>
<h1 align="center">VEXO CLIENT</h1>
<p align="center"><strong>Your Game. Evolved.</strong></p>

## Your game should feel like yours.
Lunar, LabyMod, Badlion and Feather each have their own approach. Vexo takes a different path: a free, source-available Minecraft launcher built around player choice, customization and community. No premium Vexo feature tiers are planned.

**Early development preview, not a finished replacement for other clients.**

### Foundation
- Vexo desktop interface, original vector icons, game instances and mod browsing.
- Microsoft/Xbox browser authentication with local account storage. No separate Vexo account or authentication server required. An approved application ID is required before Minecraft login works.
- Modrinth mods, resource packs and shaders, version and loader filters, local imports.
- Minecraft launch integration, server bookmarks, screenshots, settings and Windows installer pipeline.
- Loader targets: Vanilla, Fabric, Forge, NeoForge and Quilt (integration tests pending).

### Vexo Studio — 0.5.0
Fabric 1.21.1 source module: Escape → Vexo Studio opens a custom HUD editor with six widgets, draggable positions, accent colors, compact mode, three local capes, a 64×32 cape editor with PNG import and a Vexo-branded title and splash screen. The Windows build bundles the module and installs Fabric API for compatible instances. Build verification pending. See [client/README.md](client/README.md).

### 0.6.0 feature status
- Managed Java detection and checksum-verified runtime downloads for Windows x64.
- Version-matched Modrinth performance, HUD and minimap presets, including an optional VulkanMod preset. Third-party mods retain their own licenses; no measured FPS improvements are claimed.
- CurseForge search and downloads through an authorized developer API key, honoring author distribution restrictions.
- Clip Studio: explicitly selected Minecraft window capture, video-only recording, local import, preview, trimming and WebM export.
- Fabric 1.21.1: ten configurable HUD modules, equipment durability, attack cooldown, session trail map, cape/crown/emote rendering and optional private cosmetic synchronization.
- Fabric 1.20.1: separate eight-module HUD/layout adapter. Forge 1.21.1: initial HUD adapter.
- Private self-hosted cosmetic service: verified Minecraft identities, preset capes/crowns, emote events and badges; opt-in, allowlisted, not deployed by default. Custom capes remain local.

**Still outstanding:** native adapters for the rest of the 1.13–26.3 version range, full Forge parity, moderated multiplayer custom cape uploads, publicly hosted cosmetic service, audio and advanced video editing, actual client/loader compatibility tests and performance benchmarks. The source previews are not a claim of successful game compilation, Windows packaging or runtime tests.

### Development
Install Node.js 22 and appropriate Java. Run `npm install`, `npm run check`, `npm test`, `npm start`. Windows installer: `node scripts/icon.cjs` then `npm run dist`. Build locally without Actions using `build-windows.cmd`; see [Windows build instructions](BUILDING.md). CI is manual-only and publishes only after successful checks. See [Actions](https://github.com/MrIs0lat3d/Vexo-Client/actions) and [Releases](https://github.com/MrIs0lat3d/Vexo-Client/releases).

### Account setup
Register a public Microsoft desktop application with personal account support and loopback redirect `http://127.0.0.1/callback` and obtain Minecraft API access. Set its approved ID in config/project.json. Never reuse another launcher's application identity. Minecraft Java ownership required. Tokens are encrypted using the OS credential facility, if available; otherwise sessions are memory-only. No password is collected.

### Project owner
**FluffySharky — Project Owner.** Configure the verified Minecraft UUID in config/project.json to associate the owner badge with an authenticated account. A local badge is not a remote authorization mechanism. Future administrative permissions require a verified service.

[Non-commercial source license](LICENSE): free use and modification with attribution; no commercial resale. Not OSI open source. Third-party licenses remain intact. Unofficial project, not affiliated with Mojang or the other clients. Minecraft is not distributed in this repository.


## Vexo 0.4 — desktop redesign
A compact launcher navigation rail, real skin texture preview with mouse rotation, native Windows titlebar controls, startup animation, and automatic GitHub Releases updates. Microsoft sign-in is mandatory for play. The public application identifier is developer configuration, not a player setting. Fabric and Forge remain launcher targets; custom Vexo in-game features currently target Fabric 1.21.1. No cheat features are included. Release update delivery and Windows UI still require end-to-end testing.

Optional permanent online setup: `build-online-setup.cmd` creates a Windows bootstrapper that downloads the latest public stable installer and checks its SHA-256 before opening it. See [BUILDING.md](BUILDING.md).

## Vexo 0.5 — cosmetics and compatibility
Launcher Wardrobe includes a 64×32 cape editor, custom PNG import, presets, crown and emote selection. Fabric 1.21.1 adds local crown geometry and timed Wave/Cheer/Dance animations. The separate optional Forge 1.21.1 HUD module is a source preview. Launcher selection covers release versions 1.13–26.3 and prevents incompatible Vexo JAR installation; not all versions have client adapters yet. See [Compatibility](docs/compatibility.md). All new game-side rendering is compile/runtime unverified until built on your PC.


## Build 0.6.0
Run `build-windows.cmd --all` to attempt the Fabric 1.21.1, Fabric 1.20.1 and Forge 1.21.1 builds and package the launcher. Each optional module can also be built separately. See [build instructions](BUILDING.md), [compatibility](docs/compatibility.md) and [private cosmetic service](docs/cosmetic-service.md).
