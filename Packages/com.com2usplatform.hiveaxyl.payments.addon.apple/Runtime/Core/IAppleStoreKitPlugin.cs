// Copyright (c) Com2uS Platform Corp. All rights reserved.

using System;

namespace Hive.Axyl.Payments.Addon.Apple
{
    /// <remarks>
    /// The iOS/macOS native adapter (<c>AppleStoreKitServiceNativeAdapterDefault</c>)
    /// lives in the HiveAxylPaymentsAddonApple Swift package and is bundled with this
    /// addon. <c>AddStoreKit()</c> registers that adapter with the native dispatcher.
    /// In the Editor and on non-Apple targets it registers nothing, so
    /// <c>HiveCore.Resolve</c> throws <c>RegistrationNotFoundException</c>; guard
    /// with <c>TryResolve</c>.
    /// </remarks>
    public partial interface IAppleStoreKitPlugin : IDisposable
    {
        /// <summary>
        /// Raised for each transaction delivered on StoreKit's
        /// <c>Transaction.updates</c> stream while the observer is running (start it
        /// via <see cref="StartTransactionObserverAsync"/>, stop via
        /// <see cref="StopTransactionObserverAsync"/>). Dispatched on the engine main
        /// thread. The app inspects each transaction's verification status. For a
        /// transaction to deliver, the app server verifies the receipt and grants the
        /// product, and then the app finishes the transaction with
        /// <see cref="FinishTransactionAsync"/>.
        /// </summary>
        event Action<AppleTransaction> TransactionUpdated;
    }
}
