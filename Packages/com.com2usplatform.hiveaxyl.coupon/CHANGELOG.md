# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [2.0.0] - 2026-12-03

### Added

- The `CouponResourceNotFound` outcome and its `ICouponResourceNotFoundOutcome` marker.
- Every domain outcome now implements a marker interface — 10 marker interfaces, `ICouponExpiredOutcome`, `ICouponAlreadyUsedOutcome`, … — declared once in the package namespace and implemented by the outcome's nested type on every method that returns it, so one `is` check covers all of them. Existing types are unchanged.
- Show the validation conditions the server API declares for a field in its generated doc comment and in the API reference, as a fixed phrase followed by the original keyword, such as `at least 1 (minimum: 1)`.

### Fixed

- Include property descriptions that were missing from the doc comments of some generated fields and from the API reference.

## [1.0.0] - 2026-09-29

### Added

- Coupon capability client (`ICouponService`): `RedeemCouponAsync` redeems a coupon code, which grants its reward through the mailbox and returns the mail receipt id (`MailId`). Registered with `b.AddCoupon()`, which binds it to the commerce host, `https://commerce-api.hiveaxyl.com`. Coupon has no sandbox host, so there is no `sandbox:` overload; `b.AddCoupon(baseUrl)` takes an explicit host for any other environment. Redemption from inside the game is this call. Server API: `/coupon/v1/`.
- Typed redemption outcomes: `CouponCodeNotFound`, `CouponCodeInvalidFormat`, `CouponExpired`, `CouponBeforeStart`, `CouponAlreadyUsed`, `CouponDisabled`, and the `CouponAccountLimitExceeded` / `CouponGroupLimitExceeded` / `CouponTotalLimitExceeded` usage limits. A platform-level problem (an expired session, a rate limit) stays a `Failure`, so the two never have to be told apart by reading a code.
