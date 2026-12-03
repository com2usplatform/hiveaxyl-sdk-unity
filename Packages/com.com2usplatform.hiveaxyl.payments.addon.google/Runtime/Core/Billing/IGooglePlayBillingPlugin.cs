// Copyright (c) Com2uS Platform Corp. All rights reserved.

#nullable enable

using System;

namespace Hive.Axyl.Payments.Addon.Google
{
    public partial interface IGooglePlayBillingPlugin : IDisposable
    {
        /// <summary>
        /// Raised for every <c>PurchasesUpdatedListener.onPurchasesUpdated</c>
        /// callback — the result of <see cref="LaunchBillingFlowAsync"/> and any
        /// out-of-band purchase (other device, promo redemption, pending →
        /// approved transition). The raw <see cref="PurchasesUpdatedEventArgs"/>
        /// is passed verbatim; the game inspects the response code and processes
        /// the purchases. Marshalled to the engine main thread by
        /// the Core dispatcher.
        /// </summary>
        event Action<PurchasesUpdatedEventArgs> PurchasesUpdated;

        /// <summary>
        /// Raised when the Billing service disconnects
        /// (<c>onBillingServiceDisconnected</c>). The addon does NOT auto-reconnect
        /// — the game decides whether and when to call
        /// <see cref="StartConnectionAsync"/> again. Marshalled to the
        /// engine main thread.
        /// </summary>
        event Action BillingServiceDisconnected;
    }
}
