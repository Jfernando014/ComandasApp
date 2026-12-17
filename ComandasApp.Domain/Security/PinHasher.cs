using System.Security.Cryptography;
using System.Text;
using ComandasApp.Domain.Common.Exceptions;

namespace ComandasApp.Domain.Security
{
    public static class PinHasher
    {
        private const int Iterations = 100_000;
        private const int KeyLength = 32;
        private const int SaltLength = 16;

        public static void ValidatePinFormat(string pin)
        {
            if (string.IsNullOrWhiteSpace(pin))
                throw new DomainException("El PIN es obligatorio.");

            var trimmed = pin.Trim();
            if (trimmed.Length < 4 || trimmed.Length > 6 || !trimmed.All(char.IsDigit))
                throw new DomainException("El PIN debe contener entre 4 y 6 dígitos numéricos.");
        }

        public static (string Hash, string Salt) HashPin(string pin)
        {
            ValidatePinFormat(pin);

            var saltBytes = RandomNumberGenerator.GetBytes(SaltLength);
            var hashBytes = Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes(pin.Trim()),
                saltBytes,
                Iterations,
                HashAlgorithmName.SHA256,
                KeyLength);

            return (Convert.ToBase64String(hashBytes), Convert.ToBase64String(saltBytes));
        }

        public static bool VerifyPin(string pin, string storedHash, string storedSalt)
        {
            if (string.IsNullOrWhiteSpace(pin) || string.IsNullOrWhiteSpace(storedHash) || string.IsNullOrWhiteSpace(storedSalt))
                return false;

            try
            {
                var saltBytes = Convert.FromBase64String(storedSalt);
                var expectedBytes = Convert.FromBase64String(storedHash);

                var actualBytes = Rfc2898DeriveBytes.Pbkdf2(
                    Encoding.UTF8.GetBytes(pin.Trim()),
                    saltBytes,
                    Iterations,
                    HashAlgorithmName.SHA256,
                    expectedBytes.Length);

                return CryptographicOperations.FixedTimeEquals(actualBytes, expectedBytes);
            }
            catch (FormatException)
            {
                return false;
            }
        }
    }
}
