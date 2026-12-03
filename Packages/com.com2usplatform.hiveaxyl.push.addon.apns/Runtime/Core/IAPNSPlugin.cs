// Copyright (c) Com2uS Platform Corp. All rights reserved.

using System;

namespace Hive.Axyl.Push.Addon.APNS
{
    /// <remarks>
    /// Prerequisites: installing this addon automatically enables the Push
    /// Notifications capability and writes the APNs environment entitlement into
    /// the generated Xcode project at build time (a Unity Development Build targets
    /// the APNs sandbox, a release build targets production). This covers iOS builds
    /// and macOS builds that create an Xcode project; a direct macOS .app build is
    /// skipped. Enabling Push
    /// Notifications on the App ID and issuing the matching provisioning profile in
    /// the Apple Developer Portal remain the application team's manual steps.
    /// </remarks>
    public partial interface IAPNSPlugin : IDisposable
    {
        /// <summary>
        /// Raised when the app forwards the native <c>willPresent</c> callback
        /// for a remote notification through
        /// <see cref="NotifyWillPresentNotificationAsync"/> while the app is in
        /// the foreground, publishing on the <c>OnNotificationPresented</c>
        /// channel. Whether the notification is actually shown is decided by the
        /// presentation options the app hands back to the OS. The raw
        /// <see cref="ApnsNotification"/> is passed verbatim.
        /// Marshalled to the engine main thread by the Core dispatcher.
        /// </summary>
        event Action<ApnsNotification> NotificationPresented;

        /// <summary>
        /// Raised when the user taps a remote notification or one of its actions
        /// — the native <c>didReceive</c> path, forwarded via
        /// <see cref="NotifyDidReceiveResponseAsync"/>, publishing on the
        /// <c>OnNotificationOpened</c> channel. Carries the raw
        /// <see cref="ApnsNotification"/> together with the action identifier, as
        /// an <see cref="ApnsNotificationOpened"/>.
        /// <para>
        /// Held apart from <see cref="NotificationPresented"/> rather than sharing
        /// one event with a nullable action id: a subscriber could not otherwise
        /// tell a foreground presentation from a tap.
        /// </para>
        /// Marshalled to the engine main thread by the Core dispatcher.
        /// </summary>
        event Action<ApnsNotificationOpened> NotificationOpened;

        /// <summary>
        /// Raised when the device token is (re)issued, i.e. when the app
        /// forwards <see cref="NotifyDidRegisterForRemoteNotificationsAsync"/>
        /// and the native side publishes on the <c>OnTokenRefreshed</c> channel.
        /// Carries the token as a lowercase hex string. The plugin does not
        /// register the token with the server; the game registers it again
        /// through <c>IPushService.UpsertTokenAsync</c>.
        /// Marshalled to the engine main thread.
        /// </summary>
        event Action<string> TokenRefreshed;
    }
}
