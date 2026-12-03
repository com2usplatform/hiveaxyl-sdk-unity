// Copyright (c) Com2uS Platform Corp. All rights reserved.

#nullable enable

namespace Hive.Axyl.Auth.Addon.WebAuth
{
    public partial interface IExternalUserAgent
    {
        /// <summary>
        /// Cancels the in-flight session. The pending <see cref="OpenAsync"/> resolves to
        /// <c>ExternalUserAgentServiceOpenResult.Failure</c> with
        /// <see cref="Hive.Axyl.Core.HiveErrorCode.Cancelled"/>. This is programmatic cancellation,
        /// not the <c>UserCanceled</c> outcome. No-op when no session is active.
        /// </summary>
        void CancelCurrentSession();
    }
}
