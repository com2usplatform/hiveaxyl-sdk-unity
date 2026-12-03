// Copyright (c) Com2uS Platform Corp. All rights reserved.

#nullable enable

using System;
using Hive.Axyl.Core;

namespace Hive.Axyl.Auth
{
    public static partial class TokenRegistration
    {
        // Registering Token also sets the token refresh handler, on the host Token was
        // registered with. Core builds it only when automatic refresh is on.
        static partial void OnRegistered(IHiveBuilder builder, string baseUrl)
        {
            builder.SetTokenRefreshHandler(r => CreateRefreshHandler(r, baseUrl));
        }

        private static ITokenRefreshHandler CreateRefreshHandler(IResolver resolver, string baseUrl)
        {
            var clientId = resolver.Resolve<CoreConfig>().Auth.OAuthClientId;
            if (string.IsNullOrWhiteSpace(clientId))
            {
                throw new InvalidOperationException(
                    "Automatic token refresh needs an OAuth client id. Set it with " +
                    "CoreConfigBuilder.SetOAuthClientId, or turn automatic refresh off with " +
                    "SetAutoRefresh(false).");
            }

            // The refresh-safe transport carries no session token and never re-enters
            // the 401 refresh gate.
            var tokenService = new TokenService(resolver.Resolve<IRefreshTransport>(), baseUrl);
            return new AuthTokenRefreshHandler(tokenService, clientId);
        }
    }
}
