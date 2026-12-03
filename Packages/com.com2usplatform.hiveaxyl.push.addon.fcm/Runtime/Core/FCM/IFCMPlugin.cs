// Copyright (c) Com2uS Platform Corp. All rights reserved.

using System;

namespace Hive.Axyl.Push.Addon.FCM
{
    /// <remarks>
    /// Register the Plugin via <c>HiveBootstrap.Initialize(config, b =&gt; b.AddFCM())</c>
    /// and resolve <see cref="IFCMPlugin"/>. On non-Android build targets (and in
    /// the Editor) the Plugin stays unregistered, so <c>HiveCore.Resolve</c> throws
    /// <see cref="Hive.Axyl.Core.RegistrationNotFoundException"/> — resolve it only
    /// on Android or guard with <c>TryResolve</c>.
    /// <para>
    /// Prerequisites: the addon ships the Firebase Messaging client and never
    /// initializes Firebase itself, so the project needs a default Firebase app.
    /// On Unity/Android the game supplies only the configuration file — put the
    /// <c>google-services.json</c> downloaded from the Firebase console at
    /// <c>Assets/Plugins/Android/google-services.json</c> and the addon applies
    /// Google's Services Gradle plugin to the generated Android project, which
    /// emits the resources Firebase reads at startup. Without that file the build
    /// warns and calls fail with a <c>FailedPrecondition</c> error rather than
    /// throwing.</para><para>
    /// Notification taps: the game forwards its Android Activity's
    /// <c>onNewIntent</c> to
    /// <c>com.com2usplatform.hiveaxyl.core.AxylAndroidActivity.notifyNewIntent(intent)</c>.
    /// The addon does not observe that callback. Add the forwarding override to
    /// the project's existing custom Activity, or extend the Unity Activity used
    /// by its application entry point and select the subclass in the main
    /// manifest. Preserve the superclass call and existing Activity behavior.
    /// Call <see cref="GetColdStartMessageAsync"/> after initialization, then
    /// again after each resume once the new intent has been forwarded, for
    /// example from <c>OnApplicationPause(false)</c>. Without forwarding and a
    /// new query, a tap delivered to an existing Activity can be missed.
    /// Only the latest unconsumed intent is kept; a successful query can return
    /// a null <c>Message</c>. <see cref="NotificationReceived"/> reports message
    /// reception, not notification taps. See the package README for the
    /// forwarding override and when to query.
    /// </para>
    /// </remarks>
    public partial interface IFCMPlugin : IDisposable
    {
        /// <summary>
        /// Raised when a remote message is delivered while the app can receive
        /// it (<c>onMessageReceived</c>): any message in the foreground, or a
        /// data message in the background. Background notification messages
        /// shown in the tray do NOT raise this event (FCM SDK behavior). The
        /// raw <see cref="FcmRemoteMessage"/> is passed verbatim. Marshalled to
        /// the engine main thread by the Core dispatcher.
        /// </summary>
        event Action<FcmRemoteMessage> NotificationReceived;

        /// <summary>
        /// Raised when the FCM SDK issues a new registration token
        /// (<c>onNewToken</c>). The game re-registers the token explicitly —
        /// the SDK does not. Marshalled to the engine main thread.
        /// </summary>
        event Action<string> TokenRefreshed;
    }
}
