// Copyright (c) Com2uS Platform Corp. All rights reserved.

#nullable enable

using System;
using System.Threading;
using System.Threading.Tasks;
using Hive.Axyl.Core;
using Hive.Axyl.Core.Serialization;

namespace Hive.Axyl.Auth
{
    /// <summary>
    /// Auth-side <see cref="ITokenRefreshHandler"/>. Performs a single call to the Token
    /// capability's refresh endpoint over a refresh-safe transport and maps the result to
    /// <see cref="TokenRefreshResponse"/> (<c>expiresIn</c> → <c>ExpiresAt</c>).
    /// <para>
    /// It deliberately does not retry. The <c>refresh_token</c> grant rotates on every
    /// use (server-confirmed: reissue immediately invalidates the prior token, no grace
    /// window), so it is handled as one-shot and non-idempotent. Retrying an ambiguous
    /// failure — a timeout, 5xx, or connection reset
    /// where the server may already have rotated the token before the response was lost —
    /// could replay a now-invalid token and force a logout. Automatic retry of safe
    /// (idempotent) requests is the transport layer's responsibility, not this handler's.
    /// </para>
    /// <para>
    /// Result classification: only the token endpoint's <c>invalid_grant_refresh_token</c>
    /// outcome — the server's verdict on the refresh token itself — maps to
    /// <see cref="TokenRefreshResponse.Rejected"/>. Caller cancellation maps to
    /// <see cref="TokenRefreshResponse.Cancelled"/>. Every other unsuccessful result maps
    /// to <see cref="TokenRefreshResponse.Failure(HiveError)"/> (no verdict; Core
    /// preserves the session) with the error any other request gets for the same
    /// failure, which Core hands to every request from the same login that waited on
    /// the refresh.
    /// </para>
    /// </summary>
    internal sealed class AuthTokenRefreshHandler : ITokenRefreshHandler
    {
        // The token API declares every coded error response under 400.
        private const int k_DeclaredOutcomeStatus = 400;

        // The range DateTimeOffset.FromUnixTimeSeconds accepts.
        private static readonly long s_minUnixSeconds = DateTimeOffset.MinValue.ToUnixTimeSeconds();
        private static readonly long s_maxUnixSeconds = DateTimeOffset.MaxValue.ToUnixTimeSeconds();

        private readonly ITokenService m_tokenService;
        private readonly string m_clientId;
        private readonly Func<long> m_nowUnixSeconds;

        public AuthTokenRefreshHandler(
            ITokenService tokenService,
            string clientId,
            Func<long>? nowUnixSeconds = null)
        {
            m_tokenService = tokenService ?? throw new ArgumentNullException(nameof(tokenService));
            m_clientId = clientId ?? throw new ArgumentNullException(nameof(clientId));
            m_nowUnixSeconds = nowUnixSeconds
                ?? (() => DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        }

        public async Task<TokenRefreshResponse> RefreshAsync(TokenRefreshRequest request, CancellationToken ct)
        {
            if (request is null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            var tokenRequest = new RefreshTokenTokenRequest
            {
                ClientId = m_clientId,
                RefreshToken = request.RefreshToken,
            };

            // Token carries the caller's cancellation into the actual HTTP attempt.
            // IdempotencyKey is cleared because the refresh_token grant rotates the refresh
            // token and must not be tagged for idempotent replay.
            var context = new ApiCallContext { Token = ct, IdempotencyKey = null };

            TokenIssueTokenResult result;
            try
            {
#if UNITY_WEBGL
                // Resume on the caller's context (required on single-threaded WebGL;
                // ConfigureAwait(false) here queues to a ThreadPool that never runs).
                result = await m_tokenService.IssueTokenAsync(tokenRequest, context);
#else
                result = await m_tokenService.IssueTokenAsync(tokenRequest, context).ConfigureAwait(false);
#endif
            }
            catch (OperationCanceledException)
            {
                return TokenRefreshResponse.Cancelled("Refresh cancelled.");
            }
            catch (Exception ex)
            {
                // An exception caught at a boundary is an Internal failure.
                return TokenRefreshResponse.Failure(
                    new HiveError(HiveErrorCode.Internal, $"Refresh threw: {ex.Message}"));
            }

            if (result is TokenIssueTokenResult.Success s)
            {
                // Both tokens must be usable before Core can commit the refreshed session.
                // A 2xx whose data cannot be used is Internal, like one whose body cannot be read.
                if (string.IsNullOrWhiteSpace(s.Data.AccessToken) || string.IsNullOrWhiteSpace(s.Data.RefreshToken))
                {
                    return TokenRefreshResponse.Failure(new HiveError(HiveErrorCode.Internal,
                        "Refresh succeeded but the tokens are unusable (missing or empty access/refresh token)."));
                }

                DateTimeOffset? expiresAt = ComputeExpiresAt(
                    s.Data.ExpiresIn, s.Data.AccessToken, m_nowUnixSeconds);
                return TokenRefreshResponse.Success(s.Data.AccessToken, s.Data.RefreshToken, expiresAt);
            }

            // The transport reports caller cancellation as Failure(Cancelled). Recognizing
            // the code here keeps it off the failure path, so the caller that cancelled
            // sees its own Cancelled code instead of a no-verdict failure. Any other
            // failure was built by the transport and the generated code from the
            // response status, the way they build it for every request.
            if (result is TokenIssueTokenResult.Failure failure)
            {
                return failure.Problem.Code == HiveErrorCode.Cancelled
                    ? TokenRefreshResponse.Cancelled(failure.Problem.Message)
                    : TokenRefreshResponse.Failure(failure.Problem);
            }

            // invalid_grant_refresh_token is the server's verdict on the refresh token
            // itself. The sibling invalid_grant* outcomes judge the authorization-code
            // grant and every other outcome says
            // nothing about the refresh token, so they all stay no-verdict failures.
            if (result is TokenIssueTokenResult.InvalidGrantRefreshToken)
            {
                return TokenRefreshResponse.Rejected(
                    "Refresh rejected: the server reported the refresh token invalid (invalid_grant_refresh_token).");
            }

            // Any other code is a business result of the token endpoint, but for the
            // request that waited on the refresh it is a failure: build the error a
            // common failure with the same body gets.
            return TokenRefreshResponse.Failure(ResponseParser.CommonFailure(
                ReadProblemStatus(result.RawResponse) ?? k_DeclaredOutcomeStatus, result.RawResponse));
        }

        /// <summary>
        /// ExpiresAt source: now + the response's
        /// <paramref name="expiresIn"/> (RFC 6749 §5.1 relative seconds). The JWT
        /// exp claim is only a fallback for a response that omits the field. Core
        /// stores the value without reading it, so an expiry neither source yields,
        /// or one past what <see cref="DateTimeOffset"/> holds (including a sum
        /// that overflows <c>long</c>), is null (unknown) rather than a reason to
        /// discard the freshly rotated tokens. An exp of 0 is also unknown, as it
        /// was when the expiry was Unix seconds and 0 meant unknown.
        /// </summary>
        internal static DateTimeOffset? ComputeExpiresAt(
            long expiresIn, string accessToken, Func<long> nowUnixSeconds)
        {
            long expiresAtSec;
            if (expiresIn <= 0)
            {
                if (!JwtExp.TryReadExp(accessToken, out expiresAtSec) || expiresAtSec == 0)
                {
                    return null;
                }
            }
            else
            {
                long now = nowUnixSeconds();
                if (expiresIn > long.MaxValue - now)
                {
                    return null;
                }

                expiresAtSec = now + expiresIn;
            }

            return expiresAtSec >= s_minUnixSeconds && expiresAtSec <= s_maxUnixSeconds
                ? DateTimeOffset.FromUnixTimeSeconds(expiresAtSec)
                : (DateTimeOffset?)null;
        }

        /// <summary>
        /// Reads the <c>status</c> member of a problem+json body. The result does not keep
        /// the HTTP status, and an Axyl problem body always repeats it there (RFC 9457
        /// §3.1.2). Returns <c>null</c> when the body has no integral status in the
        /// failure range, 400 to 599.
        /// </summary>
        private static int? ReadProblemStatus(string? body)
        {
            if (string.IsNullOrEmpty(body))
            {
                return null;
            }

            try
            {
                var reader = new JsonReader(body);
                if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject)
                {
                    return null;
                }

                while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
                {
                    string name = reader.ReadString();
                    if (!reader.Read())
                    {
                        return null;
                    }

                    if (name != "status")
                    {
                        reader.Skip();
                        continue;
                    }

                    return reader.TokenType == JsonTokenType.Number
                        ? AsHttpStatus(reader.ReadDouble())
                        : null;
                }
            }
            catch (JsonParseException)
            {
                // A malformed body carries no status to read.
            }

            return null;
        }

        private static int? AsHttpStatus(double status)
            => status >= 400 && status <= 599 && status == Math.Floor(status)
                ? (int)status
                : (int?)null;
    }
}
