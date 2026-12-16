using Google.Apis.Auth;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Flows;
using Google.Apis.Auth.OAuth2.Responses;

namespace backend.Services
{
    public class GoogleAuthService
    {
        private readonly IConfiguration _configuration;

        public GoogleAuthService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task<GoogleJsonWebSignature.Payload?> GetUserFromCodeAsync(string code)
        {
            var clientId = _configuration["Google:ClientId"];

            var flow = new GoogleAuthorizationCodeFlow(new GoogleAuthorizationCodeFlow.Initializer
            {
                ClientSecrets = new ClientSecrets
                {
                    ClientId = clientId,
                    ClientSecret = _configuration["Google:ClientSecret"]
                }
            });

            try
            {
                var token = await flow.ExchangeCodeForTokenAsync("user", code, "postmessage", CancellationToken.None);

                var settings = new GoogleJsonWebSignature.ValidationSettings
                {
                    Audience = new[] { clientId }
                };
                var payload = await GoogleJsonWebSignature.ValidateAsync(token.IdToken, settings);

                return payload.EmailVerified ? payload : null;
            }
            catch (TokenResponseException)
            {
                return null;
            }
            catch (InvalidJwtException)
            {
                return null;
            }
        }
    }
}
