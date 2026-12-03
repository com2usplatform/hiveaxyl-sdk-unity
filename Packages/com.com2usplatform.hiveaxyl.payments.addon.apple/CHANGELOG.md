# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [2.0.0] - 2026-12-03

### Added

- `Pending`, `AlreadyStarted` and `TransactionNotFound` implement the new `IPendingOutcome`, `IAlreadyStartedOutcome` and `ITransactionNotFoundOutcome` markers, declared in the add-on's namespace, so these outcomes are handled like every other domain outcome. The types themselves are unchanged.

### Removed

- The public constructor of `AppleStoreKitPlugin` and the generated `AppleStoreKitService` class with its `Register()`. The add-on is now registered only by `AddStoreKit()`, which skips the Unity Editor and platforms the add-on does not support.
- `IAppleStoreKitServiceBridge` is no longer public. Call the add-on through `IAppleStoreKitPlugin`.

## [1.0.0] - 2026-09-29

### Added

- StoreKit 2 on iOS / macOS: `IAppleStoreKitPlugin` covers `GetProductsAsync`, `PurchaseAsync`, `StartTransactionObserverAsync` / `StopTransactionObserverAsync` with the `TransactionUpdated` event, `GetCurrentEntitlementsAsync`, `GetAllTransactionsAsync`, `GetUnfinishedTransactionsAsync`, `FinishTransactionAsync`, `SyncAsync`, and `GetStorefrontAsync`. User cancellation surfaces as the typed `UserCanceled` outcome (implementing the cross-add-on `IUserCanceledOutcome` marker), alongside the `Pending`, `AlreadyStarted`, and `TransactionNotFound` outcomes.
- Raw StoreKit 2 data preserved without flattening: `AppleProduct` / `SubscriptionInfo` / `Offer` and the full `AppleTransaction` — including `JwsRepresentation` and the verification status — so the backend can verify transactions from the original signed payloads.
- Registered with `b.AddStoreKit()`; available on iOS / macOS player builds only.
