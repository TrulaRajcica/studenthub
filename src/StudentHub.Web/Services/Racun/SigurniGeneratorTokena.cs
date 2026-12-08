using System.Security.Cryptography;
using System.Text;

namespace StudentHub.Web.Services.Racun;

/// <summary>256 bita iz kriptografskog generatora; u bazi ostaje SHA-256 sazetak (64 hex znaka).</summary>
public class SigurniGeneratorTokena : IGeneratorTokena
{
    public string NoviToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');   // base64url: bez znakova koji smetaju u URL-u

    public string Sazmi(string token) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
