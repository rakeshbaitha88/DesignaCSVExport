using System.Security.Cryptography;
using System.Text;
namespace OSEL.BackgroundServices.Helper
{
    public static class EncryptionHelper
    {
        private static readonly string encryptionKey = "12345678901234567890123456789012";

        public static string Encrypt(string plainText)
        {
            if(string.IsNullOrEmpty(plainText))
                return plainText;

            using (var aes = Aes.Create())
            {
                aes.Key = Encoding.UTF8.GetBytes(encryptionKey);
                aes.IV = new byte[16];
                using (var encryptor = aes.CreateEncryptor(aes.Key, aes.IV))
                {
                    byte[] buffer = Encoding.UTF8.GetBytes(plainText);
                    return Convert.ToBase64String(encryptor.TransformFinalBlock(buffer, 0, buffer.Length));
                }
            }
        }

        public static string Decrypt(string encryptedText)
        {
            if (string.IsNullOrEmpty(encryptedText))
                return encryptedText;

            using (var aes = Aes.Create())
            {
                aes.Key = Encoding.UTF8.GetBytes(encryptionKey);
                aes.IV = new byte[16]; // Ensure this matches what you used during encryption
                using (var decryptor = aes.CreateDecryptor(aes.Key, aes.IV))
                {
                    byte[] buffer = Convert.FromBase64String(encryptedText);
                    return Encoding.UTF8.GetString(decryptor.TransformFinalBlock(buffer, 0, buffer.Length));
                }
            }
        }
    }
}
