using XrmFileMigration.Helpers;
using XrmFileMigration.Logger;
using XrmFileMigration.Models;

namespace XrmFileMigration.Services
{
    public class ClassicFileDecryptionService
    {
        private const string FileSuffix = "_XRMENC";
        private readonly XrmCryptoService _crypto = new();

        #region Commented Code
        //public async Task DecryptClassicDocumentsAsync(List<ClassicDocumentsData> documents, string encryptedSourceFolder, string decryptedOutputFolder, string classicDecryptedKey, bool dryRun)
        //{
        //    if (documents.Count == 0)
        //    {
        //        return;
        //    }

        //    if (!dryRun)
        //    {
        //        DirectoryHelper.CreateDirectory(decryptedOutputFolder);
        //    }

        //    foreach (var document in documents)
        //    {
        //        string encryptedFilePath = Path.Combine(encryptedSourceFolder, document.DocumentName + FileSuffix);
        //        string decryptedFilePath = Path.Combine(decryptedOutputFolder, document.DocumentName);

        //        if (!File.Exists(encryptedFilePath))
        //        {
        //            // Fallback: file may already be unencrypted (no suffix) - copy as-is without decryption
        //            string plainFilePath = Path.Combine(encryptedSourceFolder, document.DocumentName + document.FileExt);
        //            string plainFilePathWithoutExt = Path.Combine(encryptedSourceFolder, document.DocumentName);

        //            if (!File.Exists(plainFilePath))
        //            {
        //                Console.ForegroundColor = ConsoleColor.Red;
        //                Console.WriteLine($"[DECRYPT SKIPPED] {document.DocumentName} -> {plainFilePath}: Source file not found (with or without suffix): {encryptedFilePath}");
        //                Console.ResetColor();

        //            }

        //            if (!File.Exists(plainFilePathWithoutExt)) 
        //            {
        //                Console.ForegroundColor = ConsoleColor.Red;
        //                Console.WriteLine($"[DECRYPT SKIPPED] {document.DocumentName} -> {plainFilePathWithoutExt}: Source file not found (with or without suffix): {encryptedFilePath}");
        //                Console.ResetColor();
        //                continue;
        //            }


        //            if (dryRun)
        //            {
        //                Console.WriteLine($"[DRY-RUN] Would copy non-encrypted file (no decryption needed): {plainFilePath} -> {decryptedFilePath}");
        //                continue;
        //            }

        //            try
        //            {
        //                if (!string.Equals(Path.GetFullPath(plainFilePath), Path.GetFullPath(decryptedFilePath), StringComparison.OrdinalIgnoreCase))
        //                {
        //                    File.Copy(plainFilePath, decryptedFilePath, overwrite: true);
        //                }
        //                Console.ForegroundColor = ConsoleColor.Green;
        //                Console.WriteLine($"[COPIED - NO DECRYPT] {plainFilePath} -> {decryptedFilePath}");
        //                Console.ResetColor();
        //            }
        //            catch (Exception ex)
        //            {
        //                ErrorLogger.LogError($"Copying non-encrypted classic document '{document.DocumentName}'", ex);
        //                Console.ForegroundColor = ConsoleColor.Red;
        //                Console.WriteLine($"[COPY FAILED] {document.DocumentName}: {ex.Message}");
        //                Console.ResetColor();
        //            }
        //            continue;
        //        }

        //        if (dryRun)
        //        {
        //            Console.WriteLine($"[DRY-RUN] Would decrypt classic file: {encryptedFilePath} -> {decryptedFilePath}");
        //            continue;
        //        }

        //        try
        //        {
        //            await _crypto.DecryptClassicFileAsync(encryptedFilePath, decryptedFilePath, classicDecryptedKey);
        //            Console.ForegroundColor = ConsoleColor.Green;
        //            Console.WriteLine($"[DECRYPTED] {encryptedFilePath} -> {decryptedFilePath}");
        //            Console.ResetColor();
        //        }
        //        catch (Exception ex)
        //        {
        //            ErrorLogger.LogError($"Decrypting classic document '{document.DocumentName}'", ex);
        //            Console.ForegroundColor = ConsoleColor.Red;
        //            Console.WriteLine($"[DECRYPT FAILED] {document.DocumentName}: {ex.Message}");
        //            Console.ResetColor();
        //        }
        //    }
        //}
        #endregion

        public async Task DecryptClassicDocumentsAsync(
            List<ClassicDocumentsData> documents,
            string encryptedSourceFolder,
            string decryptedOutputFolder,
            string classicDecryptedKey,
            bool dryRun)
        {
            if (documents == null || documents.Count == 0)
                return;

            if (!dryRun)
            {
                DirectoryHelper.CreateDirectory(decryptedOutputFolder);
            }

            foreach (var document in documents)
            {
                string encryptedFilePath = Path.Combine(encryptedSourceFolder, document.DocumentName + FileSuffix);
                string decryptedFilePath = Path.Combine(decryptedOutputFolder, document.DocumentName);

                // Case 1: Encrypted file exists
                if (File.Exists(encryptedFilePath))
                {
                    if (dryRun)
                    {
                        Console.WriteLine($"[DRY-RUN] Would decrypt: {encryptedFilePath} -> {decryptedFilePath}");
                        continue;
                    }

                    try
                    {
                        await _crypto.DecryptClassicFileAsync(encryptedFilePath, decryptedFilePath, classicDecryptedKey);

                        Console.ForegroundColor = ConsoleColor.Green;
                        Console.WriteLine($"[DECRYPTED] {encryptedFilePath} -> {decryptedFilePath}");
                        Console.ResetColor();
                    }
                    catch (Exception ex)
                    {
                        ErrorLogger.LogError($"Decrypting classic document '{document.DocumentName}'", ex);

                        Console.ForegroundColor = ConsoleColor.Red;
                        Console.WriteLine($"[DECRYPT FAILED] {document.DocumentName}: {ex.Message}");
                        Console.ResetColor();
                    }
                    continue;
                }

                // Case 2: Encrypted file not found - check for an unencrypted file
                string plainFilePath = Path.Combine(encryptedSourceFolder, document.DocumentName + document.FileExt);
                string plainFilePathWithoutExt = Path.Combine(encryptedSourceFolder, document.DocumentName);

                // Select the existing unencrypted file
                string? sourceFilePath = File.Exists(plainFilePath) ? plainFilePath : File.Exists(plainFilePathWithoutExt) ? plainFilePathWithoutExt : null;

                // Case 3: Neither encrypted nor unencrypted file exists
                if (string.IsNullOrWhiteSpace(sourceFilePath))
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"[DECRYPT SKIPPED] {document.DocumentName}: Source file not found. " + $"Checked: {encryptedFilePath}, {plainFilePath}, {plainFilePathWithoutExt}");
                    Console.ResetColor();
                    continue;
                }

                // Case 4: Unencrypted file found - copy without decryption
                if (dryRun)
                {
                    Console.WriteLine($"[DRY-RUN] Would copy without decryption: {sourceFilePath} -> {decryptedFilePath}");
                    continue;
                }

                try
                {
                    if (!string.Equals(Path.GetFullPath(sourceFilePath), Path.GetFullPath(decryptedFilePath), StringComparison.OrdinalIgnoreCase))
                    {
                        File.Copy(sourceFilePath, decryptedFilePath, overwrite: true);
                    }

                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine($"[COPIED - NO DECRYPT] {sourceFilePath} -> {decryptedFilePath}");
                    Console.ResetColor();
                }
                catch (Exception ex)
                {
                    ErrorLogger.LogError($"Copying non-encrypted classic document '{document.DocumentName}'", ex);
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"[COPY FAILED] {document.DocumentName}: {ex.Message}");
                    Console.ResetColor();
                }
            }
        }
    }
}
