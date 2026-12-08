using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kalamak.API.Controllers;

[ApiController]
[Route("api/v1/notifications/whatsapp")]
[AllowAnonymous]
public sealed class WhatsAppWebhookController : ControllerBase
{
    private readonly IConfiguration _configuration;
    public WhatsAppWebhookController(IConfiguration configuration) => _configuration = configuration;

    [HttpGet("webhook")]
    public IActionResult Verify([FromQuery(Name = "hub.mode")] string? mode,
        [FromQuery(Name = "hub.verify_token")] string? token,
        [FromQuery(Name = "hub.challenge")] string? challenge)
    {
        var expected = _configuration["WhatsApp:WebhookVerifyToken"];
        return mode == "subscribe" &&
               !string.IsNullOrWhiteSpace(expected) &&
               string.Equals(token, expected, StringComparison.Ordinal)
            ? Ok(challenge)
            : Unauthorized();
    }

    [HttpPost("webhook")]
    public async Task<IActionResult> Callback(CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(Request.Body);
        var body = await reader.ReadToEndAsync(cancellationToken);
        var secret = _configuration["WhatsApp:AppSecret"];
        if (string.IsNullOrWhiteSpace(secret))
            return Unauthorized();

        var signature = Request.Headers["X-Hub-Signature-256"].ToString();
        if (!signature.StartsWith("sha256=", StringComparison.OrdinalIgnoreCase))
            return Unauthorized();

        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var hash = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(body))).ToLowerInvariant();
        var supplied = signature["sha256=".Length..].ToLowerInvariant();
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(hash),
            Encoding.UTF8.GetBytes(supplied))
            ? NoContent()
            : Unauthorized();
    }
}
