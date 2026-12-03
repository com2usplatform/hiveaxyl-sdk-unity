# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [2.0.0] - 2026-12-03

### Added

- `NoCredentials` implements the new `INoCredentialsOutcome` marker, declared in the add-on's namespace, so the outcome is handled like every other domain outcome. The type itself is unchanged.

### Changed

- `IAndroidCredentialManagerPlugin.LoginAsync` now throws `ArgumentNullException` or `ArgumentException` for an invalid request when it is called, instead of returning a task that fails with it.
- `GoogleIdTokenCredential.DisplayName`, `GivenName`, `FamilyName`, `ProfilePictureUri`, `PhoneNumber` and `Email` are now `string?`, `null` when Google returns no value instead of an empty string.
- `GoogleIdOption.FilterByAuthorizedAccounts` is now `bool?`, and `HostedDomainFilter` of `GoogleIdOption` and `SignInWithGoogleOption` is `string?`. An option left `null` is not passed to Google, so an unset `FilterByAuthorizedAccounts` now offers only the accounts that already authorized the app, Google's default, instead of every account on the device. A `GoogleIdOption` that sets `RequestVerifiedPhoneNumber` must now also set `FilterByAuthorizedAccounts` to `false`, or `LoginAsync` fails with `InvalidArgument`.
- `CredentialOption` and `Credential` now hold exactly one member. Each member is a sealed nested class whose `Value` holds its data (`CredentialOption.GoogleId`, `CredentialOption.SignInWithGoogle`, `Credential.GoogleIdToken`), replacing the `GoogleId`, `SignInWithGoogle` and `GoogleIdToken` properties. A credential type this SDK version does not know arrives as `Credential.Unknown`.

### Removed

- The public constructor of `AndroidCredentialManagerPlugin` and the generated `AndroidCredentialManagerService` class with its `Register()`. The add-on is now registered only by `AddCredentialManager()`, which skips the Unity Editor and platforms the add-on does not support.
- `IAndroidCredentialManagerServiceBridge` is no longer public. Call the add-on through `IAndroidCredentialManagerPlugin`.

## [1.0.0] - 2026-09-29

### Added

- Google sign-in on Android via the Credential Manager unified picker: `IAndroidCredentialManagerPlugin.LoginAsync` returns the Google ID token credential. `GoogleIdTokenCredential.UniqueId` is the stable Google account id — the value to send as `providerUserId` — and `Email` is the account's email address; the deprecated Google `Id` field is forwarded verbatim but holds an email, not an identifier. User cancellation and the no-saved-credentials case surface as the typed `UserCanceled` / `NoCredentials` outcomes.
- Registered with `b.AddCredentialManager()`; available on Android player builds only.
- Requires `com.google.android.libraries.identity.googleid:googleid` 1.2.0 or newer at runtime; an older resolved version fails with a `FailedPrecondition` naming the requirement.
- The raw native response is preserved on every result variant via `RawResponse`, including the id token and account email on `Success`.
