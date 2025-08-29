using Microsoft.AspNetCore.Mvc;
using Microsoft.Identity.Client;
using AZF.InnerSource.DotnetApiStarter.API.Configuration.Settings;

namespace AZF.InnerSource.DotnetApiStarter.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TokenController : ControllerBase
    {
        private readonly ProjectSettings _projectSettings;

        public TokenController(ProjectSettings projectSettings)
        {
            _projectSettings = projectSettings;
        }

        // Endpoint to retrieve a bearer token from Azure AD
        [HttpPost("get-token")]
        public async Task<IActionResult> GetTokenAsync()
        {
            var tenantId = _projectSettings.Authentication.AzureAdTenantId;
            var clientId = _projectSettings.Authentication.AzureAdClientId;
            var clientSecret = _projectSettings.Authentication.AzureAdClientSecret;
            var audience = _projectSettings.Authentication.AzureAdAudience;
            //var scope = "api://{ClientId}/.default";
            var authority = $"{_projectSettings.Authentication.AzureAdInstance}{tenantId}/v2.0";

            // Build the confidential client application
            var cca = ConfidentialClientApplicationBuilder.Create(clientId)
                .WithClientSecret(clientSecret)
                .WithAuthority(new Uri(authority))
                .Build();

            // Request token using client credentials
            var result = await cca.AcquireTokenForClient(new[] { audience + "/.default" })
                .ExecuteAsync();

            // Return the access token
            return Ok(new { access_token = result.AccessToken });
        }
    }
}