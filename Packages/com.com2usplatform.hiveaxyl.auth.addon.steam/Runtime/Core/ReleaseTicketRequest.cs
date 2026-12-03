// Copyright (c) Com2uS Platform Corp. All rights reserved.

#nullable enable

using System;

namespace Hive.Axyl.Auth.Addon.Steam
{
    /// <summary>
    /// Request for <see cref="ISteamPlugin.ReleaseTicket"/>.
    /// </summary>
    [Serializable]
    public sealed class ReleaseTicketRequest
    {
        /// <summary>
        /// Hex-encoded ticket to release: the <c>TicketHex</c> of the <c>Success</c>
        /// result of <see cref="ISteamPlugin.GetAuthTicketForWebApiAsync"/>. A <c>null</c>
        /// value is rejected with <see cref="ArgumentNullException"/>. A ticket that was
        /// never issued or is already released is ignored.
        /// </summary>
        public string TicketHex { get; set; } = string.Empty;
    }
}
