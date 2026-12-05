# Vexo private cosmetic service

The optional service uses Minecraft's session-server join/hasJoined proof. The launcher sends the Minecraft access token only to Mojang. The Vexo service verifies the challenge, then issues a separate short-lived Vexo token. It stores cosmetic presets and emote events in memory; no passwords, custom images, IP logs, friend lists, or Minecraft server addresses are stored. No public discovery, chat, arbitrary uploads, or payment features.

For development on Windows CMD:
```bat
set "VEXO_ALLOWED_UUIDS=YOUR_VERIFIED_UUID,FRIEND_VERIFIED_UUID"
set "VEXO_OWNER_UUID=YOUR_VERIFIED_UUID"
npm run cosmetic-service
```
Set cosmeticServiceUrl in config/project.json to http://127.0.0.1:8787 for local development. For private remote access use an administrator-controlled HTTPS reverse proxy, retain the UUID allowlist, and configure its URL before packaging. Do not expose the plaintext HTTP listener publicly. Each player explicitly enables Multiplayer cosmetics in launcher Settings. The service is not deployed by this repository. A production service needs hosting, security review, privacy notice and moderation before accepting arbitrary user content. Custom capes remain local. Session data expires on disconnect or after two hours; service restarts clear its in-memory directory. Developer controls Project Owner by verified UUID, not mutable username.

The game-side adapter uses preset assets and the authenticated directory; this is a source preview pending integration tests. No sharing outside opted-in private service members.
