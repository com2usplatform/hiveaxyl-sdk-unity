# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [2.0.0] - 2026-12-03

### Changed

- `IAPNSPlugin` methods now take one request before the cancellation token, like every other add-on method (for example `SetBadgeCountAsync(new APNSServiceSetBadgeCountRequest { Count = 0 })`). A method with no input takes an empty request. Calls to these methods, and classes that implement the interface themselves such as test doubles, have to change.
- `APNSServiceGetColdStartNotificationResponse.Notification` is now `null` when there is no launch notification to return, instead of an instance with every field empty. Reading its properties without a null check now throws `NullReferenceException`.
- The native plugins are now `HiveAxylPushAddonAPNS.xcframework` (iOS) and `HiveAxylPushAddonAPNS.bundle` (macOS) instead of `HiveAxylPushAddonApns.xcframework` and `HiveAxylPushAddonApns.bundle`. Build scripts and project settings that refer to the old names have to change.
- `ApnsNotification.Badge` is now `int?`, and `Sound` and `TargetContentIdentifier` are now `string?`. Each is `null` when the notification does not set it, instead of `0` or an empty string. `ApnsNotificationMapper.map(content:)`, which the app uses to build the notification it passes for `NotificationPresented` and `NotificationOpened`, now fills `Sound` with the payload's sound name instead of an empty string.

### Removed

- The public constructor of `APNSPlugin` and the generated `ApnsService` class with its `Register()`. The add-on is now registered only by `AddAPNS()`, which skips the Unity Editor and platforms the add-on does not support.
- `IApnsServiceBridge` is no longer public. Call the add-on through `IAPNSPlugin`.

### Fixed

- The notification `GetColdStartNotificationAsync` returns now carries the payload's `InterruptionLevel`, `RelevanceScore` and, on iOS, `LaunchImageName`, instead of `Unspecified`, `0` and an empty string. A title, subtitle or body sent with `title-loc-key`, `subtitle-loc-key` or `loc-key` now holds the text from the app's `Localizable.strings`, instead of an empty string.

## [1.0.0] - 2026-09-29

### Added

- APNs on iOS / macOS: `IAPNSPlugin` covers `GetTokenAsync`, `GetProviderEnvironmentAsync`, `RequestAuthorizationAsync`, `GetNotificationSettingsAsync`, `SetBadgeCountAsync`, and `GetColdStartNotificationAsync`, and raises the `NotificationPresented` / `NotificationOpened` / `TokenRefreshed` events. `GetTokenAsync` fails on a simulator or when the `aps-environment` entitlement is missing.
- The `Notify*` methods forward the game's OS notification callbacks, including the launch notification that `GetColdStartNotificationAsync` returns, into the add-on.
- Xcode build post-processor that enables the Push Notifications capability, writes the `aps-environment` entitlement (`development` / `production`), and guarantees `UserNotifications.framework` is linked on iOS.
- Registered with `b.AddAPNS()`; available on iOS / macOS player builds only.
