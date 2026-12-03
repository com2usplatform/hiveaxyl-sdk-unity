# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [2.0.0] - 2026-12-03

### Added

- `AlreadyConnected` and `AlreadyAcknowledged` implement the new `IAlreadyConnectedOutcome` and `IAlreadyAcknowledgedOutcome` markers, declared in the add-on's namespace, so these outcomes are handled like every other domain outcome. The types themselves are unchanged.

### Changed

- `StartConnectionAsync`, `EndConnectionAsync`, `QueryProductDetailsAsync`, `QueryPurchasesAsync`, `AcknowledgePurchaseAsync` and `ConsumeAsync` now take one request before the cancellation token, such as `ConsumeAsync(new ConsumeRequest { PurchaseToken = token })`. Calls to these methods, and classes that implement the interface themselves such as test doubles, have to change.
- `PreorderDetails.PreorderPresaleEndTimeUnixMillis` and `PreorderReleaseTimeUnixMillis` (Unix milliseconds) are now `DateTimeOffset PreorderPresaleEndTime` and `PreorderReleaseTime`.
- `RentalDetails.RentalExpirationPeriod` and `LaunchBillingFlowProductParams.OfferToken` are now `string?`. `RentalExpirationPeriod` is `null` when Play Billing returns none, and a `null` `OfferToken` launches a single-offer product; an empty `OfferToken` now fails the purchase with `Internal`.

### Removed

- The public constructor of `GooglePlayBillingPlugin` and the generated `GooglePlayBillingService` class with its `Register()`. The add-on is now registered only by `AddPlayBilling()`, which skips the Unity Editor and platforms the add-on does not support.
- `IGooglePlayBillingServiceBridge` is no longer public. Call the add-on through `IGooglePlayBillingPlugin`.

## [1.0.0] - 2026-09-29

### Added

- Google Play Billing on Android over Billing Library 9 (`com.android.billingclient:billing:9.0.0`): `IGooglePlayBillingPlugin` covers the raw connection lifecycle, product query (with v9 partial-failure results), the purchase flow (the current Activity is injected automatically), query purchases (restore), separate acknowledge / consume, and the `PurchasesUpdated` / `BillingServiceDisconnected` events. Raw `GoogleProductDetails` / `GooglePurchase` / `BillingResult` are exposed verbatim, without normalization.
- Ergonomic field types: `GooglePurchase.PurchaseTime` is a `DateTimeOffset`, and the offer / pricing-phase `PriceAmount` fields are `decimal` with Billing's micros precision preserved.
- Registered with `b.AddPlayBilling()`; available on Android player builds only.
