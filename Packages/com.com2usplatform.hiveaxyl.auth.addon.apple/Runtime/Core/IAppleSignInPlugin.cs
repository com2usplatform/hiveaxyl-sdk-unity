// Copyright (c) Com2uS Platform Corp. All rights reserved.

namespace Hive.Axyl.Auth.Addon.Apple
{
    /// <remarks>
    /// Prerequisites: installing this addon automatically adds the Sign in with
    /// Apple entitlement to the generated Xcode project at build time, but enabling
    /// the capability on the App ID and issuing the matching provisioning profile
    /// in the Apple Developer Portal remain the application team's manual steps — a
    /// build signed without them is rejected by the system at runtime.
    /// </remarks>
    public partial interface IAppleSignInPlugin
    {
        /// <summary>
        /// Cancels the in-flight session on the engine side. The pending
        /// <see cref="LoginAsync"/> resolves to
        /// <c>AppleSignInServiceLoginResult.Failure</c> with
        /// <see cref="Hive.Axyl.Core.HiveErrorCode.Cancelled"/>. The Apple sign-in
        /// sheet stays on screen: the cancellation does not reach
        /// <c>ASAuthorizationController</c>. No-op when no session is active.
        /// </summary>
        void CancelCurrentSession();
    }
}
