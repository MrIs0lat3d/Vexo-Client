# Build on Windows (no GitHub Actions required)
Install Node.js 22 LTS (nodejs.org), Eclipse Temurin JDK 21 (adoptium.net), and Gradle 8.8 (gradle.org/releases). Set JAVA_HOME to your JDK directory and add its bin and Gradle's bin to PATH. Open a new Command Prompt and check node --version, java -version and gradle --version. Download this repository ZIP from the green Code button and extract it, or clone it with Git. Open Command Prompt in the repository root and run:

```bat
build-windows.cmd
```

The script compiles the Fabric module, copies its remapped JAR into the launcher's assets, installs Node dependencies, runs syntax checks and unit tests, generates the installer icon and packages the unsigned NSIS setup. The first run downloads build dependencies; internet is required. No payment or cloud build is required. Expected outputs:
- dist/Vexo-Client-Setup-0.3.0.exe
- client/build/libs/vexo-ingame-0.3.0.jar

If it fails, copy the first actual error from the terminal (do not share tokens or account data). Build is not verified until the script completes. For dev testing, run npm start after build, or run gradle -p client runClient to test the Fabric module in a development environment (not a substitute for an owned account on multiplayer). The launcher needs its own approved Microsoft public client ID for account sign-in. Java 21 is required for Minecraft 1.21.1. The installer is unsigned.

Publish manually: on GitHub Releases select Draft a new release, create a v0.3.0 tag targeting the source commit, mark as prerelease until tested, attach the setup EXE and optionally the remapped JAR, and publish. Automatic cloud builds are now manual-only; leave them disabled if GitHub requires payment.

## Rebuild just the Windows installer
If the Fabric JAR was already compiled and copied into assets/client, run `build-installer.cmd`. This skips Gradle. XMCL versions are pinned to avoid unresolved workspace dependencies. The installer uses NSIS, creates Start Menu and desktop shortcuts, and includes an uninstaller. User data is preserved on uninstall.
