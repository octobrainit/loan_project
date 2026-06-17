using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Fundo.Applications.WebApi.Infrastructure.Authentication
{
    /// <summary>
    /// Configures JWT bearer authentication backed by a Keycloak realm.
    /// </summary>
    public static class KeycloakAuthenticationExtensions
    {
        public static IServiceCollection AddKeycloakJwtAuthentication(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            var authority = configuration["Keycloak:Authority"];
            var metadataAddress = configuration["Keycloak:MetadataAddress"];

            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.Authority = authority;
                    options.RequireHttpsMetadata = false;

                    // In Docker the browser reaches Keycloak at its public URL (localhost) while the API
                    // reaches it by its internal service name. When provided, fetch the OIDC metadata and
                    // signing keys over the internal address while still validating the public issuer that
                    // appears in the browser-issued tokens.
                    if (!string.IsNullOrWhiteSpace(metadataAddress))
                    {
                        options.MetadataAddress = metadataAddress;
                    }

                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        // Audience validation is intentionally disabled for this demo.
                        ValidateAudience = false,
                        ValidateIssuer = true,
                        ValidIssuer = authority,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true
                    };
                });

            return services;
        }
    }
}
