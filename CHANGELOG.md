# Changelog

All notable changes to **TownCrier-SBCompat** will be documented in this file.

## [0.1.0] - 2026-12-04

### Added
- Initial .NET 8 Roslyn C# sidecar plugin (`compat.streamerbot.v1`) for TownCrier.
- Compiles and executes Streamer.bot `Execute C# Code` and `Execute C# Method` sub-actions with `CPH` API bindings and TownCrier host callbacks.
- GitHub Actions CI and tag-triggered release workflow with self-contained `win-x64` zip, SHA-256 checksums, and SLSA Build Provenance attestation.
