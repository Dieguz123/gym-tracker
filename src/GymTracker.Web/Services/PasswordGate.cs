using System.Security.Cryptography;
using System.Text;

namespace GymTracker.Web.Services;

/// <summary>
/// App personale con un solo utente: l'accesso è protetto da un'unica password, letta dalla configurazione
/// (variabile d'ambiente <c>Auth__Password</c> in produzione).
/// </summary>
public static class PasswordGate
{
    public const string ConfigKey = "Auth:Password";

    /// <summary>
    /// Confronto a tempo costante: si confrontano gli hash SHA-256, che hanno sempre la stessa lunghezza,
    /// così il tempo di risposta non rivela quanti caratteri iniziali sono giusti.
    /// </summary>
    public static bool Verify(string? configured, string? attempt)
    {
        if (string.IsNullOrEmpty(configured) || string.IsNullOrEmpty(attempt))
            return false;

        var expected = SHA256.HashData(Encoding.UTF8.GetBytes(configured));
        var actual = SHA256.HashData(Encoding.UTF8.GetBytes(attempt));
        return CryptographicOperations.FixedTimeEquals(expected, actual);
    }
}
