// Copyright (c) Com2uS Platform Corp. All rights reserved.

namespace Hive.Axyl.Auth.Addon.CredentialManager
{
    /// <remarks>
    /// Register via <c>HiveBootstrap.Initialize(config, b =&gt; b.AddCredentialManager())</c>
    /// and resolve <see cref="IAndroidCredentialManagerPlugin"/> from the registry.
    /// Off-Android builds (and the Editor) leave the Plugin unregistered, so
    /// <c>HiveCore.Resolve</c> throws — guard with <c>TryResolve</c> on non-Android
    /// targets.
    /// </remarks>
    public partial interface IAndroidCredentialManagerPlugin
    {
        /// <summary>
        /// Cancels the in-flight session, if any. A pending
        /// <see cref="LoginAsync"/> resolves to
        /// <c>AndroidCredentialManagerServiceLoginResult.Failure</c> with
        /// <see cref="Hive.Axyl.Core.HiveErrorCode.Cancelled"/> — never a typed
        /// Outcome. Safe no-op when no session is active.
        /// </summary>
        void CancelCurrentSession();
    }
}
