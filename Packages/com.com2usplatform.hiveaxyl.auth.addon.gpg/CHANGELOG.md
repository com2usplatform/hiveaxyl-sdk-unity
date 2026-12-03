# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [2.0.0] - 2026-12-03

### Added

- `NotAuthenticated` implements the new `INotAuthenticatedOutcome` marker, declared in the add-on's namespace, so the outcome is handled like every other domain outcome. The type itself is unchanged.

### Changed

- `IGooglePlayGamesPlugin.IsAuthenticatedAsync`, `SignInAsync` and `RequestServerSideAccessAsync` now throw `ArgumentNullException` or `ArgumentException` for an invalid request when they are called, instead of returning a task that fails with it.
- The Android dependency folder is now `HiveAxylAuthAddonGPGDeps.androidlib` instead of `HiveAxylAuthAddonGpgDeps.androidlib`. Build scripts and project settings that refer to the old name have to change.

### Removed

- The public constructor of `GooglePlayGamesPlugin` and the generated `GooglePlayGamesService` class with its `Register()`. The add-on is now registered only by `AddGooglePlayGames()`, which skips the Unity Editor and platforms the add-on does not support.
- `IGooglePlayGamesServiceBridge` is no longer public. Call the add-on through `IGooglePlayGamesPlugin`.

## [1.0.0] - 2026-09-29

### Added

- Google Play Games Services v2 sign-in on Android: `IGooglePlayGamesPlugin` with `IsAuthenticatedAsync`, `SignInAsync`, `RequestServerSideAccessAsync` (returns the raw `ServerAuthCode` for backend verification), and `CancelCurrentSignIn`. Sign-in UI dismissal surfaces as the typed `UserCanceled` outcome; an unauthenticated server-side access request as `NotAuthenticated`.
- Registered with `b.AddGooglePlayGames()`; available on Android player builds only.
