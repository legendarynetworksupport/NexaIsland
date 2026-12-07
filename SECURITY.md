# Security Policy

## Supported code

Security fixes are made on the latest code in the `main` branch. Older preview builds may not receive backported fixes. There is currently no automatic updater; always obtain new builds from the official repository:

https://github.com/legendarynetworksupport/NexaIsland

## Reporting a vulnerability

Please do not publish exploit details, tokens, personal data, or proof-of-concept payloads in a public issue.

Use GitHub's **Private vulnerability reporting** / **Report a vulnerability** option in the repository's Security tab when available. Include the affected version or commit, Windows version, impact, and minimal reproduction steps. If private reporting is unavailable, open a short issue asking for a private contact channel without including the vulnerability details.

Never send signing certificates, PFX files, passwords, API keys, or other secrets in a GitHub issue or pull request.

## Security controls

- WPF runs as `asInvoker`; Nexa Island does not request administrator elevation.
- App settings and logs are stored locally under `%LOCALAPPDATA%\NexaIsland`. The app does not upload settings or logs.
- Lyrics lookup contacts only the configured LRCLIB HTTPS API. Responses and persisted JSON have explicit size/depth limits.
- File Shelf opens paths explicitly pinned by the user and asks for confirmation before launching executable/script/shortcut file types.
- CI performs NuGet vulnerability auditing and CodeQL C# analysis. Dependabot checks NuGet and GitHub Actions dependencies weekly. GitHub Dependency Review is not enabled yet because the repository's Dependency Graph setting is off; enable it in Settings → Security → Code security and analysis before re-adding the PR review workflow.
- Release builds are restricted to commits reachable from `main`; release assets receive GitHub build-provenance attestations and SHA-256 manifests.

## Signing status

The source repository does not contain a signing private key or PFX certificate. The build workflow supports optional Authenticode signing when the repository owner provisions protected GitHub Actions secrets `WINDOWS_SIGNING_CERT_BASE64` and `WINDOWS_SIGNING_CERT_PASSWORD`. The workflow signs only trusted pushes to `main` and version tags whose commits are reachable from `main`; PR workflows do not receive signing secrets. Without those secrets, files remain unsigned and Windows/Chrome reputation warnings may still appear. A self-signed certificate is not a substitute for a trusted public code-signing certificate.
