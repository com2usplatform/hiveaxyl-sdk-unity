# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [2.0.0] - 2026-12-03

### Changed

- `ClearAsync` now takes a `SecureStorageClearRequest` before the cancellation token, like `SaveAsync`, `LoadAsync` and `DeleteAsync`. Calls to it, and classes that implement `ISecureStorage` themselves such as test doubles, have to change.
- `SaveAsync`, `LoadAsync` and `DeleteAsync` now throw when the key or value breaks its limits, instead of returning a `Failure` or, on Windows, saving a null value as an empty string: `ArgumentNullException` for a null key or value, and `ArgumentException` for a key that is empty or longer than 256 UTF-16 code units. Every platform now counts the key length in UTF-16 code units; Apple counted characters and Windows counted UTF-8 bytes.

### Removed

- The public constructor of `SecureStoragePlugin` and the generated `SecureStorage` class with its `Register()`. Secure storage is now registered only by `AddSecureStorage()`, which skips the Unity Editor and platforms without a secure store.
- `ISecureStorageBridge` is no longer public. Call secure storage through `ISecureStorage`.

### Fixed

- Android: `ClearAsync` now fails with `AccessDenied` when it cannot delete the stored encryption keys, instead of continuing and possibly reporting success.
- macOS: `LoadAsync` now returns `Failure` with `FailedPrecondition` when the app is signed without any entitlement the Keychain can form an access group from (`keychain-access-groups`, the app identifier or App Groups), instead of reporting the key as absent. Such an app cannot store anything, and `SaveAsync` and `DeleteAsync` already failed the same way. iOS builds and macOS builds that carry one of these entitlements are unaffected.

## [1.0.0] - 2026-09-29

### Added

- `ISecureStorage` — encrypted string persistence over each platform's secure store, with `SaveAsync`, `LoadAsync`, `DeleteAsync`, and `ClearAsync`. `LoadAsync` reports key absence as a successful load with a null value.
- Platform backends: Android (encrypted DataStore), iOS / macOS (Keychain, scoped per app), and Windows (DPAPI, current-user scope).
- Typed recovery outcomes: `Save` / `Load` / `Delete` expose `DataCorrupted` and `AccessDenied`; `Clear` exposes only `AccessDenied`, so an app cannot be led to wipe intact data. `DataCorrupted` is reserved for locally confirmed, permanent corruption — recoverable faults (disk full, transient I/O) surface as a plain `Failure` so the store is preserved. The `IDataCorruptedOutcome` / `IAccessDeniedOutcome` markers let an app branch on the recovery path uniformly across all four calls.
- Registered with `b.AddSecureStorage()`; available on iOS / macOS / Android / Windows player builds only. Windows additionally requires the Microsoft Visual C++ 2015–2022 Redistributable (x64) on every machine that runs the game, including your own while developing.
