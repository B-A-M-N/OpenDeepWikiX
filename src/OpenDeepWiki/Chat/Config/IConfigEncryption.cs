namespace OpenDeepWiki.Chat.Config;

/// <summary>
/// Configure encryption service interface
/// </summary>
public interface IConfigEncryption
{
    /// <summary>
    /// Encrypt configuration data
    /// </summary>
    /// <param name="plainText">Plaintext data</param>
    /// <returns>Encrypted data</returns>
    string Encrypt(string plainText);
    
    /// <summary>
    /// Decrypt configuration data
    /// </summary>
    /// <param name="cipherText">Encrypt data</param>
    /// <returns>Plaintext after decryption</returns>
    string Decrypt(string cipherText);
    
    /// <summary>
    /// Check if data is encrypted
    /// </summary>
    /// <param name="data">Data</param>
    /// <returns>Whether it is encrypted</returns>
    bool IsEncrypted(string data);
}
