# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [2.0.0] - 2026-12-03

### Added

- `CoreConfigBuilder.SetOAuthClientId` sets the OAuth client id sent with the automatic token refresh request, read back as `AuthOptions.OAuthClientId`.
- `IHiveBuilder.SetTokenRefreshHandler` sets the token refresh handler inside the registration closure. The handler is built only when automatic refresh is on, and only one can be set. A class that implements `IHiveBuilder` must implement it too.
- `TokenRefreshResponse.Failure(HiveError)` and `TokenRefreshResponse.Error`, which hand Core the error of a failed refresh call. A call written as `TokenRefreshResponse.Failure(null)` now matches both `Failure` overloads and no longer compiles.

### Changed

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

### Removed

- `IHttpInterceptor` is no longer public. Core offered no way to register an implementation, so a game's implementation was never called.

### Fixed

- `HiveCore.TryResolve` and `HiveRegistry.TryResolve` mark the `out` service as not null when they return `true`, so code with nullable reference types enabled no longer warns when it uses the resolved service.
- Fix SDK initialization failing with `NotSupportedException` on Windows IL2CPP players.
- Fix decimal amounts that could fail to serialize or deserialize on Android API 29–30.
- Keep automatic token refresh and request replay tied to the original login. Requests that detect a replaced or ended login during 401 handling or before replay now fail with `FailedPrecondition` and external code `Auth_SessionChanged`, instead of using another login's credentials. Late 401 responses reuse an already refreshed token without triggering another refresh.
- A call cancelled before it reaches the native layer no longer starts there. If cancellation is requested while a native call is starting, any supported native cancellation is deferred until the start finishes, and shutting the SDK down in that window releases native resources only after the start finishes.
- Allow requests waiting for token refresh to cancel independently without cancelling the shared refresh. Cancelled queued requests immediately release their queue capacity.
- Reject a JSON response that carries an unescaped control character inside a string, which RFC 8259 forbids, or that nests deeper than 64 levels. A success response like that now fails with `Internal` instead of being read.
- On WebGL, SDK requests no longer reuse a response stored in the browser HTTP cache without checking it with the server. An error response the browser had stored without cache headers no longer keeps a call failing until the browser cache is cleared. Because the SDK now sets `Cache-Control` itself, a `Cache-Control` entry in call metadata is dropped with a warning on every platform.

## [1.0.0] - 2026-09-29

This package supports WebGL with the same 1.0.0 API and Semantic Versioning as on the other platforms. WebGL verification has not been completed for this release; issues it finds will be fixed in later releases.

### Added

- SDK bootstrap and service registry. `HiveBootstrap.Initialize(config, b => ...)` is the single entry point: it starts the SDK, runs the registration closure where capabilities and add-ons are wired (`b.AddAuth()`, `b.AddFCM()`, ...), and forwards application pause / resume / quit automatically. Resolve any registered service with `HiveCore.Resolve<T>()` or `HiveCore.TryResolve<T>(out var service)`; the registry freezes when the closure returns. `HiveCore.Shutdown` disposes registered `IDisposable` services at shutdown (disposal order across services is unspecified), so the SDK can be re-initialized.
- Immutable configuration: `CoreConfig` with a fluent, validating `CoreConfigBuilder` covering app, auth, log, and network options.
- Typed result model shared by every capability and add-on: each call returns a `{Method}Result` with `Success`, typed outcome variants, `UnknownOutcome` (unrecognized server outcome codes are preserved, not errors), and `Failure` for infrastructure problems, marked with the cross-cutting `IUntypedProblem` interface. Every variant exposes the original response body via `RawResponse`, so a server-added field can be read without an SDK update.
- HTTP transport pipeline: interceptor-based request processing with automatic common headers, W3C `traceparent` request tracing, `Idempotency-Key`, structured request / response logging with PII masking, automatic retry with exponential backoff, jitter, and `Retry-After` support, and per-call timeout / retry / logging overrides via `ApiCallContext` and `RequestOptions`.
- Session management with automatic token refresh: on a 401 the SDK performs a single refresh through the Auth-supplied handler and replays waiting requests. Only the server's verdict that the refresh token itself is invalid destroys the session and raises `OnSessionExpired`; a transient failure or caller cancellation keeps the stored credentials (three consecutive no-verdict failures end the in-memory session, but the persisted credentials survive for the next restore).
- Per-call credential: `ApiCallContext.Credential` selects `Ambient` (the SDK session), `Anonymous` (no `Authorization` header), or `Bearer(token)`, with `WithAccessToken(token)` as the session-restore shorthand. A non-ambient call never triggers, nor waits behind, the automatic refresh — its 401 judges the supplied token, so a stored token can be validated before being committed as the session. A `Bearer` with an empty token fails with `InvalidArgument` before reaching the network.
- `HiveCore.SetLanguage(string?)` — override the `Accept-Language` advertised to the server at runtime (BCP 47 tag), or pass `null` to restore the device OS locale. Takes effect from the next request.
- Native bridge to the platform integration layer on Android (JNI), iOS / macOS (Swift dispatcher), Windows (P/Invoke DLL), and WebGL (jslib), with async call marshalling, native event subscription, cancellation propagation, and deterministic disposal. Build post-processing embeds the Apple xcframeworks into the generated Xcode project automatically, and on WebGL the browser runtime ships as a bundled `.jspre` that installs the bridge before startup — a WebGL build needs no host-page wiring. Windows additionally requires the Microsoft Visual C++ 2015–2022 Redistributable (x64) on every machine that runs the game, including your own while developing.
- Logging: `ILogger` with pluggable sinks (`HiveCore.AddLogSink`), levels, and PII masking; `IDispatcher` main-thread dispatching; dependency-free streaming JSON serialization used by the generated clients.
