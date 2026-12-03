# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [2.0.0] - 2026-12-03

### Added

- `ITokenService.IssueTicketAsync` issues a short-lived ticket for opening a web page as the signed-in player. It returns the `Ticket` and its `ExpiresIn`, or one of the `AppIdMismatch`, `AppNotFound`, `InvalidClient`, `InvalidGatewayContext`, `InvalidToken`, `IpBlocked` and `TicketUnavailable` outcomes.
- Every domain outcome now implements a marker interface — 40 marker interfaces, `IAppNotFoundOutcome`, `IInvalidGuestTokenOutcome`, `IInvalidGrantOutcome`, … — declared once in the package namespace and implemented by the outcome's nested type on every method that returns it, so one `is` check covers all of them. Token's `AppNotFound`, `AppIdMismatch`, `InvalidGatewayContext` and `IpBlocked` have no marker. Existing types are unchanged.
- Show the validation conditions the server API declares for a field in its generated doc comment and in the API reference, as a fixed phrase followed by the original keyword, such as `at least 1 (minimum: 1)`.

### Changed

- `Provider` and `CodeChallengeMethod` fields now use `ProviderValue` and `CodeChallengeMethodValue`, which keep a string this SDK version does not define as the new `Unrecognized` member with its original text and send it back unchanged. Assigning a member and comparing with `==` still compile, but a `switch` on the field or passing it where the enum type is expected no longer compiles. A request holding one of them with no value, such as a required one left unset or any one set to `Unspecified`, now fails with `InvalidArgument` before it is sent.
- `GetProviderListAsync`, `LogoutPlayerAsync`, `GetBlockStatusAsync` and `WithdrawPlayerAsync` now take a request before the call context: `GetProviderListRequest`, `LogoutPlayerRequest`, `GetBlockStatusRequest` and `WithdrawPlayerRequest`. The requests have no fields, and the calls send the same HTTP request as before.
- `ITokenService` gains `IssueTicketAsync`, so a class that implements the interface itself, such as a test double, has to add the method to compile.
- `AuthorizationCodeTokenRequest` and `RefreshTokenTokenRequest` are sealed, and their `GrantType` is read-only and set by the class, so an object initializer that sets `GrantType` no longer compiles. `TokenRequest` can no longer be subclassed outside the SDK; it gains a read-only `GrantType` and `TokenRequest.Unknown`, which reading JSON returns for a grant type this SDK version does not know.

### Removed

- The `TerminateService` outcome, from the results of all 16 Auth methods that returned it; the server no longer returns it. Code that matches on `TerminateService` no longer compiles; such a response now arrives as `UnknownOutcome`.
- The `TemporarilyUnavailable` outcome of `ITokenService.IssueTokenAsync`; the server no longer returns it. Code that matches on it no longer compiles; such a response now arrives as `UnknownOutcome`.

### Changed

- Registering Token (`b.AddToken()`) now turns on automatic token refresh. The refresh request goes to the host Token was registered on and carries the client id set with `CoreConfigBuilder.SetOAuthClientId`. With automatic refresh on and no client id, or one that is empty or whitespace, registering Token throws `InvalidOperationException` and initialization fails.
- The automatic token refresh now leaves the session's expiry `null` instead of `0` when neither the response's `expiresIn` nor the access token's `exp` gives one, and instead of `long.MaxValue` when the expiry is past what `DateTimeOffset` holds.

### Removed

- `AuthTokenRefresh.Enable(baseUrl, clientId)`. Registering Token wires automatic token refresh instead.

### Changed

- When automatic token refresh fails without a verdict on the refresh token, the error now comes from the token call itself: the endpoint's `code` as the external code, or `Internal` for a response without usable tokens, instead of `Unavailable` without an external code.

### Fixed

- Include property descriptions that were missing from the doc comments of some generated fields and from the API reference.

## [1.0.1] - 2026-10-26

### Fixed

- WebGL: automatic token refresh after a 401 no longer hangs; the refreshed tokens are applied and the original request is replayed and completed.

## [1.0.0] - 2026-09-29

### Added

- Auth and Token capability clients: `IAuthService` / `ITokenService` cover guest creation and login, provider list, provider token exchange, provider / username / custom-provider login, username creation, token issuance, and logout.
- `GetBlockStatusAsync` tells a restriction with no message for the default language (`AuthGetBlockStatusResult.BlockTypeContentNotFound`) apart from a block type that does not exist (`BlockTypeNotFound`).
- On token issue, `TokenIssueTokenResult.TemporarilyUnavailable` (the store could not be reached) is the one outcome worth retrying; every other code answers the same however often it is sent. Back off rather than retrying immediately: the code is retryable and the interval is left to the caller.
- Registered with `b.AddAuth().AddToken()`, which puts each on the core host, `https://core-api.hiveaxyl.com`. Neither has a sandbox host, so there is no `sandbox:` overload; `b.AddAuth(baseUrl)` / `b.AddToken(baseUrl)` take an explicit host for any other environment.
- `AuthTokenRefresh.Enable(baseUrl, clientId)` — enables automatic session refresh. On a 401 the SDK refreshes once via the `refresh_token` grant; the refresh token rotates on every use, so the attempt is never replayed. Only the server's verdict that the refresh token is invalid logs the session out; any other failure — including a caller-cancelled refresh — keeps the stored credentials (after three consecutive no-verdict failures the in-memory session ends while the persisted credentials survive; see the core package changelog).
- Login and token endpoints are called without the session `Authorization` header, so they work with no session and an expired session token can never turn a login into a spurious 401.
