// Copyright (c) Com2uS Platform Corp. All rights reserved.

using System;

namespace Hive.Axyl.Push.Addon.AppleNotification
{
    /// <remarks>
    /// Disposable because the implementation holds two native event
    /// subscriptions for <see cref="NotificationPresented"/> /
    /// <see cref="NotificationOpened"/>. A caller holding only the interface can
    /// release them without a cast.
    /// </remarks>
    public partial interface ILocalNotificationApplePlugin : IDisposable
    {
        /// <summary>
        /// Raised when the app forwards the <c>willPresent</c> callback for a
        /// local notification through
        /// <see cref="NotifyWillPresentNotificationAsync"/> while the app is in
        /// the foreground, publishing on the <c>OnNotificationPresented</c>
        /// channel. Whether the notification is actually shown is decided by the
        /// presentation options the app hands back to the OS. The raw
        /// <see cref="NotificationPayload"/> is passed verbatim.
        /// Marshalled to the engine main thread by the Core dispatcher.
        /// </summary>
        event Action<NotificationPayload> NotificationPresented;

        /// <summary>
        /// Raised when the user taps a local notification or one of its actions
        /// — the <c>didReceive</c> path, forwarded via
        /// <see cref="NotifyDidReceiveResponseAsync"/>, publishing on the
        /// <c>OnNotificationOpened</c> channel. Carries the raw
        /// <see cref="NotificationPayload"/> together with the action identifier,
        /// as a <see cref="LocalNotificationOpened"/>.
        /// <para>
        /// The game already holds the payload — it is the caller of the
        /// <c>Notify*</c> method that raises this. The event exists for the code
        /// that does not own the delegate. Same pair of events as the APNs addon.
        /// </para>
        /// Marshalled to the engine main thread by the Core dispatcher.
        /// </summary>
        event Action<LocalNotificationOpened> NotificationOpened;
    }
}
