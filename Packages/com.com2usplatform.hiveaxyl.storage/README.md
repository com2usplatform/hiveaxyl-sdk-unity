# Hive Axyl Storage

Secure storage module for Hive Axyl SDK.

Persists string values under string keys in an encrypted, app-scoped store that
survives application restarts, over each platform's own secure store: Keychain
on iOS and macOS, a Proto DataStore file encrypted with Tink AES256-GCM on
Android, DPAPI on Windows. Supported platforms: **Android API 29+**,
**iOS 17.0+**, **macOS 15.0+**, **Windows 11 x64**.

What to store, when to re-read it and how to recover a store that was cleared
are the app's responsibility.

## Requirements

- On macOS, either export the player as an **Xcode project** and build the app
  from that project, or sign a directly built .app yourself with a **Developer
  ID** identity and the Keychain Sharing entitlement (`keychain-access-groups`).
  The module writes that entitlement into the generated project's
  `HiveAxyl.entitlements` at build time, for iOS builds and for macOS builds
  with **Create Xcode Project** enabled; a macOS build that produces the .app
  directly has no project to write into and is left alone. Without the
  entitlement every call returns `Failure` carrying
  `HiveErrorCode.FailedPrecondition`, and the build output does not say why —
  the skipped pass is only an Editor log line. Use the Xcode project route
  while developing: `keychain-access-groups` is a restricted entitlement, and
  an ad-hoc or Apple Development signature that carries it without a
  provisioning profile authorizing it is killed at launch
- The Microsoft Visual C++ 2015–2022 Redistributable (x64) on Windows, which
  `core` already requires of every Axyl build

## Usage

```csharp
// Register at bootstrap. Registration takes effect only in Android, iOS,
// macOS and Windows player builds; in the Editor and on other targets
// nothing is registered.
HiveBootstrap.Initialize(config, b => b.AddSecureStorage());

ISecureStorage storage = HiveCore.Resolve<ISecureStorage>();

var saved = await storage.SaveAsync(
    new SecureStorageSaveRequest { Key = "session", Value = sessionJson },
    cancellationToken);

var loaded = await storage.LoadAsync(
    new SecureStorageLoadRequest { Key = "session" },
    cancellationToken);

// Each result is one of
// (Success / AccessDenied / DataCorrupted / Failure / UnknownOutcome).
// A Success from LoadAsync whose Value is null means the key has no entry.
```

`HiveCore.Resolve` throws `RegistrationNotFoundException` where nothing was
registered, so resolve the service only in the supported player builds, or use
`HiveCore.TryResolve`. The native adapters are bundled in this package
(`Runtime/Plugins/Android`, `Runtime/Plugins/iOS`, `Runtime/Plugins/macOS`,
`Runtime/Plugins/Windows`).

`AccessDenied` does not mean the stored data is gone, so clearing the store to
recover from it would destroy data that is still valid. `DataCorrupted` means
the data can no longer be read. From `LoadAsync`, delete only that key with
`DeleteAsync` and acquire the value again, since other entries may still be
valid. From `SaveAsync` or `DeleteAsync`, the store itself is damaged: call
`ClearAsync` and acquire the values again.

The store is scoped by the app id from `CoreConfig`, so changing the app id
usually makes earlier data unreadable, and `ClearAsync` removes only this
SDK's entries.
