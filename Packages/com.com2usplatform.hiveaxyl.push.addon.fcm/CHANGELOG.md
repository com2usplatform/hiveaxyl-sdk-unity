# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [2.0.0] - 2026-12-03

### Changed

- `IFCMPlugin` methods now take one request before the cancellation token, like every other add-on method (for example `GetTokenAsync(new GetTokenRequest())`). Calls to these methods, and classes that implement the interface themselves such as test doubles, have to change.
- `FcmRemoteMessage.SentTimeUnixMillis` (Unix milliseconds) is removed. `SentTime` is now a generated `DateTimeOffset?` that is `null` when the message has no sent time, instead of a `DateTimeOffset` that fell back to 1970-01-01. A message whose sent time `DateTimeOffset` cannot hold no longer arrives through `NotificationReceived`, and `GetColdStartMessageAsync` fails with `Internal` for one.
- `GetColdStartMessageResponse.Message` is now `null` when there is no unread notification-tap payload to return, including a repeated query with no newly forwarded intent, and `FcmRemoteMessage.Notification` is `null` for a data-only message and for the cold-start message, instead of an instance with every field empty. Reading a property of either without a null check now throws `NullReferenceException`.
- `FcmRemoteMessage.MessageId`, `From`, `CollapseKey` and the `FcmNotification` strings other than the localization argument lists are now `string?` and `null` when Firebase reports no value, instead of an empty string. Calling a string method on one of them without a null check can now throw `NullReferenceException`.
- The Android dependency folder is now `HiveAxylPushAddonFCMDeps.androidlib` instead of `HiveAxylPushAddonFcmDeps.androidlib`. Build scripts and project settings that refer to the old name have to change.

### Removed

- The public constructor of `FCMPlugin` and the generated `FcmService` class with its `Register()`. The add-on is now registered only by `AddFCM()`, which skips the Unity Editor and platforms the add-on does not support.
- `IFcmServiceBridge` is no longer public. Call the add-on through `IFCMPlugin`.
- `FcmRemoteMessage.TtlSeconds`. `Ttl` holds the same value as a `TimeSpan`.

## [1.0.0] - 2026-09-29

### Added

- Firebase Cloud Messaging on Android: `IFCMPlugin` gets / deletes the FCM token, reads the notification that launched the app (cold-start tap), and raises the incoming-message and token-refresh events. Message `SentTime` / `Ttl` surface as `DateTimeOffset` / `TimeSpan`.
- Zero-Gradle-work Firebase setup: the add-on applies Google's `com.google.gms:google-services` plugin to the generated Android project at build time and copies the game's `Assets/Plugins/Android/google-services.json` into the launcher module. A missing file warns and skips the pass (token calls — `GetTokenAsync` / `DeleteTokenAsync` — then return `FailedPrecondition`, while the cold-start read still works; projects without FCM are unaffected), and a `google-services.json` whose `package_name` differs from the build's application id fails the Gradle build.
- Registered with `b.AddFCM()`; available on Android player builds only.
