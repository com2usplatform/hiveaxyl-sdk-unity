// Copyright (c) Com2uS Platform Corp. All rights reserved.

namespace Hive.Axyl.Auth.Addon.GPG
{
    /// <remarks>
    /// Register via <c>HiveBootstrap.Initialize(config, b =&gt; b.AddGooglePlayGames())</c>
    /// and resolve <see cref="IGooglePlayGamesPlugin"/> from the registry.
    /// Off-Android builds leave the Plugin unregistered, so <c>HiveCore.Resolve</c>
    /// throws — guard with <c>TryResolve</c> on non-Android targets.
    /// <para>
    /// Prerequisites: the SDK performs no Play Games project setup. The application
    /// must declare its Play Games App ID (the
    /// <c>com.google.android.gms.games.APP_ID</c> manifest meta-data entry).
    /// <c>PlayGamesSdk.initialize()</c> needs no call site — the Play Games SDK
    /// initializes itself from the <c>PlayGamesInitProvider</c> its own manifest
    /// contributes, so nothing is required of a Unity project; an app that removes
    /// that provider and does not call it gets a <c>FailedPrecondition</c> error
    /// rather than a throw. Server-side access additionally needs the OAuth web
    /// client ID supplied per request.
    /// </para>
    /// </remarks>
    public partial interface IGooglePlayGamesPlugin
    {
        /// <summary>
        /// Programmatically cancels the in-flight SignIn UI session.
        /// A pending <see cref="SignInAsync"/> resolves to
        /// <c>GooglePlayGamesServiceSignInResult.Failure</c> with
        /// <see cref="Hive.Axyl.Core.HiveErrorCode.Cancelled"/> — never a typed
        /// Outcome. <see cref="IsAuthenticatedAsync"/> and
        /// <see cref="RequestServerSideAccessAsync"/> are UI-less short-Task calls
        /// and are not affected. Safe no-op when no SignIn is in flight.
        /// </summary>
        /// <remarks>Thread-safe.</remarks>
        void CancelCurrentSignIn();
    }
}
