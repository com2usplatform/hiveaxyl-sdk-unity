// Copyright (c) Com2uS Platform Corp. All rights reserved.

using System;

namespace Hive.Axyl.Auth.Addon.Steam
{
    /// <remarks>
    /// Register via <c>b.AddSteamAuth()</c> during bootstrap, then obtain an instance
    /// with <c>HiveCore.Resolve&lt;ISteamPlugin&gt;()</c>.
    /// <para>
    /// Prerequisites: the SDK never initializes the Steam API. The application must
    /// call <c>SteamAPI.Init()</c> once at startup (with <c>steam_appid.txt</c> in
    /// place when running outside the Steam client during development) and pump
    /// <c>SteamAPI.RunCallbacks()</c> every frame. While the Steam client is not
    /// running, <see cref="GetAuthTicketForWebApiAsync"/> returns a failure with
    /// <see cref="Hive.Axyl.Core.HiveErrorCode.FailedPrecondition"/> instead of
    /// throwing.
    /// </para>
    /// </remarks>
    public partial interface ISteamPlugin : IDisposable
    {
        /// <summary>
        /// Releases the Steam <c>HAuthTicket</c> behind a ticket previously returned by
        /// <see cref="GetAuthTicketForWebApiAsync"/>.
        /// </summary>
        /// <remarks>
        /// <para>
        /// A WebApi ticket must stay alive until the Hive Axyl authentication server validates
        /// it via <c>ISteamUserAuth/AuthenticateUserTicket</c>, which happens during
        /// <c>IAuthService.LoginProviderAsync</c>; cancelling it earlier makes Steam reject it
        /// as invalid. Call this once that call has completed (success or failure)
        /// so the handle is returned to Steam — Steam caps the number of concurrently
        /// outstanding auth tickets, so leaking them can make later requests fail. Tickets not
        /// released this way are cancelled only when the plugin is disposed, which is a
        /// shutdown backstop, not the per-session release path.
        /// </para>
        /// <para>
        /// Idempotent: releasing an unknown or already-released ticket (including any call after
        /// <see cref="System.IDisposable.Dispose"/>) is a no-op. Call on the Unity main thread.
        /// </para>
        /// </remarks>
        /// <param name="request">Request that names the ticket to release.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="request"/> or its <see cref="ReleaseTicketRequest.TicketHex"/> is <c>null</c>.
        /// </exception>
        void ReleaseTicket(ReleaseTicketRequest request);
    }
}
