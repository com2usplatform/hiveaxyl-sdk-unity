# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [2.0.0] - 2026-12-03

### Added

- `AlreadyStarted` implements the new `IAlreadyStartedOutcome` marker, declared in the add-on's namespace, so the outcome is handled like every other domain outcome. The type itself is unchanged.

### Changed

- `StartCallbackListenerAsync` and `StopCallbackListenerAsync` now take an empty request before the cancellation token (`StartCallbackListenerRequest`, `StopCallbackListenerRequest`). Calls to these methods, and classes that implement the interface themselves such as test doubles, have to change.
- `StopCallbackListenerAsync` with an already-cancelled token now returns a failure with `Cancelled` and leaves the listener registered until the next stop or `Dispose`, like every other cancelled call. Before, it ignored the cancellation and always unregistered.

### Removed

- The public constructor of `SteamMicrotransactionsPlugin`. The add-on is now registered only by `AddSteamMicrotransactions()`, which skips the Unity Editor and platforms the add-on does not support.
- `ISteamMicrotransactionsServiceBridge` is no longer public. Call the add-on through `ISteamMicrotransactionsPlugin`.

## [1.0.0] - 2026-09-29

### Added

- Steam Microtransactions callback surface on Windows and macOS: `ISteamMicrotransactionsPlugin.StartCallbackListenerAsync` registers the Steamworks `MicroTxnAuthorizationResponse_t` listener and the `MicroTxnAuthorizationResponse` event delivers the raw response (`AppId` / `OrderId` / `Authorized`) on the engine main thread; `StopCallbackListenerAsync` unregisters idempotently. Re-registration surfaces as the typed `AlreadyStarted` outcome, and starting before `SteamAPI.Init()` fails with a `FailedPrecondition` naming the cause.
- Registered with `b.AddSteamMicrotransactions()`; available on Windows / macOS player builds only.
- Depends on `com.com2usplatform.hiveaxyl.steamworks` for Steamworks SDK access, shared with the Steam auth add-on.
