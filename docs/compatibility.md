# Vexo compatibility matrix

| Minecraft | Launcher selection | Vexo Fabric module | Vexo Forge module |
|---|---|---|---|
| 1.13–1.13.2 | Vanilla/Forge when upstream supports it | Not standard Fabric | Port pending |
| 1.14–1.20.6 | Loader metadata required | Port pending | Port pending |
| 1.21.1 | Fabric/Forge plus other upstream loaders | HUD, cape, crown, emote source | HUD source preview |
| 1.21.2–1.21.11 | Loader metadata required | Port pending (render-state API changes) | Port pending |
| 26.1–26.3 | Loader metadata required | Port pending (Java 25, new APIs) | Port pending |

Launcher accepts only Mojang release versions in the requested numeric range. Loader APIs decide whether specific builds exist. The launcher checks the required Java major version from the selected game's Mojang metadata and never injects a JAR into an unmatched game/loader. Fabric and Forge have different APIs and mapping names. Shared animation math is in client-common. For future ports, implement loader-specific rendering, lifecycle and UI adapters, build a version-specific artifact and add the exact version/loader mapping to src/compat.cjs after compile and smoke tests. Source preview does not imply tested support. Cosmetics are local, no network identity service or emote broadcast.
