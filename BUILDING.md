# Native Windows build — Vexo 0.7.0

## Prerequisites (free)
- .NET 8 SDK, Windows x64: https://dotnet.microsoft.com/download/dotnet/8.0
- Inno Setup 6: https://jrsoftware.org/isdl.php
- JDK 21 and Gradle 8.8 already used for the Minecraft modules.

The launcher requires neither Node.js nor npm. Players installing the self-contained Windows setup do not need to install .NET separately.

## Build
Open CMD in the repository root.
```bat
build-windows.cmd
```
For all three module targets, use `build-windows.cmd --all`. To compile only the native desktop application and package already built JARs in assets/client, use `build-installer.cmd`.

The Minecraft module version remains 0.6.0 intentionally; the new desktop launcher is 0.7.0. If the optional Forge build fails, you can still package the Fabric modules using build-installer.cmd. No full native desktop compile has been verified yet.

For desktop development:
```bat
dotnet build launcher\Vexo.Client.csproj -c Release
dotnet run --project launcher\Vexo.Client.csproj
```

## Outputs
- dist/publish/Vexo Client.exe (native application, run from its published folder with accompanying DLLs)
- dist/Vexo-Client-Setup-0.7.0.exe (normal per-user installer)
- Optional: run build-online-setup.cmd to create dist/Vexo-Online-Setup.exe

Test installation, first start, skin preview, content browsing, sign-in when authorized, and game launch before publishing. Publish a stable release tagged v0.7.0 and attach the full setup executable. The native updater reads GitHub release metadata and validates the SHA-256 digest and size before opening an update installer. No latest.yml, blockmap or Electron updater is used. Do not upload dist/publish as a release asset. Use signed executables for production distribution; these are unsigned development builds.

## Accounts
The public developer application ID in config/project.json must be authorized for Minecraft. There is no user-facing application ID setting. Do not purchase a paid subscription or share secrets. Registration requirements remain unresolved. Vexo will not launch Minecraft using an unauthenticated account.

## Data
The new launcher stores instances and settings in %LOCALAPPDATA%\Vexo Client. The existing Electron game data remains untouched, normally under %APPDATA%\Vexo Client or %APPDATA%\vexo-client. Automatic import is not implemented; back up worlds before manually transferring any instance files. The private multiplayer cosmetic service remains optional and is not included in the native launcher build.

## Java
Build scripts automatically select JDK 21 and clear inherited Java option variables in the build session. If detection fails, set VEXO_JAVA_HOME to the installed JDK 21 folder, not its bin folder.

## Known limitations
Native UI rendering and .NET/Inno compilation still need Windows validation; the runtime installer library's newer Minecraft and Forge support needs real testing. The desktop clip recorder, multiplayer cosmetic handshake, all-version native in-game adapters, and full Forge parity are not yet ported.

The launcher and setup embed the Vexo icon. Native Fabric and Quilt setup use official loader metadata. The Xbox requests preserve the required JSON field capitalization. These source-level corrections still require Windows compilation and login testing.

## Startup troubleshooting
The native launcher writes startup phases and exceptions to `%LOCALAPPDATA%\Vexo Client\startup.log`. If the window fails to open, read the log rather than reinstalling Java or rebuilding Minecraft modules. Run `dotnet run --project launcher\Vexo.Client.csproj -- --safe-rendering` to test WPF software rendering if the normal launch fails. Optional icon and skin-preview failures do not block access to the other launcher pages. Do not share account files or tokens. Windows runtime validation is still required.

An already authorized Microsoft application can be supplied for local builds with `set VEXO_MICROSOFT_CLIENT_ID=YOUR_AUTHORIZED_APPLICATION_ID`; Vexo will not silently impersonate a different launcher. No ID is present in config/project.json. Version browsing now accepts newer official stable releases; native module support remains exact-version only.

Smoke-test the launcher UI before compiling the game modules: open all navigation pages, verify dropdown item colors and keyboard selection, create and remove a test instance (recoverable data is under removed-instances), import a test PNG icon, browse Modrinth, inspect server status, and verify accent/theme changes persist after restart.

## Official Minecraft Launcher handoff (experimental)
If no authorized Vexo OAuth application is configured, Play can prepare a normal Vexo installation in the already-installed official Minecraft Launcher. Sign in there first, close it, create a Vexo instance and choose Prepare for Minecraft Launcher. Vexo uses the official launcher game-file directory for version metadata and libraries, while its game directory, worlds, mods and options remain isolated. Existing launcher installation profile files are backed up before adding the Vexo entry. Reopen the official launcher and choose Vexo - your instance. No Microsoft account storage or tokens are read, no ownership checks are bypassed. Direct Vexo login still requires approval. This handoff is new source code and needs Windows end-to-end testing.
