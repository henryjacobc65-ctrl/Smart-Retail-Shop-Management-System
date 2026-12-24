using System.Security.Cryptography;

namespace SmartRetail.Services
{
    /// <summary>
    /// Simple PBKDF2 password hasher using only built-in .NET (no extra package).
    /// Format: base64(salt) + "." + iterations + "." + base64(hash)
    /// </summary>
    public static class PasswordHasher
    {
        private const int SaltSize = 16;   // 128-bit salt
        private const int HashSize = 32;   // 256-bit hash
        private const int Iterations = 100_000;

        public static string Hash(string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashSize);
            return $"{Convert.ToBase64String(salt)}.{Iterations}.{Convert.ToBase64String(hash)}";
        }

        public static bool Verify(string password, string stored)
        {
            try
            {
                var parts = stored.Split('.');
                if (parts.Length != 3) return false;
                byte[] salt = Convert.FromBase64String(parts[0]);
                int iters = int.Parse(parts[1]);
                byte[] expected = Convert.FromBase64String(parts[2]);
                byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iters, HashAlgorithmName.SHA256, expected.Length);
                return CryptographicOperations.FixedTimeEquals(actual, expected);
            }
            catch { return false; } // never leak *why* it failed
        }
    }
}
