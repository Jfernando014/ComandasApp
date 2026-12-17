using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ComandasApp.Domain.Entities;

namespace ComandasApp.Security
{
    public class StaffTokenService
    {
        private const string DefaultDevKey = "ComandasApp-Dev-Signing-Key-Change-In-Production-2026!";
        private static readonly TimeSpan DefaultTokenLifetime = TimeSpan.FromHours(12);

        private readonly byte[] _signingKey;

        public StaffTokenService(IConfiguration configuration)
        {
            var configuredKey = configuration["Security:SigningKey"];
            var secret = string.IsNullOrWhiteSpace(configuredKey) ? DefaultDevKey : configuredKey;
            _signingKey = SHA256.HashData(Encoding.UTF8.GetBytes(secret));
        }

        public (string Token, DateTime ExpiresAt) GenerateToken(StaffUser user)
        {
            var expiresAt = DateTime.UtcNow.Add(DefaultTokenLifetime);

            var headerJson = JsonSerializer.Serialize(new { alg = "HS256", typ = "JWT" });
            var payloadJson = JsonSerializer.Serialize(new TokenPayload
            {
                Sub = user.Id.ToString(),
                Name = user.Name,
                Role = user.Role.ToString(),
                Exp = new DateTimeOffset(expiresAt).ToUnixTimeSeconds()
            });

            var encodedHeader = Base64UrlEncode(Encoding.UTF8.GetBytes(headerJson));
            var encodedPayload = Base64UrlEncode(Encoding.UTF8.GetBytes(payloadJson));
            var signingInput = $"{encodedHeader}.{encodedPayload}";
            var signature = ComputeHmac(signingInput);

            return ($"{signingInput}.{Base64UrlEncode(signature)}", expiresAt);
        }

        public ClaimsPrincipal? ValidateToken(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
                return null;

            var parts = token.Split('.');
            if (parts.Length != 3)
                return null;

            try
            {
                var signingInput = $"{parts[0]}.{parts[1]}";
                var expectedSig = ComputeHmac(signingInput);
                var providedSig = Base64UrlDecode(parts[2]);

                if (expectedSig.Length != providedSig.Length ||
                    !CryptographicOperations.FixedTimeEquals(expectedSig, providedSig))
                {
                    return null;
                }

                var payloadBytes = Base64UrlDecode(parts[1]);
                var payload = JsonSerializer.Deserialize<TokenPayload>(payloadBytes);
                if (payload is null || string.IsNullOrWhiteSpace(payload.Sub))
                    return null;

                var nowUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                if (payload.Exp <= nowUnix)
                    return null;

                var claims = new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, payload.Sub),
                    new Claim(ClaimTypes.Name, payload.Name),
                    new Claim(ClaimTypes.Role, payload.Role)
                };

                var identity = new ClaimsIdentity(claims, authenticationType: "StaffBearer");
                return new ClaimsPrincipal(identity);
            }
            catch
            {
                return null;
            }
        }

        private byte[] ComputeHmac(string data)
        {
            using var hmac = new HMACSHA256(_signingKey);
            return hmac.ComputeHash(Encoding.UTF8.GetBytes(data));
        }

        private static string Base64UrlEncode(byte[] bytes) =>
            Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        private static byte[] Base64UrlDecode(string input)
        {
            var padded = input.Replace('-', '+').Replace('_', '/');
            switch (padded.Length % 4)
            {
                case 2: padded += "=="; break;
                case 3: padded += "="; break;
            }
            return Convert.FromBase64String(padded);
        }

        private class TokenPayload
        {
            public string Sub { get; set; } = string.Empty;
            public string Name { get; set; } = string.Empty;
            public string Role { get; set; } = string.Empty;
            public long Exp { get; set; }
        }
    }
}
