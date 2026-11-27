namespace XrmFileMigration.Models;

public class MigrationConfig
{
    public string ServerPhrasePath { get; set; } = string.Empty;
    public string InvalidFolder { get; set; } = string.Empty;
    public string BaseFolderPath { get; set; } = string.Empty;
    public string ModuleFolderPath { get; set; } = string.Empty;
    public string ClassicPhrasePath {  get; set; } = string.Empty;
    public string ClassicDecryptedFolderPath { get; set; } = string.Empty;
    public bool IsDeleteDecryptedFolderRequired { get; set; } =  false;

    public List<string> Validate()
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(ServerPhrasePath))
            errors.Add("SIT phrase file path is required.");
        else if (!File.Exists(ServerPhrasePath))
            errors.Add($"SIT phrase file not found: {ServerPhrasePath}");
        else if (!File.Exists(ClassicPhrasePath))
            errors.Add($"SIT phrase file not found: {ClassicPhrasePath}");

        return errors;
    }
}
