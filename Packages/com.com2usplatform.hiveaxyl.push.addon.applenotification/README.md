# com.com2usplatform.hiveaxyl.push.addon.applenotification

Apple local-notification addon for Hive Axyl SDK.

Schedules, cancels and lists `UNUserNotificationCenter` requests (time-interval
and calendar triggers) and surfaces foreground presentation and taps to the
game. Supported platform: **macOS 15.0+** only — iOS local notifications
belong to Unity's `com.unity.mobile.notifications`.

## Requirements

- The app's own notification-center delegate forwarding the OS callbacks into
  the addon — see [Delegate contract](#delegate-contract). Without it
  `NotificationPresented` / `NotificationOpened` never fire; scheduling still
  works.

## Usage

```csharp
HiveBootstrap.Initialize(config, b => b.AddAppleNotification());

var local = HiveCore.Resolve<ILocalNotificationApplePlugin>();

local.NotificationPresented += p => { /* shown in the foreground */ };
local.NotificationOpened    += o => { /* tapped; o.ActionIdentifier names the action */ };

await local.RequestPermissionAsync(
    new RequestPermissionRequest { Options = new[] { UNLocalAuthorizationOption.Alert } },
    cancellationToken);
await local.ScheduleTimeIntervalAsync(
    new ScheduleTimeIntervalRequest
    {
        NotificationId = "reminder-1",
        Content = content,
        Interval = TimeSpan.FromMinutes(5),
        Repeats = false,
    },
    cancellationToken);
```

`HiveCore.Resolve` throws `RegistrationNotFoundException` where nothing was
registered, so resolve the plugin only in macOS player builds, or use
`HiveCore.TryResolve`. The macOS native adapter is bundled in this package
(`Runtime/Plugins/macOS`).

Event callbacks are marshalled back to the engine main thread, so Unity API
calls inside them are safe.

## Delegate contract

The addon installs **no** notification-center delegate and hooks nothing at
launch. The app owns its `UNUserNotificationCenterDelegate` and calls the
addon's `Notify*` methods from it:

| OS callback | Call | Carries |
| --- | --- | --- |
| `userNotificationCenter(_:willPresent:withCompletionHandler:)` | `NotifyWillPresentNotificationAsync` | the request id and content as `NotificationPayload` — raises `NotificationPresented` |
| `userNotificationCenter(_:didReceive:withCompletionHandler:)` | `NotifyDidReceiveResponseAsync` | the payload plus the raw `actionIdentifier` — raises `NotificationOpened` |

Presentation stays with the app: `NotifyWillPresentNotificationAsync` only
raises the event, the options it returns are always empty, and the addon does
not judge whether it scheduled the notification. The app answers the OS
completion handler with the `UNNotificationPresentationOptions` it wants.

**Sharing the delegate with other SDKs.** A process has one notification-center
delegate, and it receives remote and local notifications alike. Whatever
installs it last owns it, so the app's delegate must keep the one it replaces
and forward what it does not handle. Only notifications without a
`UNPushNotificationTrigger` belong to this addon; a remote one forwarded here
surfaces as a local event. The trigger does not distinguish a notification the
addon scheduled from one the app scheduled itself — an app that needs that
line draws it with `request.identifier`.

A ready-made forwarder that does all of the above — managed and native source,
the macOS bundle build, coexistence with the APNs addon — ships as the
`LocalNotification.Apple` Recipe:
<https://github.com/com2usplatform/hiveaxyl-sdk-example-unity/tree/main/Assets/Recipes/LocalNotification.Apple>.
