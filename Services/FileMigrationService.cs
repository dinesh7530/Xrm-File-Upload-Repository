using System.Security.Cryptography;
using XrmFileMigration.Logger;

namespace XrmFileMigration.Services;

public class FileMigrationService
{
    private const string EncryptedMarker = "_XRMENC";

    private readonly string _sitKey;
    private readonly string _uatKey;
    private readonly XrmCryptoService _crypto = new();

    public FileMigrationService(string sitKey, string uatKey)
    {
        _sitKey = sitKey;
        _uatKey = uatKey;
    }

    public async Task MigrateAsync(
        string sourceFolder,
        string destinationFolder,
        string tempFolder,
        bool dryRun = false,
        CancellationToken ct = default)
    {
        Directory.CreateDirectory(destinationFolder);
        Directory.CreateDirectory(tempFolder);

        var allFiles = Directory.GetFiles(sourceFolder, "*", SearchOption.AllDirectories);
        var encryptedFiles = allFiles
            .Where(f => Path.GetFileName(f).Contains(EncryptedMarker, StringComparison.OrdinalIgnoreCase))
            .OrderBy(f => f)
            .ToList();

        int total = encryptedFiles.Count;
        Console.WriteLine($"[INFO] Found {total} encrypted file(s) under: {sourceFolder}");
        Console.WriteLine();

        int success = 0, skipped = 0, failed = 0;
        var failedFiles = new List<(string File, string Reason)>();

        for (int i = 0; i < total; i++)
        {
            ct.ThrowIfCancellationRequested();

            string sourceFile = encryptedFiles[i];
            string relativePath = Path.GetRelativePath(sourceFolder, sourceFile);
            string destFile = Path.Combine(destinationFolder, relativePath);
            string tempFile = Path.Combine(tempFolder, $"{Guid.NewGuid()}_{Path.GetFileName(sourceFile)}_dec");

            Console.Write($"  [{i + 1,4}/{total}] {relativePath} ... ");

            if (dryRun)
            {
                WriteColored("[DRY-RUN]", ConsoleColor.Cyan);
                skipped++;
                continue;
            }

            if (File.Exists(destFile))
            {
                WriteColored("[SKIPPED — destination exists]", ConsoleColor.Yellow);
                skipped++;
                continue;
            }

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(destFile)!);

                // Decrypt with SIT key → temp plain file
                await _crypto.DecryptFileAsync(sourceFile, tempFile, _sitKey, ct);

                // Re-encrypt with UAT key → destination (same relative path & filename)
                await _crypto.EncryptFileAsync(tempFile, destFile, _uatKey, ct);

                WriteColored("[OK]", ConsoleColor.Green);
                success++;
            }
            catch (CryptographicException ex)
            {
                ErrorLogger.LogError($"Re-encrypting file '{relativePath}'", ex);
                WriteColored($"[FAILED — bad key or corrupt file] {ex.Message}", ConsoleColor.Red);
                SafeDelete(destFile);
                failedFiles.Add((relativePath, $"Crypto error: {ex.Message}"));
                failed++;
            }
            catch (Exception ex)
            {
                ErrorLogger.LogError($"Re-encrypting file '{relativePath}'", ex);
                WriteColored($"[FAILED] {ex.Message}", ConsoleColor.Red);
                SafeDelete(destFile);
                failedFiles.Add((relativePath, ex.Message));
                failed++;
            }
            finally
            {
                SafeDelete(tempFile);
            }
        }

        SafeDeleteDirectory(tempFolder);

        PrintSummary(total, success, skipped, failed, failedFiles);
    }

    private static void PrintSummary(
        int total,
        int success,
        int skipped,
        int failed,
        List<(string File, string Reason)> failedFiles)
    {
        Console.WriteLine();
        Console.WriteLine("  ┌────────────────────────────────────────┐");
        Console.WriteLine("  │           Migration Summary             │");
        Console.WriteLine("  ├────────────────────────────────────────┤");
        Console.WriteLine($"  │  Total files   : {total,-23}│");
        WriteColoredLine($"  │  Succeeded     : {success,-23}│", success > 0 ? ConsoleColor.Green : ConsoleColor.White);
        WriteColoredLine($"  │  Skipped       : {skipped,-23}│", skipped > 0 ? ConsoleColor.Yellow : ConsoleColor.White);
        WriteColoredLine($"  │  Failed        : {failed,-23}│", failed > 0 ? ConsoleColor.Red : ConsoleColor.White);
        Console.WriteLine("  └────────────────────────────────────────┘");

        if (failedFiles.Count > 0)
        {
            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("  Failed files:");
            foreach (var (file, reason) in failedFiles)
                Console.WriteLine($"    • {file}");
            Console.ResetColor();
        }
    }

    private static void SafeDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); }
        catch (Exception ex) { ErrorLogger.LogError($"Best-effort cleanup of file '{path}'", ex); }
    }


    private static void SafeDeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path) && !Directory.EnumerateFileSystemEntries(path).Any())
                Directory.Delete(path);
        }
        catch (Exception ex) { ErrorLogger.LogError($"Best-effort cleanup of directory '{path}'", ex); }
    }

    private static void WriteColored(string text, ConsoleColor color)
    {
        Console.ForegroundColor = color;
        Console.WriteLine(text);
        Console.ResetColor();
    }

    private static void WriteColoredLine(string text, ConsoleColor color)
    {
        Console.ForegroundColor = color;
        Console.WriteLine(text);
        Console.ResetColor();
    }
}
