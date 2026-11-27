namespace XrmFileMigration.Services;

/// <summary>
/// Derives the plaintext AES passphrase from a phrase file.
/// Replicates KeyHelper.GeneratePlainTextKey() from SecurityService
/// without the DPAPI layer so the tool runs on any machine.
/// </summary>
public class XrmKeyService
{
    public string DeriveKeyFromPhraseFile(string phraseFilePath)
    {
        if (!File.Exists(phraseFilePath))
            throw new FileNotFoundException($"Phrase file not found: {phraseFilePath}");

        string[] lines = File.ReadAllLines(phraseFilePath);

        if (lines.Length < 10)
            throw new InvalidDataException(
                $"Phrase file must have at least 10 lines. Found {lines.Length} in: {phraseFilePath}");

        // Mirrors KeyHelper.GeneratePlainTextKey — picks middle word of lines at these indices
        return string.Join("-", new[]
        {
            GetSafeMiddleWord(lines, 1),
            GetSafeMiddleWord(lines, 3),
            GetSafeMiddleWord(lines, 7),
            GetSafeMiddleWord(lines, 9),
            GetSafeMiddleWord(lines, 2),
            GetSafeMiddleWord(lines, 9),
        });
    }

    private static string GetSafeMiddleWord(string[] items, int index)
    {
        if (index >= items.Length || string.IsNullOrWhiteSpace(items[index]))
            return string.Empty;

        string[] words = items[index].Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return words.Length >= 2 ? words[1] : words[0];
    }
}
