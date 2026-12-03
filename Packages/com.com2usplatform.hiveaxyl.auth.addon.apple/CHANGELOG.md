# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [2.0.0] - 2026-12-03

### Changed

- `IAppleSignInPlugin.LoginAsync` now throws `ArgumentNullException` or `ArgumentException` for an invalid request when it is called, instead of returning a task that fails with it.
- `AppleSignInServiceLoginResponse.AuthorizationCode` and `Email` are now `string?`, `UserName` is `AppleUserName?`, and `GivenName`, `FamilyName` and `MiddleName` of `AppleUserName` are `string?`. Each is `null` when Apple returns no value, such as `Email` after the first sign-in, instead of an empty string.

### Removed

- The public constructor of `AppleSignInPlugin` and the generated `AppleSignInService` class with its `Register()`. The add-on is now registered only by `AddAppleSignIn()`, which skips the Unity Editor and platforms the add-on does not support.
- `IAppleSignInServiceBridge` is no longer public. Call the add-on through `IAppleSignInPlugin`.

## [1.0.0] - 2026-09-29

### Added

- Sign in with Apple on iOS / macOS: `IAppleSignInPlugin.LoginAsync` runs the native `ASAuthorizationController` flow and returns the raw Apple credential — user identifier, identity token, authorization code, email, name, and real-user status. User cancellation surfaces as the typed `UserCanceled` outcome, which implements the cross-add-on `IUserCanceledOutcome` marker so one handler can match the OS-UI cancel across add-ons.
- Registered with `b.AddAppleSignIn()`; available on iOS / macOS player builds only.
- Xcode build post-processor that enables the "Sign in with Apple" capability and writes the `com.apple.developer.applesignin` entitlement into the generated project. App ID and provisioning-profile setup in the Apple Developer Portal remains a manual step.
