using System.Security.Cryptography;
using System.Text;

namespace Sleeptrack.Services
{
    /// <summary>Codes TOTP.</summary>
    public static class Totp
    {
        private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        public const int StepSeconds = 30;

        public static string GenerateSecret() => ToBase32(RandomNumberGenerator.GetBytes(20));

        public static long TimeStep(DateTime utcNow) => new DateTimeOffset(utcNow, TimeSpan.Zero).ToUnixTimeSeconds() / StepSeconds;

        public static string Code(string secret, long timeStep)
        {
            var counter = BitConverter.GetBytes(timeStep);
            if (BitConverter.IsLittleEndian)
            {
                Array.Reverse(counter);
            }

            using var hmac = new HMACSHA1(FromBase32(secret));
            var hash = hmac.ComputeHash(counter);
            var offset = hash[^1] & 0x0F;
            var binary = ((hash[offset] & 0x7F) << 24) | (hash[offset + 1] << 16) | (hash[offset + 2] << 8) | hash[offset + 3];
            return (binary % 1_000_000).ToString("D6");
        }

        public static long? Verify(string secret, string? code, DateTime utcNow, long lastUsedTimeStep)
        {
            var digits = new string((code ?? "").Where(char.IsDigit).ToArray());
            if (digits.Length != 6)
            {
                return null;
            }

            var now = TimeStep(utcNow);
            for (var step = now - 1; step <= now + 1; step++)
            {
                if (step > lastUsedTimeStep
                    && CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(Code(secret, step)), Encoding.ASCII.GetBytes(digits)))
                {
                    return step;
                }
            }

            return null;
        }

        public static string FormatKey(string secret) =>
            string.Join(' ', Enumerable.Range(0, (secret.Length + 3) / 4).Select(i => secret.Substring(i * 4, Math.Min(4, secret.Length - i * 4))));

        public static string AuthenticatorUri(string issuer, string email, string secret) =>
            $"otpauth://totp/{Uri.EscapeDataString(issuer)}:{Uri.EscapeDataString(email)}?secret={secret}&issuer={Uri.EscapeDataString(issuer)}&digits=6&period={StepSeconds}";

        public static string ToBase32(byte[] data)
        {
            var output = new StringBuilder();
            int buffer = 0, bits = 0;
            foreach (var b in data)
            {
                buffer = (buffer << 8) | b;
                bits += 8;
                while (bits >= 5)
                {
                    output.Append(Base32Alphabet[(buffer >> (bits - 5)) & 31]);
                    bits -= 5;
                }
            }

            if (bits > 0)
            {
                output.Append(Base32Alphabet[(buffer << (5 - bits)) & 31]);
            }

            return output.ToString();
        }

        public static byte[] FromBase32(string text)
        {
            var output = new List<byte>();
            int buffer = 0, bits = 0;
            foreach (var c in text.ToUpperInvariant())
            {
                var value = Base32Alphabet.IndexOf(c);
                if (value < 0)
                {
                    continue;
                }

                buffer = (buffer << 5) | value;
                bits += 5;
                if (bits >= 8)
                {
                    output.Add((byte)((buffer >> (bits - 8)) & 0xFF));
                    bits -= 8;
                }
            }

            return output.ToArray();
        }
    }
}
