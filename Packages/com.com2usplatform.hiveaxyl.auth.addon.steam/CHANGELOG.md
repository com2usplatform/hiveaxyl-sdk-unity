# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [2.0.0] - 2026-12-03

### Added

- `NotAuthenticated` implements the new `INotAuthenticatedOutcome` marker, declared in the add-on's namespace, so the outcome is handled like every other domain outcome. The type itself is unchanged.

### Changed

- `ReleaseTicket` now takes a `ReleaseTicketRequest` whose `TicketHex` holds the ticket, instead of the hex string. Calls to it, and classes that implement `ISteamPlugin` themselves such as test doubles, have to change.

### Removed

- The public constructor of `SteamPlugin`. The add-on is now registered only by `AddSteamAuth()`, which skips the Unity Editor and platforms the add-on does not support.
- `ISteamServiceBridge` is no longer public. Call the add-on through `ISteamPlugin`.

## [1.0.0] - 2026-09-29

### Added

- Steam authentication on Windows and macOS: `ISteamPlugin.GetAuthTicketForWebApiAsync` returns a hex-encoded Steam Web API session ticket via `ISteamUser::GetAuthTicketForWebApi`. A delivered ticket stays alive until the backend validates it — call `ReleaseTicket(ticketHex)` once validation completes, since Steam caps concurrently outstanding tickets; `Dispose` cancels any unreleased ticket as a shutdown backstop.
- Registered with `b.AddSteamAuth()`; available on Windows / macOS player builds only.
- Depends on `com.com2usplatform.hiveaxyl.steamworks` for Steamworks SDK access, shared with the Steam payments add-on.
