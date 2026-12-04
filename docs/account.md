# Local Microsoft sign-in

Vexo uses an OAuth public desktop application, PKCE S256, random state, and a loopback callback bound only to 127.0.0.1. Register the redirect URI http://127.0.0.1/callback as a public/native redirect (the port is chosen at runtime). See Microsoft redirect URI documentation for loopback registration. The app ID is public, not a password or client secret. Minecraft service access must be approved separately; the project does not ship another launcher's ID.

The browser talks to Microsoft, and the launcher exchanges the token with Xbox Live, XSTS, then Minecraft Services directly. No Vexo account server is involved. Refresh tokens stay on the device, encrypted by Electron safeStorage when supported. Sign-out removes the local encrypted account file. No offline entitlement bypass is included. Minecraft Java ownership and applicable family permissions are required.

Do not share tokens, account files, or authentication URLs containing codes. End-to-end login testing is pending.
