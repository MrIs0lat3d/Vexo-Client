# Build on Windows (no GitHub Actions required)
Install Node.js 22 LTS (nodejs.org), Eclipse Temurin JDK 21 (adoptium.net), and Gradle 8.8 (gradle.org/releases). Set JAVA_HOME to your JDK directory and add its bin and Gradle's bin to PATH. Open a new Command Prompt and check node --version, java -version and gradle --version. Download this repository ZIP from the green Code button and extract it, or clone it with Git. Open Command Prompt in the repository root and run:

```bat
build-windows.cmd
```

The script compiles the Fabric module, copies its remapped JAR into the launcher's assets, installs Node dependencies, runs syntax checks and unit tests, generates the installer icon and packages the unsigned NSIS setup. The first run downloads build dependencies; internet is required. No payment or cloud build is required. Expected outputs:
- dist/Vexo-Client-Setup-0.6.0.exe
- client/build/libs/vexo-ingame-0.6.0.jar

If it fails, copy the first actual error from the terminal (do not share tokens or account data). Build is not verified until the script completes. For dev testing, run npm start after build, or run gradle -p client runClient to test the Fabric module in a development environment (not a substitute for an owned account on multiplayer). The launcher needs its own approved Microsoft public client ID for account sign-in. Java 21 is required for Minecraft 1.21.1. The installer is unsigned.

Publish manually: on GitHub Releases select Draft a new release, create a v0.6.0 tag targeting the source commit, mark as prerelease until tested, attach the setup EXE and optionally the remapped JAR, and publish. Automatic cloud builds are now manual-only; leave them disabled if GitHub requires payment.

## Rebuild just the Windows installer
If the Fabric JAR was already compiled and copied into assets/client, run `build-installer.cmd`. This skips Gradle. XMCL versions are pinned to avoid unresolved workspace dependencies. The installer uses NSIS, creates Start Menu and desktop shortcuts, and includes an uninstaller. User data is preserved on uninstall.


## Publishing updates without GitHub Actions
Build with `build-windows.cmd` (or `build-installer.cmd` when the current 0.6 JAR is bundled). On GitHub create a non-draft, non-prerelease tag matching package.json, e.g. v0.6.0. Upload `dist/Vexo-Client-Setup-0.6.0.exe`, `dist/Vexo-Client-Setup-0.6.0.exe.blockmap` (if generated) and `dist/latest.yml`. Do not rename the generated files or edit the manifest. Do not commit `dist/win-unpacked` to Git. The stable download URL is the GitHub latest release page; users install the current setup, and installed Vexo automatically checks and downloads future updates with a restart confirmation. Bump package.json version for each subsequent release. Sign installers before public production distribution; this development setup is unsigned. No automatic updates in npm start.

## Optional permanent online installer
Run `build-online-setup.cmd` on Windows after or independently of the full setup build. It uses the Windows .NET Framework compiler and creates `dist/Vexo-Online-Setup.exe`. Publish this bootstrapper as an additional release asset. Every time it runs, it queries the repository's latest stable vMAJOR.MINOR.PATCH release, downloads the exact matching full NSIS installer, checks the release asset's SHA-256 and length, and asks before opening it. This avoids version-independent web packages with disabled integrity checks. The release must be public and contain the original full installer filename. The bootstrapper and full installer are unsigned development executables; use code signing before public distribution. A release must exist before the bootstrapper can download anything. The full NSIS installer can still be used offline.

## Optional Forge preview
`build-windows.cmd --forge` builds the Fabric 1.21.1 module plus the separate Forge 1.21.1 HUD preview. `build-forge.cmd` can also be run alone to add the Forge JAR to an existing build. This Forge port has not been compiled or run here; do not mark it stable until both succeed. It implements a four-module HUD and settings; cape and animation rendering are currently Fabric-only. Use the launcher Wardrobe to save per-instance cosmetic designs. Minecraft releases 1.13–26.3 are launcher selection targets, not a claim that every loader/version or Vexo module works. Java must match the Mojang version metadata. No public sign-in without the developer's approved application.

## 0.6.0 optional modules and services
- `build-windows.cmd --all`: compile the 1.21.1 Fabric module, 1.20.1 Fabric HUD and Forge 1.21.1 HUD preview. Stops on any compile failure.
- `build-windows.cmd --legacy`: include only the additional 1.20.1 Fabric adapter.
- `build-windows.cmd --forge`: include the separate Forge preview.
- Runtime selection defaults to auto. Required Java major is read from the selected official version metadata, and the launcher checks installed executables before downloading a verified Temurin archive for Windows x64.
- Performance/HUD/map presets only install matching release files; upstream mod availability and server rules vary.
- Clip Studio records video only from a selected Minecraft window, up to 60 seconds, and exports WebM. No microphone capture or uploads.
- See docs/cosmetic-service.md for the optional private service, which is not included in the public installer as a running server.
All 0.6.0 native builds, recording, runtime downloads and service connections still need end-to-end testing.

## Build Java selection
All three Windows module build scripts automatically select and verify JDK 21, clear inherited JVM option variables only for the build process, and explicitly set Gradle's JVM directory. Java 25 may remain installed for other games. If detection fails, set `VEXO_JAVA_HOME` to your JDK 21 directory (not its bin folder), then rerun the build. No system-wide environment settings are changed.
