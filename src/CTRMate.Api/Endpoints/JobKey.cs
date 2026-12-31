using System.Security.Cryptography;
using System.Text;

namespace CTRMate.Api.Endpoints;

/// <summary>Checks the <c>X-Job-Key</c> header against <c>Jobs:Key</c>. No key configured means no access.</summary>
internal static class JobKey
{
    public const string Header = "X-Job-Key";

    public static bool IsValid(HttpRequest request, IConfiguration configuration)
    {
        var expected = configuration["Jobs:Key"];
        if (string.IsNullOrEmpty(expected) || !request.Headers.TryGetValue(Header, out var given))
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(given.ToString()));
    }
}
