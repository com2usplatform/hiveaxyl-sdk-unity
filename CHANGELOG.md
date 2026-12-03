# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [2.0.0] - 2026-12-03

### Added

#### Core

- `CoreConfigBuilder.SetOAuthClientId` sets the OAuth client id sent with the automatic token refresh request, read back as `AuthOptions.OAuthClientId`.
- `IHiveBuilder.SetTokenRefreshHandler` sets the token refresh handler inside the registration closure. The handler is built only when automatic refresh is on, and only one can be set. A class that implements `IHiveBuilder` must implement it too.
- `TokenRefreshResponse.Failure(HiveError)` and `TokenRefreshResponse.Error`, which hand Core the error of a failed refresh call. A call written as `TokenRefreshResponse.Failure(null)` now matches both `Failure` overloads and no longer compiles.

#### Server capabilities

- Token `IssueTicketAsync` issues a short-lived ticket for opening a web page as the signed-in player. Besides `InvalidToken` and `TicketUnavailable`, it returns the `AppIdMismatch`, `AppNotFound`, `InvalidClient`, `InvalidGatewayContext` and `IpBlocked` outcomes.
- Coupon: the `CouponResourceNotFound` outcome.
- Mailbox `ResendMailAsync` sends a mail again by its `MailId`, or returns `MailAlreadyDispatched` or `MailNotResendable` when it cannot, and `DispatchedAt` on `Mail`, `MailResponseData` and `SentMailListItem` tells when a mail finished dispatching to every recipient.
- Terms capability client (`ITermsService`): `GetTermsAsync` reads the terms to show for the player's country and language, `GetConsentStatusAsync` tells whether the consent screen is needed, `SaveConsentAsync` saves a consent, re-consent or withdrawal, `ListItemRevisionsAsync` / `GetItemRevisionAsync` read an item's earlier terms, `ListConsentHistoryAsync` reads the consent history, and `EraseConsentsAsync` erases a subject's consents. Registered with `b.AddTerms()`, which binds it to `https://core-api.hiveaxyl.com`; `b.AddTerms(baseUrl)` takes an explicit host. Server API: `/terms/v1/`.
- Every domain outcome type now implements a marker interface, `I{Name}Outcome`, declared once in the capability's namespace, so an outcome that several methods return is handled with one check — `result is IAppNotFoundOutcome` across every Auth method — instead of one per method's nested type. Existing types and markers are unchanged; the user-canceled outcome keeps Core's `IUserCanceledOutcome`, and Token's `AppNotFound`, `AppIdMismatch`, `InvalidGatewayContext` and `IpBlocked` have no marker.
- Show the validation conditions the server API declares for a field in its generated doc comment and in the API reference, as a fixed phrase followed by the original keyword, such as `at least 1 (minimum: 1)`.

#### Auth add-ons

- `NoCredentials` (Credential Manager) and `NotAuthenticated` (Google Play Games, Steam) now implement `INoCredentialsOutcome` and `INotAuthenticatedOutcome`, declared in the add-on's namespace, so they are handled like every other domain outcome. The types themselves are unchanged.

#### Payments add-ons

- `Pending` / `AlreadyStarted` / `TransactionNotFound` (StoreKit), `AlreadyConnected` / `AlreadyAcknowledged` (Google Play Billing) and `AlreadyStarted` (Steam microtransactions) now implement `I{Name}Outcome`, declared in the add-on's namespace. The types themselves are unchanged.

### Changed

#### Server capabilities

- Auth `GetProviderListAsync`, `LogoutPlayerAsync`, `GetBlockStatusAsync` and `WithdrawPlayerAsync` now take a request before the call context, like every other server method: `GetProviderListRequest`, `LogoutPlayerRequest`, `GetBlockStatusRequest` and `WithdrawPlayerRequest`. The requests have no fields, and the calls send the same HTTP request as before.
- `ITokenService` gains `IssueTicketAsync` and `IMailboxService` gains `ResendMailAsync`, so a class that implements one of them itself, such as a test double, has to add the method to compile.
- Mailbox: the enums the mail types share are now one type each — `MailContentType`, `MailStatus`, `RecipientScope`, `SenderType` — replacing 13 per-type copies such as `SendMailRequestRecipientScope`. Payments: the 18 per-type `*ProviderId` enums are now one `ProviderId`. The values are unchanged, but code that names an old enum type no longer compiles.
- Analytics, Auth, Mailbox, Payments and Push enums that the server sends as strings now travel as a value type named after the enum, such as `ProviderIdValue` for `ProviderId`, which keeps a string this SDK version does not define as the new `Unrecognized` member with its original text and sends it back unchanged. Assigning a member and comparing with `==` still compile, but a `switch` on the field or passing it where the enum type is expected no longer compiles. A request holding one of them with no value, such as a required one left unset or any one set to `Unspecified`, now fails with `InvalidArgument` before it is sent, instead of sending a placeholder such as `PROVIDER_ID_UNSPECIFIED`.
- Token: `AuthorizationCodeTokenRequest` and `RefreshTokenTokenRequest` are sealed, and their `GrantType` is read-only and set by the class, so an object initializer that sets `GrantType` no longer compiles. `TokenRequest` can no longer be subclassed outside the SDK; it gains a read-only `GrantType` and `TokenRequest.Unknown`, which reading JSON returns for a grant type this SDK version does not know.

#### Core

- A request that does not receive the whole response within its timeout now fails with `DeadlineExceeded` and external code `Net_Timeout`, the same code as a 504 from the server, instead of `Unavailable` with `Net_ConnectionError`. The timeout now applies as set instead of being rounded up to whole seconds. Idempotent requests are still retried after a timeout, and a device with no network still gets `Unavailable` with `Net_Offline`.
- HTTP requests no longer follow redirects, including within the same origin. Calls that receive a redirect now fail with `Internal` without retrying. WebGL may report `Unavailable` instead when the browser hides the response status.
- `ISessionManager.SetSession` now takes one `SessionSnapshot` instead of the access token, refresh token, player id and expiry as separate arguments. It throws `ArgumentException` instead of `ArgumentNullException` when the snapshot's access token or refresh token is null.
- `SessionSnapshot.ExpiresAtSec` and `TokenRefreshResponse.ExpiresAtSec` (Unix seconds) are now `DateTimeOffset? ExpiresAt`, `null` when there is no session or the expiry is unknown, and the `SessionSnapshot` constructor and `TokenRefreshResponse.Success` take the expiry as a `DateTimeOffset?`.
- `LogEntry.TimestampMs` (Unix milliseconds) is now `DateTimeOffset Timestamp` in UTC, and the `LogEntry` constructor takes the time as a `DateTimeOffset`.
- `HiveError.Details` is no longer nullable. It is an empty map when no details are available, and a `null` passed to the `HiveError` constructor is stored as an empty map.
- `LogEntry.Context` is no longer nullable. It is an empty map when a log entry has no context, including a `default` `LogEntry`, and a `null` passed to the `LogEntry` constructor is stored as an empty map.
- `CoreConfigBuilder.SetTimeoutMillis`, `SetBackoffBaseMs` and `SetRetryAfterMaxWaitMs` (whole milliseconds) are now `SetTimeout`, `SetBackoffBase` and `SetRetryAfterMaxWait`, which take a `TimeSpan`, and `NetworkOptions.TimeoutMillis`, `BackoffBaseMs` and `RetryAfterMaxWaitMs` are now the `TimeSpan` properties `Timeout`, `BackoffBase` and `RetryAfterMaxWait`. `RequestOptions.TimeoutMillis` is now `TimeSpan? Timeout`. `IDispatcher.PostDelayed` takes the delay as a `TimeSpan`, so a class that implements `IDispatcher`, such as a test double, has to change its `PostDelayed` to compile. `CoreConfigBuilder.Build` throws `ArgumentOutOfRangeException` for a duration longer than 2,147,483 seconds (about 24.8 days), and setting `RequestOptions.Timeout` to zero, a negative value or a longer duration throws the same exception.
- When automatic token refresh fails without a verdict on the refresh token, the request that started it and every request from the same login that waited on it now get the refresh call's own error, built the same way as for any other request, instead of `Unavailable` without an external code. If the login changes while the refresh is in flight, the request that started the refresh also fails with `FailedPrecondition` and external code `Auth_SessionChanged`, like the requests from that login waiting on it.
- `ITokenRefreshHandler.RefreshAsync` now takes a `TokenRefreshRequest` instead of the refresh token as a `string`, so a class that implements `ITokenRefreshHandler`, such as a test double, has to change its `RefreshAsync` to compile. The refresh token is `TokenRefreshRequest.RefreshToken`.
- A capability call that receives a 5xx or a 429 now returns `Failure` even when the problem+json body carries a `code`, instead of `UnknownOutcome` or the outcome the method declares for that `code` on a 4xx response. The error code follows the HTTP status and the `code` is kept in `ExternalCode`, so a 5xx to the automatic token refresh request no longer ends the session even when its `code` says the refresh token is invalid. A problem+json response with an empty `code`, and a `304` with a `code`, are failures too.
- In the Unity Editor, the SDK now shuts down just before the script domain reloads, including a reload after a script change during Play mode. After the reload the SDK is not initialized, as before, and the game initializes it again.

#### Auth

- Registering Token (`b.AddToken()`) now turns on automatic token refresh. The refresh request goes to the host Token was registered on and carries the client id set with `CoreConfigBuilder.SetOAuthClientId`. With automatic refresh on and no client id, or one that is empty or whitespace, registering Token throws `InvalidOperationException` and initialization fails.
- The automatic token refresh now leaves the session's expiry `null` instead of `0` when neither the response's `expiresIn` nor the access token's `exp` gives one, and instead of `long.MaxValue` when the expiry is past what `DateTimeOffset` holds.

#### Storage

- `ClearAsync` now takes a `SecureStorageClearRequest` before the cancellation token, like `SaveAsync`, `LoadAsync` and `DeleteAsync`. Calls to it, and classes that implement `ISecureStorage` themselves such as test doubles, have to change.
- `SaveAsync`, `LoadAsync` and `DeleteAsync` now throw when the key or value breaks its limits, instead of returning a `Failure` or, on Windows, saving a null value as an empty string: `ArgumentNullException` for a null key or value, and `ArgumentException` for a key that is empty or longer than 256 UTF-16 code units. Every platform now counts the key length in UTF-16 code units; Apple counted characters and Windows counted UTF-8 bytes.

#### Auth add-ons

- Steam: `ReleaseTicket` now takes a `ReleaseTicketRequest` whose `TicketHex` holds the ticket, instead of the hex string. Calls to it, and classes that implement `ISteamPlugin` themselves such as test doubles, have to change.
- Apple `IAppleSignInPlugin.LoginAsync`, Credential Manager `IAndroidCredentialManagerPlugin.LoginAsync`, Google Play Games `IGooglePlayGamesPlugin.IsAuthenticatedAsync`, `SignInAsync` and `RequestServerSideAccessAsync`, and WebAuth `IExternalUserAgent.OpenAsync` now throw `ArgumentNullException` or `ArgumentException` for an invalid request when they are called, instead of returning a task that fails with it.
- Google Play Games: the Android dependency folder is now `HiveAxylAuthAddonGPGDeps.androidlib` instead of `HiveAxylAuthAddonGpgDeps.androidlib`. Build scripts and project settings that refer to the old name have to change.
- Apple: `AppleSignInServiceLoginResponse.AuthorizationCode` and `Email` are now `string?`, `UserName` is `AppleUserName?`, and `GivenName`, `FamilyName` and `MiddleName` of `AppleUserName` are `string?`. Each is `null` when Apple returns no value, such as `Email` after the first sign-in, instead of an empty string.
- Credential Manager: `GoogleIdTokenCredential.DisplayName`, `GivenName`, `FamilyName`, `ProfilePictureUri`, `PhoneNumber` and `Email` are now `string?`, `null` when Google returns no value instead of an empty string.
- Credential Manager: `GoogleIdOption.FilterByAuthorizedAccounts` is now `bool?`, and `HostedDomainFilter` of `GoogleIdOption` and `SignInWithGoogleOption` is `string?`. An option left `null` is not passed to Google, so an unset `FilterByAuthorizedAccounts` now offers only the accounts that already authorized the app, Google's default, instead of every account on the device. A `GoogleIdOption` that sets `RequestVerifiedPhoneNumber` must now also set `FilterByAuthorizedAccounts` to `false`, or `LoginAsync` fails with `InvalidArgument`.
- Credential Manager: `CredentialOption` and `Credential` now hold exactly one member. Each member is a sealed nested class whose `Value` holds its data (`CredentialOption.GoogleId`, `CredentialOption.SignInWithGoogle`, `Credential.GoogleIdToken`), replacing the `GoogleId`, `SignInWithGoogle` and `GoogleIdToken` properties. A credential type this SDK version does not know arrives as `Credential.Unknown`.

#### Payments add-ons

- Google Play Billing `IGooglePlayBillingPlugin`: `StartConnectionAsync`, `EndConnectionAsync`, `QueryProductDetailsAsync`, `QueryPurchasesAsync`, `AcknowledgePurchaseAsync` and `ConsumeAsync` now take one request before the cancellation token, such as `ConsumeAsync(new ConsumeRequest { PurchaseToken = token })`. Calls to these methods, and classes that implement the interface themselves such as test doubles, have to change.
- Steam microtransactions `ISteamMicrotransactionsPlugin`: `StartCallbackListenerAsync` and `StopCallbackListenerAsync` now take an empty request before the cancellation token (`StartCallbackListenerRequest`, `StopCallbackListenerRequest`). Calls to these methods, and classes that implement the interface themselves such as test doubles, have to change.
- Steam microtransactions: `StopCallbackListenerAsync` with an already-cancelled token now returns a failure with `Cancelled` and leaves the listener registered until the next stop or `Dispose`, like every other cancelled call. Before, it ignored the cancellation and always unregistered.
- Google Play Billing `PreorderDetails.PreorderPresaleEndTimeUnixMillis` and `PreorderReleaseTimeUnixMillis` (Unix milliseconds) are now `DateTimeOffset PreorderPresaleEndTime` and `PreorderReleaseTime`.
- Google Play Billing `RentalDetails.RentalExpirationPeriod` and `LaunchBillingFlowProductParams.OfferToken` are now `string?`. `RentalExpirationPeriod` is `null` when Play Billing returns none, and a `null` `OfferToken` launches a single-offer product; an empty `OfferToken` now fails the purchase with `Internal`.

#### Push add-ons

- `IFCMPlugin`, `IAPNSPlugin` and `ILocalNotificationApplePlugin` methods that took separate arguments or none now take one request before the cancellation token, like every other add-on method (for example `SetBadgeCountAsync(new APNSServiceSetBadgeCountRequest { Count = 0 })`). A method with no input takes an empty request, and `ScheduleTimeIntervalAsync` takes its interval as the request's `Interval`, still a `TimeSpan`. Calls to these methods, and classes that implement these interfaces themselves such as test doubles, have to change.
- FCM `FcmRemoteMessage.SentTimeUnixMillis` (Unix milliseconds) is removed. `SentTime` is now a generated `DateTimeOffset?` that is `null` when the message has no sent time, instead of a `DateTimeOffset` that fell back to 1970-01-01. A message whose sent time `DateTimeOffset` cannot hold no longer arrives through `NotificationReceived`, and `GetColdStartMessageAsync` fails with `Internal` for one.
- Apple local notifications `UNNotificationRequestSummary.NextTriggerAtUnixMillis` and `DeliveredNotificationSummary.DeliveredAtUnixMillis` (Unix milliseconds) are now `DateTimeOffset? NextTriggerAt` and `DateTimeOffset DeliveredAt`. `NextTriggerAt` is `null` when the trigger has no next date, instead of `0`. While a pending notification's next date is past year 9999, `ListPendingAsync` fails with `Internal`.
- FCM: `GetColdStartMessageResponse.Message` is now `null` when there is no unread notification-tap payload to return, including a repeated query with no newly forwarded intent, and `FcmRemoteMessage.Notification` is `null` for a data-only message and for the cold-start message. APNs: `APNSServiceGetColdStartNotificationResponse.Notification` is now `null` when there is no launch notification to return. Each used to be an instance with every field empty, so reading its properties without a null check now throws `NullReferenceException`.
- FCM `FcmRemoteMessage.MessageId`, `From`, `CollapseKey` and the `FcmNotification` strings other than the localization argument lists are now `string?` and `null` when Firebase reports no value, instead of an empty string. Calling a string method on one of them without a null check can now throw `NullReferenceException`.
- APNs: the native plugins are now `HiveAxylPushAddonAPNS.xcframework` (iOS) and `HiveAxylPushAddonAPNS.bundle` (macOS) instead of `HiveAxylPushAddonApns.xcframework` and `HiveAxylPushAddonApns.bundle`. FCM: the Android dependency folder is now `HiveAxylPushAddonFCMDeps.androidlib` instead of `HiveAxylPushAddonFcmDeps.androidlib`. Build scripts and project settings that refer to the old names have to change.
- APNs: `ApnsNotification.Badge` is now `int?`, and `Sound` and `TargetContentIdentifier` are now `string?`. Each is `null` when the notification does not set it, instead of `0` or an empty string. `ApnsNotificationMapper.map(content:)`, which the app uses to build the notification it passes for `NotificationPresented` and `NotificationOpened`, now fills `Sound` with the payload's sound name instead of an empty string.
- Apple local notifications: `NotificationContent.Badge` is now `int?`, and `NotificationContent.Sound`, `NotificationAttachment.TypeHint` and `DateComponents.TimeZoneIdentifier` are now `string?`. A field left `null` is not passed to the OS: the badge stays as it is, no sound plays, the OS infers the attachment type and the trigger uses the current time zone. `Badge = 0` now clears the badge when the notification is delivered, instead of leaving it unchanged, and an empty `Sound` or `TypeHint` is passed to the OS as a value.

### Removed

#### Server capabilities

- Analytics: the `AnalyticsCollectClientLogResult.Success` constructor that takes no payload, leaving `Success(LogCollectAcceptedResponseData, string?)` as its only constructor. `Success(null)` still compiles, but the `null` now goes to `data` instead of `rawResponse`, so `Data` is null. Code that only reads results, including `is ...Success` checks, is unaffected.
- Auth: the `TerminateService` outcome, from the results of all 16 methods that returned it; the server no longer returns it. Code that matches on it no longer compiles, and such a response arrives as `UnknownOutcome`.
- Mailbox: the `BroadcastMailNotAllowedForUser` outcome; the server no longer returns it.
- Payments: `ItemResultAsync` with `ItemResultBody`, `ItemResultAsset`, `PaymentsItemResultResult` and the `InvalidQuantity` / `InvalidStatus` outcomes. Item-result reporting is now a server-to-server call, so the game no longer makes it.
- Token: the `TemporarilyUnavailable` outcome of `IssueTokenAsync`; the server no longer returns it. Code that matches on it no longer compiles, and such a response arrives as `UnknownOutcome`.

#### Core

- `IHttpInterceptor` is no longer public. Core offered no way to register an implementation, so a game's implementation was never called.

#### Auth

- `AuthTokenRefresh.Enable(baseUrl, clientId)`. Registering Token wires automatic token refresh instead.

#### Storage

- The public constructor of `SecureStoragePlugin` and the generated `SecureStorage` class with its `Register()`. Secure storage is now registered only by `AddSecureStorage()`, which skips the Unity Editor and platforms without a secure store.
- `ISecureStorageBridge` is no longer public. Call secure storage through `ISecureStorage`.

#### Auth add-ons

- The public constructors of `AppleSignInPlugin`, `AndroidCredentialManagerPlugin`, `GooglePlayGamesPlugin`, `WebAuthSessionPlugin` and `SteamPlugin`, and the generated `AppleSignInService`, `AndroidCredentialManagerService`, `GooglePlayGamesService`, `ExternalUserAgentService` and `WindowsLoopbackService` classes with their `Register()`. Each add-on is now registered only by its `Add...()` method, which skips the Unity Editor and platforms the add-on does not support.
- The generated bridge interfaces `IAppleSignInServiceBridge`, `IAndroidCredentialManagerServiceBridge`, `IGooglePlayGamesServiceBridge`, `ISteamServiceBridge`, `IExternalUserAgentServiceBridge`, `IWindowsLoopbackServiceBridge` are no longer public. Call each add-on through its public interface, such as `IAppleSignInPlugin` or `IExternalUserAgent`.

#### Payments add-ons

- The public constructors of `AppleStoreKitPlugin`, `GooglePlayBillingPlugin` and `SteamMicrotransactionsPlugin`, and the generated `AppleStoreKitService` and `GooglePlayBillingService` classes with their `Register()`. Each add-on is now registered only by its `Add...()` method, which skips the Unity Editor and platforms the add-on does not support.
- The generated bridge interfaces `IAppleStoreKitServiceBridge`, `IGooglePlayBillingServiceBridge`, `ISteamMicrotransactionsServiceBridge` are no longer public. Call each add-on through its Plugin interface.

#### Push add-ons

- The public constructors of `APNSPlugin`, `LocalNotificationApplePlugin` and `FCMPlugin`, and the generated `ApnsService`, `LocalNotificationAppleService` and `FcmService` classes with their `Register()`. Each add-on is now registered only by its `Add...()` method, which skips the Unity Editor and platforms the add-on does not support.
- The generated bridge interfaces `IApnsServiceBridge`, `ILocalNotificationAppleServiceBridge`, `IFcmServiceBridge` are no longer public. Call each add-on through its Plugin interface.
- FCM: `FcmRemoteMessage.TtlSeconds`. `Ttl` holds the same value as a `TimeSpan`.
- Apple local notifications: `ScheduleTimeIntervalRequest.IntervalMillis`, replaced by `Interval`, a `TimeSpan`.

### Fixed

#### Server capabilities

- Send a path parameter's value escaped, so a `/`, `?` or `#` in it no longer changes which resource the request addresses.
- Stop repeating a path, query or header parameter's value inside the JSON request body of an operation that sends one. The value travels in the URL or the header only; the property stays on the request so callers fill it in the same place. Mailbox `MarkMailAsReadAsync` is the one shipped operation this affects — it sent `mailRecipientId` in both the path and the body.
- Mark a request that carries `Idempotency-Key` as idempotent, so the transport retries it after a 5xx or a connection failure instead of only when the caller set the policy. Mailbox `SendMailAsync` is the one shipped operation that declares it.
- Deliver the response `meta` of `CollectClientLogAsync`: its `Success` now carries a data type holding `meta`.
- Analytics: `ClientLogEvent` no longer writes an `AdditionalProperties` entry whose key is a declared property, even when that property is `null`, so the key is sent at most once, with the declared property's value. Before, every entry was written, so the key appeared twice when the declared property was also set.
- Include property descriptions that were missing from the doc comments of some generated fields and from the API reference.

#### Core

- `HiveCore.TryResolve` and `HiveRegistry.TryResolve` mark the `out` service as not null when they return `true`, so code with nullable reference types enabled no longer warns when it uses the resolved service.
- Fix SDK initialization failing with `NotSupportedException` on Windows IL2CPP players.
- Fix decimal amounts that could fail to serialize or deserialize on Android API 29–30.
- Keep automatic token refresh and request replay tied to the original login. Requests that detect a replaced or ended login during 401 handling or before replay now fail with `FailedPrecondition` and external code `Auth_SessionChanged`, instead of using another login's credentials. Late 401 responses reuse an already refreshed token without triggering another refresh.
- A call cancelled before it reaches the native layer no longer starts there. If cancellation is requested while a native call is starting, any supported native cancellation is deferred until the start finishes, and shutting the SDK down in that window releases native resources only after the start finishes.
- Allow requests waiting for token refresh to cancel independently without cancelling the shared refresh. Cancelled queued requests immediately release their queue capacity.
- Reject a JSON response that carries an unescaped control character inside a string, which RFC 8259 forbids, or that nests deeper than 64 levels. A success response like that now fails with `Internal` instead of being read.
- On WebGL, SDK requests no longer reuse a response stored in the browser HTTP cache without checking it with the server. An error response the browser had stored without cache headers no longer keeps a call failing until the browser cache is cleared. Because the SDK now sets `Cache-Control` itself, a `Cache-Control` entry in call metadata is dropped with a warning on every platform.

#### Storage

- Android: `ClearAsync` now fails with `AccessDenied` when it cannot delete the stored encryption keys, instead of continuing and possibly reporting success.
- macOS: `LoadAsync` now returns `Failure` with `FailedPrecondition` when the app is signed without any entitlement the Keychain can form an access group from (`keychain-access-groups`, the app identifier or App Groups), instead of reporting the key as absent. Such an app cannot store anything, and `SaveAsync` and `DeleteAsync` already failed the same way. iOS builds and macOS builds that carry one of these entitlements are unaffected.

#### Push add-ons

- APNs: the notification `GetColdStartNotificationAsync` returns now carries the payload's `InterruptionLevel`, `RelevanceScore` and, on iOS, `LaunchImageName`, instead of `Unspecified`, `0` and an empty string. A title, subtitle or body sent with `title-loc-key`, `subtitle-loc-key` or `loc-key` now holds the text from the app's `Localizable.strings`, instead of an empty string.

## [1.0.1] - 2026-10-26

### Fixed

#### Auth

- WebGL: automatic token refresh after a 401 no longer hangs; the refreshed tokens are applied and the original request is replayed and completed.

## [1.0.0] - 2026-09-29

First release of the Hive Axyl SDK for Unity — a modular UPM package set for the Hive Axyl platform, covering Android (API 29+), iOS (17+), macOS (15+), Windows (11 64-bit+), and WebGL (WebGL 2.0) — support varies per package.

For the packages that support WebGL, it uses the same 1.0.0 API and Semantic Versioning as the other platforms. WebGL verification has not been completed for this release; issues it finds will be fixed in later releases.

Windows additionally requires the Microsoft Visual C++ 2015–2022 Redistributable (x64) on every machine that runs the game, including your own while developing.

### Added

#### Core

- `com.com2usplatform.hiveaxyl.core` — the SDK runtime every other package builds on. `HiveBootstrap.Initialize(config, b => b.AddAuth()...)` boots the SDK, registers the selected capabilities and add-ons, and forwards application lifecycle events; resolve any registered service with `HiveCore.Resolve<T>()` or `HiveCore.TryResolve<T>(out var service)`. WebGL builds bundle the browser runtime, so no host-page wiring is needed.
- Typed result model: every API call returns a `{Method}Result` with a `Success` variant, typed outcome variants for contract-declared error codes, `UnknownOutcome` for outcome codes newer than the SDK, and `Failure` for infrastructure problems (network, timeout, cancellation), marked with the cross-cutting `IUntypedProblem` interface. Every variant exposes the original response body via `RawResponse`, so a server-added field is readable without regenerating the SDK.
- Networking: automatic retry with exponential backoff, jitter, and `Retry-After` support; per-call timeout, retry, and logging policy via `ApiCallContext` / `RequestOptions`; automatic common headers and W3C `traceparent` request tracing; structured logging with PII masking.
- Session management with automatic token refresh: on a 401 the SDK refreshes the session once and replays waiting requests. Only the server's verdict that the refresh token itself is invalid ends the session (raising `OnSessionExpired`); a transient failure never destroys the stored credentials (three consecutive no-verdict failures end the in-memory session; the persisted credentials survive).
- Per-call credential: `ApiCallContext.Credential` selects `Ambient` (the SDK session), `Anonymous` (no `Authorization` header), or `Bearer(token)` (a caller-supplied token), with `WithAccessToken(token)` as the shorthand for validating a stored token during session restore before committing it.
- `HiveCore.SetLanguage(tag)` — override the `Accept-Language` sent to the server at runtime, independently of the device OS locale.

#### Server capabilities

- `com.com2usplatform.hiveaxyl.auth` — Auth and Token clients (`IAuthService` / `ITokenService`): guest, provider, username, and custom-provider login, provider token exchange, token issuance, and logout. `GetBlockStatusAsync` tells a restriction with no message for the default language (`BlockTypeContentNotFound`) apart from a block type that does not exist (`BlockTypeNotFound`). `AuthTokenRefresh.Enable` wires the automatic session refresh. On token issue, `TokenIssueTokenResult.TemporarilyUnavailable` is the one outcome worth retrying — the store could not be reached. Login and token endpoints are called without a session, so an expired session can never break a login. Auth and Token run on the core host, `https://core-api.hiveaxyl.com`. Neither has a sandbox host, so there is no `sandbox:` overload; `AddAuth(baseUrl)` / `AddToken(baseUrl)` take an explicit host. Server API: `/auth/v1/`, `/token/v1/`.
- `com.com2usplatform.hiveaxyl.payments` — Payments client (`IPaymentsService`): the PG / Apple / Google / Steam purchase flow — payment page URL, pre-purchase, post / finalize / restore purchase, and subscriptions. Receipt verification is a server-to-server call, so it is not part of this client. `Price` and `Currency` are optional on `PurchaseRequest` and only serve the server's amount comparison, but required on `PrePurchase` and `SubscriptionPurchaseRequest`, where an unset one is sent as `0` / `""` — set them, along with `Country` and `Language`, on those two. `Os` on the order request is the `OrderRequestOs` enum (`Windows` / `Macos` / `Android` / `Ios` / `Webgl`) — set it too: the unset default serializes as `ORDER_REQUEST_OS_UNSPECIFIED`, outside the server's accepted set. Required response properties come through non-nullable, so reading one needs no null check. Payments runs on its own commerce hosts: `AddPayments()` binds to `https://commerce-api.hiveaxyl.com` and `AddPayments(sandbox: true)` to `https://sandbox-commerce-api.hiveaxyl.com`. It is the only capability with a sandbox host, so it is the only one with the `sandbox:` overload. Server API: `/payment/v1/`.
- `com.com2usplatform.hiveaxyl.push` — Push client (`IPushService`): register / sync a push token, change its language and receive-consent, and unbind. Push runs on the app host, `https://app-api.hiveaxyl.com`. Push has no sandbox host, so there is no `sandbox:` overload; `AddPush(baseUrl)` takes an explicit host. Server API: `/push/v1/`.
- `com.com2usplatform.hiveaxyl.mailbox` — Mailbox client (`IMailboxService`): send, list / retrieve / delete sent and received mail, mark-read, and recall. An attachment's `AttachmentType` is optional and starts at `"DEFAULT"`, so an attachment with no type set is a request the server accepts. `SendMailRequest.SenderDisplayName` is required — the sender name recipients see, captured at send time so a later rename does not reach mail already sent. Mailbox runs on the app host, `https://app-api.hiveaxyl.com`. Mailbox has no sandbox host, so there is no `sandbox:` overload; `AddMailbox(baseUrl)` takes an explicit host. Server API: `/mailbox/v1/`.
- `com.com2usplatform.hiveaxyl.serviceaccess` — Service Access-Control client (`IServiceAccessService`): maintenance info, client-update check, and country-block check. Callable before login. `X-Hive-Country-Code` is injected by the gateway from the caller's IP, so the SDK never sends it. Service Access-Control runs on the core host, `https://core-api.hiveaxyl.com`, alongside auth and token. It has no sandbox host, so there is no `sandbox:` overload; `AddServiceAccess(baseUrl)` takes an explicit host. Server API: `/service/v1/`.
- `com.com2usplatform.hiveaxyl.tcb` — TCB (Tencent CloudBase) client (`ITcbService`): execute a Cloud Function stored on TCB. TCB runs on the app host, `https://app-api.hiveaxyl.com`. TCB has no sandbox host, so there is no `sandbox:` overload; `AddTcb(baseUrl)` takes an explicit host. Server API: `/tcb/v1/`.
- `com.com2usplatform.hiveaxyl.coupon` — Coupon client (`ICouponService`): redeem a coupon code a player entered. A successful redemption delivers the reward to the player's mailbox and returns the mail receipt id (`MailId`); whether the player took delivery is a separate mailbox question. Every rejection the player can act on — an unknown code, a malformed one, an expired or not-yet-started coupon, an already-used one, a disabled one, and the account / group / total usage limits — is its own typed outcome variant, so the message shown to the player is chosen by matching the result, not by parsing a string. Coupon runs on the commerce host, `https://commerce-api.hiveaxyl.com`. Coupon has no sandbox host, so there is no `sandbox:` overload; `AddCoupon(baseUrl)` takes an explicit host. Server API: `/coupon/v1/`.
- `com.com2usplatform.hiveaxyl.analytics` — Analytics client (`IAnalyticsService`): post a batch of client log events. `CollectClientLogAsync` keeps the ambient credential: with a session, the token rides along and the gateway derives the player from it; before sign-in the header is simply absent. Only `EventTime` and `EventName` are required on an event; anything past them is the game's own, and `AdditionalProperties` on an event takes them by name, each value a raw JSON literal (`"42"`, `"\"gold\""`, `"[1,2]"`), and they are written flattened into the same JSON object as `EventName` rather than nested under a key. Registered with `b.AddAnalytics()`, which binds it to its own production host, `https://data-api.hiveaxyl.com`. Analytics has no sandbox host, so there is no `sandbox:` overload; `AddAnalytics(baseUrl)` takes an explicit host. Server API: `/analytics/v1/`.

#### Local capabilities

- `com.com2usplatform.hiveaxyl.storage` — SecureStorage (`ISecureStorage`): encrypted key-value persistence over each platform's secure store — Android (encrypted DataStore), iOS / macOS (Keychain), Windows (DPAPI) — with typed `DataCorrupted` / `AccessDenied` outcomes for recovery handling. No server calls.

#### Auth add-ons

- `com.com2usplatform.hiveaxyl.auth.addon.apple` — Sign in with Apple on iOS / macOS (`IAppleSignInPlugin`). The build post-processor enables the capability and entitlement in the generated Xcode project.
- `com.com2usplatform.hiveaxyl.auth.addon.credentialmanager` — Google sign-in on Android via the Credential Manager unified picker (`IAndroidCredentialManagerPlugin`), returning the Google ID token credential with the stable account id (`UniqueId`) to use as `providerUserId`.
- `com.com2usplatform.hiveaxyl.auth.addon.gpg` — Google Play Games Services v2 sign-in on Android (`IGooglePlayGamesPlugin`): silent auth check, interactive sign-in, and server-side access code retrieval.
- `com.com2usplatform.hiveaxyl.auth.addon.steam` — Steam authentication on Windows / macOS (`ISteamPlugin`): Web API session tickets via `ISteamUser::GetAuthTicketForWebApi`, with explicit ticket release.
- `com.com2usplatform.hiveaxyl.auth.addon.webauth` — OAuth 2.0 external user-agent flow (`IExternalUserAgent`) on Android (Chrome Custom Tabs), iOS / macOS (`ASWebAuthenticationSession`), Windows (loopback redirect), and WebGL (browser popup). User cancellation surfaces as a typed outcome (`IUserCanceledOutcome`).

#### Payments add-ons

- `com.com2usplatform.hiveaxyl.payments.addon.google` — Google Play Billing Library 9 on Android (`IGooglePlayBillingPlugin`): connection lifecycle, product query, purchase flow, restore, acknowledge / consume, and purchase-update events, with the raw Billing responses exposed without normalization.
- `com.com2usplatform.hiveaxyl.payments.addon.apple` — StoreKit 2 on iOS / macOS (`IAppleStoreKitPlugin`): products, purchase, entitlements, transaction history and observer events, finish / sync / storefront, with raw transaction and verification fields preserved.
- `com.com2usplatform.hiveaxyl.payments.addon.steam` — Steam Microtransactions on Windows / macOS (`ISteamMicrotransactionsPlugin`): the authorization-response callback listener and event.
- `com.com2usplatform.hiveaxyl.steamworks` — shared Steamworks infrastructure for the Steam add-ons, integrating Steamworks.NET.

#### Push add-ons

- `com.com2usplatform.hiveaxyl.push.addon.fcm` — Firebase Cloud Messaging on Android (`IFCMPlugin`): FCM token get / delete, cold-start notification read, and incoming-message / token-refresh events. The build hook applies Google's `google-services` Gradle plugin automatically — drop `google-services.json` into `Assets/Plugins/Android/` and Firebase initializes with no Gradle work.
- `com.com2usplatform.hiveaxyl.push.addon.apns` — APNs on iOS / macOS (`IAPNSPlugin`): device token, authorization request, notification settings, badge count, cold-start notification read, and notification presented / opened / token-refreshed events. The build post-processor enables the Push Notifications capability and `aps-environment` entitlement.
- `com.com2usplatform.hiveaxyl.push.addon.applenotification` — local notifications on macOS (`ILocalNotificationApplePlugin`): permission request, categories, time-interval and calendar scheduling, cancel / list, badge count, and notification presented / opened events. iOS is not covered — local notifications there are the Unity Mobile Notifications package's.
