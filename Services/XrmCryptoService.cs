using System.Security.Cryptography;

namespace XrmFileMigration.Services;

/// <summary>
/// AES-256 file encrypt/decrypt.
/// Identical algorithm to CryptoManager.EncryptFileAsync / DecryptFileAsync in SecurityService.
/// Salt matches CryptoManager.GetSalt() — "Ivan Medvedev" bytes.
/// Key and IV are both derived from a single Rfc2898DeriveBytes call (32 + 16 bytes).
/// </summary>
public class XrmCryptoService
{
    private static readonly byte[] Salt =
        { 0x49, 0x76, 0x61, 0x6e, 0x20, 0x4d, 0x65, 0x64, 0x76, 0x65, 0x64, 0x65, 0x76 };

    private const int Iterations = 100_000;
    private const int BufferSize = 81_920; // 80 KB — larger than source (4 KB) for throughput

    public async Task DecryptFileAsync(
        string encryptedFilePath,
        string outputFilePath,
        string passphrase,
        CancellationToken ct = default)
    {
        using Aes aes = Aes.Create();
        (aes.Key, aes.IV) = DeriveKeyAndIv(passphrase);

        await using var fsInput = new FileStream(encryptedFilePath, FileMode.Open, FileAccess.Read, FileShare.Read, BufferSize, useAsync: true);
        await using var cs = new CryptoStream(fsInput, aes.CreateDecryptor(), CryptoStreamMode.Read);
        await using var fsOutput = new FileStream(outputFilePath, FileMode.Create, FileAccess.Write, FileShare.None, BufferSize, useAsync: true);

        await cs.CopyToAsync(fsOutput, BufferSize, ct);
    }

    public async Task EncryptFileAsync(
        string inputFilePath,
        string outputFilePath,
        string serverDecryptedKey,
        CancellationToken ct = default)
    {
        using Aes aes = Aes.Create();
        (aes.Key, aes.IV) = DeriveKeyAndIv(serverDecryptedKey);

        await using var fsOutput = new FileStream(outputFilePath, FileMode.Create, FileAccess.Write, FileShare.None, BufferSize, useAsync: true);
        await using var cs = new CryptoStream(fsOutput, aes.CreateEncryptor(), CryptoStreamMode.Write);
        await using var fsInput = new FileStream(inputFilePath, FileMode.Open, FileAccess.Read, FileShare.Read, BufferSize, useAsync: true);

        await fsInput.CopyToAsync(cs, BufferSize, ct);
    }

    private static (byte[] key, byte[] iv) DeriveKeyAndIv(string serverDecryptedKey)
    {
        using var pdb = new Rfc2898DeriveBytes(serverDecryptedKey, Salt, Iterations, HashAlgorithmName.SHA256);
        return (pdb.GetBytes(32), pdb.GetBytes(16));
    }

    public async Task DecryptClassicFileAsync(
    string encryptedFilePath,
    string outputFilePath,
    string passphrase,
    CancellationToken ct = default)
    {
        using Aes aes = Aes.Create();
        (aes.Key, aes.IV) = DeriveKeyAndIvClassic(passphrase);

        await using var fsInput = new FileStream(encryptedFilePath, FileMode.Open, FileAccess.Read, FileShare.Read, BufferSize, useAsync: true);
        await using var cs = new CryptoStream(fsInput, aes.CreateDecryptor(), CryptoStreamMode.Read);
        await using var fsOutput = new FileStream(outputFilePath, FileMode.Create, FileAccess.Write, FileShare.None, BufferSize, useAsync: true);

        await cs.CopyToAsync(fsOutput, BufferSize, ct);
    }


    private static (byte[] key, byte[] iv) DeriveKeyAndIvClassic(string serverDecryptedKey)
    {
        using var pdb = new Rfc2898DeriveBytes(serverDecryptedKey, Salt);
        return (pdb.GetBytes(32), pdb.GetBytes(16));
    }
}
