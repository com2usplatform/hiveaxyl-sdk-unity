# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [2.0.0] - 2026-12-03

### Added

- Every domain outcome now implements a marker interface — 7 marker interfaces, `IVerifyErrorOutcome`, `IVerifyDuplicatedOutcome`, … — declared once in the package namespace and implemented by the outcome's nested type on every method that returns it, so one `is` check covers all of them. Existing types are unchanged.
- Show the validation conditions the server API declares for a field in its generated doc comment and in the API reference, as a fixed phrase followed by the original keyword, such as `at least 1 (minimum: 1)`.

### Changed

- `ProviderId` and `OrderRequestOs` fields now use `ProviderIdValue` and `OrderRequestOsValue`, which keep a string this SDK version does not define as the new `Unrecognized` member with its original text and send it back unchanged. Assigning a member and comparing with `==` still compile, but a `switch` on the field or passing it where the enum type is expected no longer compiles. A request holding one of them with no value, such as a required one left unset or any one set to `Unspecified`, now fails with `InvalidArgument` before it is sent.
- The 18 per-type `*ProviderId` enums (`PurchaseRequestProviderId`, `ProductAppleProviderId`, …) are now one `ProviderId`. Its values are unchanged, but code that names an old enum type no longer compiles.

### Removed

- `ItemResultAsync` with `ItemResultBody`, `ItemResultAsset`, `PaymentsItemResultResult` and the `InvalidQuantity` / `InvalidStatus` outcomes. Item-result reporting is now a server-to-server call, so the game no longer makes it. Code that calls `ItemResultAsync` no longer compiles.

### Fixed

- Include property descriptions that were missing from the doc comments of some generated fields and from the API reference.

## [1.0.0] - 2026-09-29

### Added

- Payments capability client (`IPaymentsService`) covering the PG / Apple / Google / Steam purchase flow: payment page URL creation, pre-purchase, post / finalize / restore purchase, and subscriptions. Receipt verification is a server-to-server call, so it is not part of this client. Payments runs on its own commerce hosts. Registered with `b.AddPayments()`, which binds it to `https://commerce-api.hiveaxyl.com`; `b.AddPayments(sandbox: true)` sends it to `https://sandbox-commerce-api.hiveaxyl.com` without moving any other capability — payments is the only capability with a sandbox host, so it is the only one with the `sandbox:` overload, and `b.AddPayments(baseUrl)` takes an explicit host.
- Which request fields you must fill: `Price` and `Currency` are optional on `PurchaseRequest`
  (`decimal?` / `string?`) — neither is ever what the server records, so they only serve its
  amount comparison, and sending one without the other compares the amount alone. `AccountUuid` is
  optional and nullable on every request that carries it, so an unset one is left off the
  payload rather than sent as an empty string. Set it — derived from `playerId` as the field
  documents — whenever the server should compare the account.
- `ProductOffer` covers one-time and subscription offers alike and carries `BasePlanId` (null for
  a one-time offer). `offerToken` identifies an offer — `offerId` is null on a base offer, so it
  cannot tell the two apart.
- Response properties the server declares always present come through non-nullable: three on
  `PurchaseInitResponseData`, two each on `ProductResponseData` and
  `SubscriptionPrePurchaseResponseData`, and one each on `StoreResponseData`, `StoreProduct`,
  `RestorePurchase`, `SubscriptionPurchaseResponseData` and
  `SubscriptionPurchasePostResponseData`. Reading one needs no null check.
