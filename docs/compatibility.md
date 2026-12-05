# Vexo compatibility matrix (0.6.0 source preview)

| Minecraft | Launcher selection | Native Fabric adapter | Native Forge adapter |
|---|---|---|---|
| 1.13–1.13.2 | Vanilla/Forge when upstream supports it | Not standard Fabric | Pending |
| 1.14–1.19.4 | Loader metadata required | Pending | Pending |
| 1.20.1 | Loader metadata required | Eight-module HUD and layout editor | Pending |
| Other 1.20 releases | Loader metadata required | Pending | Pending |
| 1.21.1 | Fabric/Forge plus upstream loaders | HUD, local capes, crowns, emotes, private sync, trail map | Initial HUD |
| 1.21.2–1.21.11 | Loader metadata required | Pending | Pending |
| 26.1–26.3 | Loader metadata required | Pending | Pending |

Launcher accepts Mojang release versions in the requested numeric range. The launcher checks the required Java version and routes only exact version/loader-matched native JARs. Compatible community HUD, map and performance mods can be discovered through Studio's presets. This does not convert them into Vexo-native modules or imply all versions support them. The 1.21.1 Fabric adapter includes a local session-only trail map, not a full terrain minimap. Private service synchronization is optional, requires an authenticated Minecraft account, a configured HTTPS endpoint (localhost HTTP for development) and a UUID allowlist. It shares preset cosmetic choices, not arbitrary custom PNGs. No native adapter is marked runtime-tested.

## Porting policy
Each Minecraft/loader combination needs a separately compiled and tested adapter; share pure math and the existing per-instance JSON schema where possible. Do not copy a JAR to an unsupported version. Do not claim performance improvements without repeatable benchmarks.
