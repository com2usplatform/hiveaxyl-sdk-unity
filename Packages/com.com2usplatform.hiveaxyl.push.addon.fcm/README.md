# com.com2usplatform.hiveaxyl.push.addon.fcm

Firebase Cloud Messaging addon for Hive Axyl SDK on Android. Exposes device
tokens, received messages, and the payload of notifications tapped to open or
resume the app. The game owns notification permission, server registration,
and the Android Activity's notification-tap forwarding.

## Requirements

- Place the game's Firebase configuration at
  `Assets/Plugins/Android/google-services.json`. Its Android package name must
  match the application's ID. The addon applies the Google Services Gradle
  plugin; the game does not need the Firebase Unity SDK.
- Register the addon with
  `HiveBootstrap.Initialize(config, b => b.AddFCM())`. Resolve `IFCMPlugin` only
  in an Android player, or use `HiveCore.TryResolve`; it is not registered in
  the Editor or on other build targets.
- The game checks or requests `android.permission.POST_NOTIFICATIONS` on
  Android 13 and later when it wants to display notifications. The addon does
  not request permission or register the device token with the server.
- Forward `onNewIntent` and query again after resume as described below.
  Without both steps, a notification can open the game while its tap payload
  never reaches game code.

## Notification-tap contract

| Entry path | Game action | How the game receives it |
| --- | --- | --- |
| Notification starts a new process | Initialize the SDK, then query | `GetColdStartMessageAsync` reads the bound Activity's launch intent once |
| Notification reaches an existing Activity through `onNewIntent` | Forward the intent with `AxylAndroidActivity.notifyNewIntent(intent)`, then query after resume | `GetColdStartMessageAsync` consumes the forwarded intent once |
| A message reaches `FirebaseMessagingService.onMessageReceived` | Subscribe to `NotificationReceived` | Message-reception event, not a notification-tap event |

The addon does not override the game's Activity or observe `onNewIntent`.
`HiveBootstrap` binds the current Activity, but that does not forward new
intents. Updating the Activity with `setIntent(intent)` is not a substitute
for `notifyNewIntent(intent)`.

`GetColdStartMessageAsync` also handles warm taps despite its name. A tap does
not raise `NotificationReceived`. In the background, Firebase's displayed
notification messages normally reach the game through the launcher intent
instead of `onMessageReceived`; see [Firebase's reception
guide](https://firebase.google.com/docs/cloud-messaging/android/receive-messages).

Only the latest forwarded, unread intent is kept: if A and B arrive before a
query, B replaces A. Consuming any forwarded intent also retires the launch
intent, so updating `Activity.intent` cannot deliver the same tap twice.
A non-FCM intent can replace a pending FCM intent and returns no message.
The addon does not maintain a queue of all taps.

A successful query can have `Data.Message == null`: a normal launch, an
intent unrelated to FCM, or a repeated query with no newly forwarded intent.
Another forwarded tap can be read in the same process. Use `message.Data`
for the game's routing data; `message.Notification` can be null, including
for notification-tap payloads.

## Unity Activity forwarding example

Check the selected **Application Entry Point** in Android Player Settings and
the exported manifest's launcher Activity. Use the matching superclass:

| Entry point | Superclass |
| --- | --- |
| GameActivity | `com.unity3d.player.UnityPlayerGameActivity` |
| Activity | `com.unity3d.player.UnityPlayerActivity` |

In the game's launcher Activity subclass, import `android.content.Intent` and
`com.com2usplatform.hiveaxyl.core.AxylAndroidActivity`, then add:

```java
@Override
public void onNewIntent(Intent intent) {
    super.onNewIntent(intent);
    AxylAndroidActivity.notifyNewIntent(intent);
}
```

Enable **Custom Main Manifest** in Android Publishing Settings. In Unity's
generated main manifest, change the launcher Activity's `android:name` to the
subclass's fully qualified name, for example `com.example.game.FcmUnityActivity`.
Keep its other attributes, intent filters, theme, launch mode, `configChanges`
and metadata, including GameActivity's native-library metadata. Do not replace
the generated manifest with a minimal manifest. If both entry points are
enabled, provide a matching subclass for each exported launcher Activity.

If another SDK or the game already provides a custom Activity, add the
forwarding call there and preserve its existing superclass and processing.
Do not add a second competing launcher Activity. `onNewIntent` applies when
Android reuses an Activity; a configuration that recreates the Activity takes
the `onCreate` path instead and requires separate integration verification.
See [Unity's custom Activity
guide](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/android/developing/application-entries/activity/unity-player-activity/custom-activity).

## Query timing

Call `GetColdStartMessageAsync` after `HiveBootstrap.Initialize` completes,
then again after resume once Android has forwarded the new intent. Unity's
startup pause callback can run before initialization, so perform the initial
query explicitly. Keep all calls that drain the buffer in one application
flow. Forwarding only stores the intent; it does not query or raise a tap event.

## Integration verification

Use an Android build with the game's Firebase configuration and a
notification-plus-data message. Test both entry points documented above and
repeat the warm-tap case in a release build with minification enabled.

| Scenario | Expected query result |
| --- | --- |
| Normal launch | Success with a null `Message` |
| Tap starts a new process | The payload once, then null |
| Tap resumes the existing Activity | The forwarded payload once, then null |
| Another warm tap after the launch payload was consumed | The new payload once |
| A then B forwarded before a query | Only B |
| Non-FCM intent forwarded | Null; no old launch payload replay |

Compare the warm-tap behavior with and without the forwarding override.
Opening the app alone does not prove the payload reached game code. Verify
the game's handling without logging tokens or notification contents.
