# com.com2usplatform.hiveaxyl.push.addon.apns

Apple Push Notification service addon for Hive Axyl SDK.

Exposes the raw APNs device token and the `UNNotification` surface
(foreground presentation, tap, cold-start notification) to the game.
Supported platforms: **iOS 17.0+**, **macOS 15.0+**.

## Requirements

- Push Notifications capability enabled for the App ID in the Apple Developer
  Portal. The addon writes the entitlement (`aps-environment` on iOS,
  `com.apple.developer.aps-environment` on macOS) at build time for iOS builds
  and for macOS builds with **Create Xcode Project** enabled; a macOS build
  that produces the .app directly is not edited, so add the entitlement when
  you sign that build.
- The app's own delegate forwarding the OS callbacks into the addon — see
  [Delegate contract](#delegate-contract). Without it the device token never
  reaches the addon, so `GetTokenAsync` never completes and no notification
  event fires.

## Usage

```csharp
HiveBootstrap.Initialize(config, b => b.AddAPNS());

var apns = HiveCore.Resolve<IAPNSPlugin>();

apns.NotificationPresented += n => { /* shown in the foreground */ };
apns.NotificationOpened    += o => { /* tapped; o.ActionIdentifier names the action */ };
apns.TokenRefreshed        += t => { /* new device token */ };

var token = await apns.GetTokenAsync(new APNSServiceGetTokenRequest(), cancellationToken); // starts registration
```

`HiveCore.Resolve` throws `RegistrationNotFoundException` where nothing was
registered, so resolve the plugin only in iOS or macOS player builds, or use
`HiveCore.TryResolve`. The iOS and macOS native adapters are bundled in this
package (`Runtime/Plugins/iOS`, `Runtime/Plugins/macOS`).

Event callbacks are marshalled back to the engine main thread, so Unity API
calls inside them are safe.

## Delegate contract

The addon installs **no** app delegate and no notification-center delegate,
and hooks nothing at launch. The app owns its `UIApplicationDelegate` /
`UNUserNotificationCenterDelegate` and calls the addon's `Notify*` methods
from them:

| OS callback | Call | Carries |
| --- | --- | --- |
| `application(_:didRegisterForRemoteNotificationsWithDeviceToken:)` | `NotifyDidRegisterForRemoteNotificationsAsync` | the raw token bytes — resolves a pending `GetTokenAsync`, raises `TokenRefreshed` |
| `application(_:didFailToRegisterForRemoteNotificationsWithError:)` | `NotifyDidFailToRegisterAsync` | the error description — fails a pending `GetTokenAsync` with `UNAVAILABLE` |
| `userNotificationCenter(_:willPresent:withCompletionHandler:)` | `NotifyWillPresentNotificationAsync` | the notification content as `ApnsNotification` — raises `NotificationPresented` |
| `userNotificationCenter(_:didReceive:withCompletionHandler:)` | `NotifyDidReceiveResponseAsync` | the content plus the raw `actionIdentifier` — raises `NotificationOpened` |
| the launch, once, at startup | `NotifyColdStartNotificationAsync` | the launching notification's `userInfo` as a JSON object string — seeds the single-use buffer `GetColdStartNotificationAsync` returns; an empty string is a no-op |

Two things stay with the app, by design:

- **Presentation.** `NotifyWillPresentNotificationAsync` only raises the
  event; the options it returns are always empty. The app answers the OS
  completion handler with the `UNNotificationPresentationOptions` it wants.
- **Cold start capture.** The addon captures nothing. On iOS the launch tap is
  in `launchOptions[.remoteNotification]`, except in an app that uses scenes,
  as Unity players do from 2022.3.72f1, 6000.0.68f1 and 6000.3.8f1 on: there
  the launch options are empty and the tap comes in the first
  `scene(_:willConnectTo:options:)` as `connectionOptions.notificationResponse`.
  On macOS the launch key only marks that a notification launched the app, and
  the payload comes from the launch tap's `didReceive` on a delegate installed
  before launch completes. Reading it is the app's launch-time code.

**Sharing the delegates with other SDKs.** A process has one notification-center
delegate. Whatever installs it last owns it, so the app's delegate must keep
the one it replaces and forward what it does not handle — and expect other
code (Unity Mobile Notifications on every permission request, for one) to
replace it again without keeping the app's. Only remote notifications
(`UNPushNotificationTrigger`) belong to this addon; a local one forwarded here
surfaces as a remote event.

A ready-made forwarder that does all of the above — managed and native source,
the macOS bundle build, re-installation after a permission prompt, coexistence
with the Apple local-notification addon — ships as the `Push.Apns` Recipe:
<https://github.com/com2usplatform/hiveaxyl-sdk-example-unity/tree/main/Assets/Recipes/Push.Apns>.
