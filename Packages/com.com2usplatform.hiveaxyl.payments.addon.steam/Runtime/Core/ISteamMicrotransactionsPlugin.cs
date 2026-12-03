// Copyright (c) Com2uS Platform Corp. All rights reserved.

#nullable enable

using System;

namespace Hive.Axyl.Payments.Addon.Steam
{
    /// <remarks>
    /// <para>
    /// Prerequisites: the SDK never initializes the Steam API. The application must
    /// call <c>SteamAPI.Init()</c> once at startup and pump
    /// <c>SteamAPI.RunCallbacks()</c> every frame so authorization callbacks are
    /// delivered. While the Steam client is not running,
    /// <see cref="StartCallbackListenerAsync"/> returns a failure with
    /// <see cref="Hive.Axyl.Core.HiveErrorCode.FailedPrecondition"/> instead of
    /// throwing.
    /// </para>
    /// <para>
    /// After the plugin has been disposed, <see cref="StartCallbackListenerAsync"/>
    /// and <see cref="StopCallbackListenerAsync"/> throw
    /// <see cref="ObjectDisposedException"/>.
    /// </para>
    /// </remarks>
    public partial interface ISteamMicrotransactionsPlugin : IDisposable
    {
        /// <summary>
        /// Raised when Steamworks delivers a <c>MicroTxnAuthorizationResponse_t</c>
        /// callback after the user approves or cancels a purchase in the Steam Overlay.
        /// Fires only while a listener is registered via
        /// <see cref="StartCallbackListenerAsync"/>. Delivered on the engine main thread.
        /// </summary>
        event Action<SteamMicroTxnResponse> MicroTxnAuthorizationResponse;
    }
}
