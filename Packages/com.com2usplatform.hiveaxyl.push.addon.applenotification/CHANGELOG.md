# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [2.0.0] - 2026-12-03

### Changed

- `ILocalNotificationApplePlugin` methods now take one request before the cancellation token, like every other add-on method (for example `SetBadgeCountAsync(new SetBadgeCountRequest { Count = 0 })`). A method with no input takes an empty request, and `ScheduleTimeIntervalAsync` takes its interval as the request's `Interval`, still a `TimeSpan`. Calls to these methods, and classes that implement the interface themselves such as test doubles, have to change.
- `UNNotificationRequestSummary.NextTriggerAtUnixMillis` and `DeliveredNotificationSummary.DeliveredAtUnixMillis` (Unix milliseconds) are now `DateTimeOffset? NextTriggerAt` and `DateTimeOffset DeliveredAt`. `NextTriggerAt` is `null` when the trigger has no next date, instead of `0`. While a pending notification's next date is past year 9999, `ListPendingAsync` fails with `Internal`.
- `NotificationContent.Badge` is now `int?`, and `NotificationContent.Sound`, `NotificationAttachment.TypeHint` and `DateComponents.TimeZoneIdentifier` are now `string?`. A field left `null` is not passed to the OS: the badge stays as it is, no sound plays, the OS infers the attachment type and the trigger uses the current time zone. `Badge = 0` now clears the badge when the notification is delivered, instead of leaving it unchanged, and an empty `Sound` or `TypeHint` is passed to the OS as a value.

### Removed

- The public constructor of `LocalNotificationApplePlugin` and the generated `LocalNotificationAppleService` class with its `Register()`. The add-on is now registered only by `AddAppleNotification()`, which skips the Unity Editor and platforms the add-on does not support.
- `ILocalNotificationAppleServiceBridge` is no longer public. Call the add-on through `ILocalNotificationApplePlugin`.
- `ScheduleTimeIntervalRequest.IntervalMillis`, replaced by `Interval`, a `TimeSpan`.

## [1.0.0] - 2026-09-29

### Added

- Local notifications on macOS: `ILocalNotificationApplePlugin` covers `RequestPermissionAsync`, `RegisterCategoryAsync`, the trigger-specific `ScheduleTimeIntervalAsync` / `ScheduleCalendarAsync`, `CancelPendingAsync` / `CancelDeliveredAsync`, `ListPendingAsync` / `ListDeliveredAsync`, and `SetBadgeCountAsync`, and raises the `NotificationPresented` / `NotificationOpened` events — `NotificationOpened` pairs the notification with the action identifier the user tapped.
- The `Notify*` methods let a game that owns its notification delegate forward the OS callbacks into the add-on's events.
- Registered with `b.AddAppleNotification()`; available on macOS player builds only. iOS local notifications are the Unity Mobile Notifications package's.
