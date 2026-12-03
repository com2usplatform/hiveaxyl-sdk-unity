// Copyright (c) Com2uS Platform Corp. All rights reserved.

using System;
using System.Threading;
using System.Threading.Tasks;
using Hive.Axyl.Core;
using Hive.Axyl.Core.Serialization;

namespace Hive.Axyl.Push.Addon.AppleNotification
{
    /// <summary>
    /// macOS implementation of <see cref="ILocalNotificationApplePlugin"/>.
    /// Validates arguments fail-fast at the engine boundary, then
    /// delegates each RPC to the generated
    /// <see cref="ILocalNotificationAppleServiceBridge"/> (which marshals onto
    /// Core's <c>INativeBridge</c> and parses the response envelope). Stateless
    /// and non-orchestrating: it holds no notification state and
    /// installs no delegate. The two game-driven <c>Notify*</c> RPCs additionally
    /// forward the one-way <c>OnNotificationPresented</c> /
    /// <c>OnNotificationOpened</c> native events to the
    /// <see cref="NotificationPresented"/> / <see cref="NotificationOpened"/> C#
    /// events, matching the APNs sibling.
    /// <para>
    /// <c>AddAppleNotification()</c> registers the native
    /// <c>LocalNotificationAppleService</c> plugin with Core's dispatcher. In the
    /// Editor and on targets other than macOS the Plugin stays unregistered, so
    /// <c>HiveCore.Resolve</c> throws
    /// <see cref="RegistrationNotFoundException"/>.
    /// </para>
    /// <para>
    /// The plugin takes its <see cref="INativeBridge"/> by injection — the
    /// generated <c>AddAppleNotification</c> registration resolves it from the
    /// registry and passes it in — and uses it to wire the event subscriptions.
    /// Dispose releases them.
    /// </para>
    /// </summary>
    public sealed class LocalNotificationApplePlugin : ILocalNotificationApplePlugin
    {
        // One-way Native Event Bus channels (Plugin -> game). Must match the
        // channel names LocalNotificationAppleEventName publishes; the prefix is
        // the proto service name (LocalNotificationAppleService).
        private const string k_EventNotificationPresented =
            "LocalNotificationAppleService.OnNotificationPresented";

        private const string k_EventNotificationOpened =
            "LocalNotificationAppleService.OnNotificationOpened";

        private const string k_NotificationEventKey = "notification";
        private const string k_ActionIdentifierEventKey = "actionIdentifier";

        // Apple's UNTimeIntervalNotificationTrigger requires a repeating
        // interval of at least 60 seconds.
        private static readonly TimeSpan s_minRepeatInterval = TimeSpan.FromSeconds(60);

        private readonly ILocalNotificationAppleServiceBridge m_bridge;
        private readonly INativeBridge m_nativeBridge;

        // Cache the delegate instances so Subscribe/Unsubscribe pair up.
        private readonly Action<string> m_onNotificationPresented;
        private readonly Action<string> m_onNotificationOpened;

        private int m_disposed;

        /// <inheritdoc />
        public event Action<NotificationPayload> NotificationPresented;

        /// <inheritdoc />
        public event Action<LocalNotificationOpened> NotificationOpened;

        /// <summary>
        /// Creates a plugin wired to the given native bridge. Only the generated
        /// <c>AddAppleNotification</c> constructs it.
        /// </summary>
        /// <param name="nativeBridge">The SDK's native bridge.</param>
        internal LocalNotificationApplePlugin(INativeBridge nativeBridge)
            : this(new LocalNotificationAppleServiceBridge(), nativeBridge)
        {
            try
            {
                // Register the native plugin with the dispatcher so bridge calls
                // reach it.
                LocalNotificationAppleService.Register();
            }
            catch (Exception)
            {
                // The base constructor already wired the event subscriptions; if
                // registration throws the caller never receives the instance and
                // can never Dispose(), so release them here before rethrowing
                // (Dispose is idempotent).
                Dispose();
                throw;
            }
        }

        internal LocalNotificationApplePlugin(
            ILocalNotificationAppleServiceBridge bridge, INativeBridge nativeBridge)
        {
            m_bridge = bridge ?? throw new ArgumentNullException(nameof(bridge));
            m_nativeBridge = nativeBridge ?? throw new ArgumentNullException(nameof(nativeBridge));

            m_onNotificationPresented = OnNativeNotificationPresented;
            m_onNotificationOpened = OnNativeNotificationOpened;

            try
            {
                m_nativeBridge.SubscribeEvent(k_EventNotificationPresented, m_onNotificationPresented);
                m_nativeBridge.SubscribeEvent(k_EventNotificationOpened, m_onNotificationOpened);
            }
            catch (Exception)
            {
                // A subscription threw (e.g. a disposed bridge). The caller never
                // receives the instance, so it can never Dispose() — roll the
                // subscriptions back so a failed construction leaves no dangling
                // subscriber. Unsubscribe is a no-op for an unsubscribed channel.
                m_nativeBridge.UnsubscribeEvent(k_EventNotificationPresented, m_onNotificationPresented);
                m_nativeBridge.UnsubscribeEvent(k_EventNotificationOpened, m_onNotificationOpened);
                throw;
            }
        }

        /// <inheritdoc />
        public Task<LocalNotificationAppleServiceRequestPermissionResult> RequestPermissionAsync(
            RequestPermissionRequest request,
            CancellationToken ct = default)
        {
            Required(request);
            if (request.Options == null)
            {
                throw new ArgumentNullException(nameof(request), "request.Options must not be null.");
            }

            return m_bridge.RequestPermissionAsync(request, Context(ct));
        }

        /// <inheritdoc />
        public Task<LocalNotificationAppleServiceSetBadgeCountResult> SetBadgeCountAsync(
            SetBadgeCountRequest request,
            CancellationToken ct = default)
            => m_bridge.SetBadgeCountAsync(Required(request), Context(ct));

        /// <inheritdoc />
        public Task<LocalNotificationAppleServiceRegisterCategoryResult> RegisterCategoryAsync(
            RegisterCategoryRequest request,
            CancellationToken ct = default)
        {
            Required(request);
            if (request.Categories == null)
            {
                throw new ArgumentNullException(nameof(request), "request.Categories must not be null.");
            }

            foreach (CategorySpec category in request.Categories)
            {
                if (category == null)
                {
                    throw new ArgumentException("request.Categories must not contain null entries.", nameof(request));
                }

                if (string.IsNullOrEmpty(category.Identifier))
                {
                    throw new ArgumentException("Each category identifier must not be empty.", nameof(request));
                }
            }

            return m_bridge.RegisterCategoryAsync(request, Context(ct));
        }

        /// <inheritdoc />
        public Task<LocalNotificationAppleServiceScheduleTimeIntervalResult> ScheduleTimeIntervalAsync(
            ScheduleTimeIntervalRequest request,
            CancellationToken ct = default)
        {
            Required(request);
            RequireNotificationId(request.NotificationId, nameof(request));

            if (request.Content == null)
            {
                throw new ArgumentNullException(nameof(request), "request.Content must not be null.");
            }

            if (request.Interval <= TimeSpan.Zero)
            {
                throw new ArgumentException("request.Interval must be greater than zero.", nameof(request));
            }

            if (request.Repeats && request.Interval < s_minRepeatInterval)
            {
                throw new ArgumentException(
                    "A repeating time-interval trigger requires request.Interval of at least 60 seconds (Apple constraint).",
                    nameof(request));
            }

            return m_bridge.ScheduleTimeIntervalAsync(request, Context(ct));
        }

        /// <inheritdoc />
        public Task<LocalNotificationAppleServiceScheduleCalendarResult> ScheduleCalendarAsync(
            ScheduleCalendarRequest request,
            CancellationToken ct = default)
        {
            Required(request);
            RequireNotificationId(request.NotificationId, nameof(request));

            if (request.Content == null)
            {
                throw new ArgumentNullException(nameof(request), "request.Content must not be null.");
            }

            if (request.DateComponents == null)
            {
                throw new ArgumentNullException(nameof(request), "request.DateComponents must not be null.");
            }

            // The dateComponents are forwarded raw — the plugin does not
            // pre-screen or reinterpret them. A repeating trigger with an absolute
            // year cannot recur and macOS then refires it endlessly —
            // an OS implementation defect, not an SDK constraint — so the game omits
            // the year for a periodic schedule (weekday+hour+minute for weekly, etc.);
            // the SDK does not force that choice.
            return m_bridge.ScheduleCalendarAsync(request, Context(ct));
        }

        /// <inheritdoc />
        public Task<LocalNotificationAppleServiceCancelPendingResult> CancelPendingAsync(
            CancelPendingRequest request,
            CancellationToken ct = default)
        {
            Required(request);
            if (request.NotificationId == null)
            {
                throw new ArgumentNullException(nameof(request), "request.NotificationId must not be null.");
            }

            return m_bridge.CancelPendingAsync(request, Context(ct));
        }

        /// <inheritdoc />
        public Task<LocalNotificationAppleServiceCancelDeliveredResult> CancelDeliveredAsync(
            CancelDeliveredRequest request,
            CancellationToken ct = default)
        {
            Required(request);
            if (request.NotificationId == null)
            {
                throw new ArgumentNullException(nameof(request), "request.NotificationId must not be null.");
            }

            return m_bridge.CancelDeliveredAsync(request, Context(ct));
        }

        /// <inheritdoc />
        public Task<LocalNotificationAppleServiceListPendingResult> ListPendingAsync(
            ListPendingRequest request, CancellationToken ct = default)
            => m_bridge.ListPendingAsync(Required(request), Context(ct));

        /// <inheritdoc />
        public Task<LocalNotificationAppleServiceListDeliveredResult> ListDeliveredAsync(
            ListDeliveredRequest request, CancellationToken ct = default)
            => m_bridge.ListDeliveredAsync(Required(request), Context(ct));

        /// <inheritdoc />
        public Task<LocalNotificationAppleServiceNotifyWillPresentNotificationResult> NotifyWillPresentNotificationAsync(
            NotifyWillPresentNotificationRequest request,
            CancellationToken ct = default)
        {
            Required(request);
            if (request.Notification == null)
            {
                throw new ArgumentNullException(nameof(request), "request.Notification must not be null.");
            }

            return m_bridge.NotifyWillPresentNotificationAsync(request, Context(ct));
        }

        /// <inheritdoc />
        public Task<LocalNotificationAppleServiceNotifyDidReceiveResponseResult> NotifyDidReceiveResponseAsync(
            NotifyDidReceiveResponseRequest request,
            CancellationToken ct = default)
        {
            Required(request);
            if (request.Notification == null)
            {
                throw new ArgumentNullException(nameof(request), "request.Notification must not be null.");
            }

            if (request.ActionIdentifier == null)
            {
                throw new ArgumentNullException(nameof(request), "request.ActionIdentifier must not be null.");
            }

            return m_bridge.NotifyDidReceiveResponseAsync(request, Context(ct));
        }

        // Empty notificationId would violate the Apple request contract; reject
        // it at the boundary. A null id is a programming
        // error surfaced as ArgumentNullException.
        private static void RequireNotificationId(string notificationId, string paramName)
        {
            if (notificationId == null)
            {
                throw new ArgumentNullException(paramName, "request.NotificationId must not be null.");
            }

            if (notificationId.Length == 0)
            {
                throw new ArgumentException("request.NotificationId must not be empty.", paramName);
            }
        }

        private static T Required<T>(T request) where T : class
            => request ?? throw new ArgumentNullException(nameof(request));

        private static BridgeCallContext Context(CancellationToken ct)
            => new BridgeCallContext { Token = ct };

        private void OnNativeNotificationPresented(string json)
        {
            var handler = NotificationPresented;
            if (handler == null)
            {
                return;
            }

            NotificationPayload? payload = ParseNotificationEvent(json);
            if (payload != null)
            {
                handler(payload);
            }
        }

        private void OnNativeNotificationOpened(string json)
        {
            var handler = NotificationOpened;
            if (handler == null)
            {
                return;
            }

            LocalNotificationOpened? opened = ParseNotificationOpenedEvent(json);
            if (opened != null)
            {
                handler(opened);
            }
        }

        // Parses the raw NotificationPayload from a notification event payload.
        // Returns null on a malformed payload so a parse failure drops the event
        // rather than throwing into the bridge's event-dispatch loop (the payload
        // is produced by our own native serializer, so this is defensive).
        private static NotificationPayload? ParseNotificationEvent(string json)
        {
            try
            {
                return NotificationPayload.FromJsonString(json);
            }
            catch (Exception)
            {
                return null;
            }
        }

        // Splits the {"notification": {…}, "actionIdentifier": "…"} payload of
        // OnNotificationOpened, then decodes the notification with its own generated
        // reader. Returns null when the notification is absent or the payload is
        // malformed — without a notification there is nothing to report.
        //
        // A missing action identifier is NOT a failure: it maps to an empty id and
        // the event still fires, since a tap the SDK cannot label is more useful to
        // a subscriber than no tap at all.
        private static LocalNotificationOpened? ParseNotificationOpenedEvent(string json)
        {
            if (!JsonReadHelpers.TryReadWrappedPayload(
                    json,
                    k_NotificationEventKey,
                    k_ActionIdentifierEventKey,
                    out string notificationJson,
                    out string actionIdentifier))
            {
                return null;
            }

            try
            {
                return new LocalNotificationOpened(NotificationPayload.FromJsonString(notificationJson), actionIdentifier);
            }
            catch (Exception)
            {
                // Defensive: the payload is produced by our own native serializer,
                // so a DTO-level parse failure drops the event rather than throwing
                // into the bridge's event-dispatch loop.
                return null;
            }
        }

        /// <summary>
        /// Releases the native event subscriptions. Idempotent — a second call is
        /// a no-op, so the failed-construction rollback and a normal dispose can
        /// both run.
        /// </summary>
        public void Dispose()
        {
            if (Interlocked.Exchange(ref m_disposed, 1) != 0)
            {
                return;
            }

            m_nativeBridge.UnsubscribeEvent(k_EventNotificationPresented, m_onNotificationPresented);
            m_nativeBridge.UnsubscribeEvent(k_EventNotificationOpened, m_onNotificationOpened);
        }
    }
}
