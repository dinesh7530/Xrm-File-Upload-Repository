using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Diagnostics;
using XrmFileMigration.Logger;
using XrmFileMigration.Models;
using XrmFileMigration.Services;

Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("╔══════════════════════════════════════════════════╗");
Console.WriteLine("║        XRM File Migration Tool  v1.0             ║");
Console.WriteLine("║     SIT → UAT File Re-encryption Utility         ║");
Console.WriteLine("╚══════════════════════════════════════════════════╝");
Console.ResetColor();
Console.WriteLine();

// ── Flags ────────────────────────────────────────────────────────────────────
bool dryRun = args.Contains("--dry-run", StringComparer.OrdinalIgnoreCase);
if (dryRun)
{
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine("  [DRY-RUN MODE] No files will be written.\n");
    Console.ResetColor();
}

// ── Load appsettings.json ────────────────────────────────────────────────────
var configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: true)
    .Build();

var dbConnectionSetting = configuration.GetSection("ConnectionString").Get<DatabaseConnectionConfiguration>() ?? new DatabaseConnectionConfiguration();

Console.WriteLine("  Configure database connection string");
Console.WriteLine();

dbConnectionSetting.ServerName = Resolve(dbConnectionSetting.ServerName, "Please Enter Server Name");
dbConnectionSetting.DatabaseName = Resolve(dbConnectionSetting.DatabaseName, "Please Enter Database Name");

if (UseSqlAuthentication())
{
    dbConnectionSetting.UserId = Resolve(dbConnectionSetting.UserId, "Please Enter UserId");
    dbConnectionSetting.Password = Resolve(dbConnectionSetting.Password, "Please Enter Password");
}
else
{
    dbConnectionSetting.UserId = string.Empty;
    dbConnectionSetting.Password = string.Empty;
}

Console.WriteLine();
var connectionString = GetConnectionString(dbConnectionSetting.DatabaseName, dbConnectionSetting.ServerName, dbConnectionSetting.UserId, dbConnectionSetting.Password);
Console.WriteLine("Checking database connection...");
Console.ResetColor();
var (isDatabaseConnected, databaseConnectionError) = await CheckDatabaseConnectionAsync(connectionString);
if (!isDatabaseConnected)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"Database connection failed: {databaseConnectionError}");
    Console.ResetColor();
    ExitWithPause(1);
    return;
}

Console.ForegroundColor = ConsoleColor.Green;
Console.WriteLine("Database Connected Successfully");
Console.ResetColor();

Console.WriteLine();
Console.ForegroundColor = ConsoleColor.Green;
Console.WriteLine("Checking required database objects..."); 
await CreateOrAlterDatabaseObjects.EnsureDatabaseObjectsAsync(connectionString);


var settings = configuration.GetSection("Migration").Get<MigrationConfig>() ?? new MigrationConfig();

Console.WriteLine("  Configure paths (leave blank to use value from appsettings.json):");
Console.WriteLine();

settings.ServerPhrasePath = Resolve(settings.ServerPhrasePath,
    "SIT phrase-data.txt path (e.g. D:\\XRM_Assets\\Data\\phrase-data.txt)");

settings.ClassicPhrasePath = Resolve(settings.ClassicPhrasePath,
    "SIT phrase-data.txt path (e.g. D:\\XRM_Assets\\Data\\phrase-data.txt)");

settings.InvalidFolder = Resolve(settings.InvalidFolder,
    "Invalid file folder");

settings.BaseFolderPath = Resolve(settings.BaseFolderPath,
    "Base Folder Path");

settings.ModuleFolderPath = Resolve(settings.ModuleFolderPath,
    "Module Folder Path");

settings.ClassicDecryptedFolderPath = Resolve(settings.ClassicDecryptedFolderPath,
    "Classic Decrypted Folder Path");

Console.WriteLine();

Console.WriteLine("Deriving encryption keys from phrase files...");
var keyService = new XrmKeyService();

string serverDecryptedKey;
string classicDecryptedKey;
try
{
    serverDecryptedKey = keyService.DeriveKeyFromPhraseFile(settings.ServerPhrasePath);
    classicDecryptedKey = keyService.DeriveKeyFromPhraseFile(settings.ClassicPhrasePath);
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("  [OK] Server key derived.");
    Console.ResetColor();
}
catch (Exception ex)
{
    ErrorLogger.LogError("Deriving encryption keys from phrase files", ex);
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"  [ERROR] Cannot derive Server key: {ex.Message}");
    Console.ResetColor();
    ExitWithPause(1);
    return;
}
Console.WriteLine();
Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("Loading document upload configurations from dm.DocumentUploadConfigurations...");
Console.ResetColor();

var configurationService = new DocumentUploadConfigurationService(connectionString);
var configurations = await configurationService.GetAllConfigurationsAsync();

if (configurations.Count == 0)
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("No document upload configurations found.");
    Console.ResetColor();
}

var decryptionService = new ClassicFileDecryptionService();

foreach (var config in configurations)
{
    Console.WriteLine();
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine("========================================");
    Console.WriteLine("Document Upload");
    Console.WriteLine("========================================");
    Console.ResetColor();

    Console.WriteLine($"Workflow Id : {config.WorkflowId}");
    Console.WriteLine($"DMS Id      : {config.DmsId}");
    Console.WriteLine($"DocumentPath: {config.DocumentPath}");
    Console.WriteLine();

    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("Starting document migration...");
    Console.ResetColor();

    var stopwatch = Stopwatch.StartNew();

    var validationService = new FileValidationService(connectionString);
    var classicDocuments = await validationService.GetClassicDocumentsDataAsync(config.WorkflowId, config.DmsId);

    Console.WriteLine();
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("Decrypting classic documents...");
    Console.ResetColor();

    await decryptionService.DecryptClassicDocumentsAsync(
        classicDocuments,
        config.DocumentPath,
        settings.ClassicDecryptedFolderPath,
        classicDecryptedKey,
        dryRun);

    var validationResponse = await validationService.ValidateFile(config.WorkflowId, config.DmsId, settings.ClassicDecryptedFolderPath, settings.InvalidFolder, dryRun);

    Console.WriteLine();
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("Validation Completed");
    Console.ResetColor();

    Console.WriteLine($"Valid Files   : {validationResponse.SuccessFiles.Count}");
    Console.WriteLine($"Invalid Files : {validationResponse.FailedFiles.Count}");
    Console.WriteLine();

    if (validationResponse.FailedFiles.Any())
    {
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("Updating Validation Failed Records Remark");
        Console.ResetColor();

        var updateRecordService = new UploadDmsAndUpdateStatusService(connectionString);
        await updateRecordService.UpdateRemarks(validationResponse.FailedFiles);

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("Validation Failed Records Remark Updated Successfully");
        Console.ResetColor();
    }

    if (validationResponse.SuccessFiles.Any())
    {
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("Uploading files...");
        Console.ResetColor();

        var fileUploadService = new FileUploader(connectionString);

        await fileUploadService.UploadSuccessfulDocumentsAsync(
            validationResponse.SuccessFiles,
            settings.ClassicDecryptedFolderPath,
            Path.Combine(settings.BaseFolderPath, settings.ModuleFolderPath),
            serverDecryptedKey,
            dryRun);
    }

    stopwatch.Stop();

    int totalFileCount = validationResponse.SuccessFiles.Count + validationResponse.FailedFiles.Count;

    if (dryRun)
    {
        Console.WriteLine($"[DRY-RUN] Would mark configuration Id={config.Id} as processed (Total={totalFileCount}, Success={validationResponse.SuccessFiles.Count}, Failed={validationResponse.FailedFiles.Count}).");
    }
    else
    {
        await configurationService.MarkConfigurationProcessedAsync(
            config.Id,
            totalFileCount,
            validationResponse.SuccessFiles.Count,
            validationResponse.FailedFiles.Count);
    }

    ExcelLogger.Log(
    config.WorkflowId,
    config.DmsId,
    totalFileCount,
    validationResponse.SuccessFiles.Count,
    validationResponse.FailedFiles.Count,
    stopwatch.Elapsed);
    Console.WriteLine();
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("========================================");
    Console.WriteLine("Document Upload Completed");
    Console.WriteLine("========================================");
    Console.ResetColor();

    Console.WriteLine($"Total Time Taken : {stopwatch.Elapsed}");
    Console.WriteLine($"Total Seconds    : {stopwatch.Elapsed.TotalSeconds:N2}");
   
}


if (Directory.Exists(settings.ClassicDecryptedFolderPath))
{
    if (dryRun)
    {
        Console.WriteLine();
        Console.WriteLine($"[DRY-RUN] Would delete classic decrypted folder: {settings.ClassicDecryptedFolderPath}");
    }
    
    if (settings.IsDeleteDecryptedFolderRequired)
    {
        Directory.Delete(settings.ClassicDecryptedFolderPath, recursive: true);
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("Cleaned up classic decrypted files.");
        Console.ResetColor();
    }
}

Console.ForegroundColor = ConsoleColor.Green;
Console.WriteLine("Document Uploads Completed.");
Console.ResetColor();
ExitWithPause(1);

static string Resolve(string? existing, string prompt)
{
    if (!string.IsNullOrWhiteSpace(existing))
        return existing;

    Console.Write($"  {prompt}: ");
    return Console.ReadLine()?.Trim() ?? string.Empty;
}

static void ExitWithPause(int exitCode)
{
    Console.WriteLine();
    Console.WriteLine("Press any key to exit...");
    Console.ReadKey(true);
    Environment.Exit(exitCode);
}

static bool UseSqlAuthentication()
{
    while (true)
    {
        Console.Write("  Connect using Windows authentication? (Y/N): ");
        var answer = Console.ReadLine()?.Trim();

        if (string.Equals(answer, "Y", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(answer, "Yes", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (string.Equals(answer, "N", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(answer, "No", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("  Please enter Y for Windows authentication or N for UserId and Password.");
        Console.ResetColor();
    }
}

static string GetConnectionString(string database, string server, string userid, string password)
{
    string win_connection_setting = String.Empty;
    if (!String.IsNullOrEmpty(userid) && !String.IsNullOrEmpty(password))
    {
        win_connection_setting = $"Trusted_Connection=false;MultipleActiveResultSets=False;TrustServerCertificate=true;Max Pool Size=200;User Id={userid}; Password={password};";
    }
    else
    {
        win_connection_setting = "Trusted_Connection=True;MultipleActiveResultSets=False;TrustServerCertificate=true;Max Pool Size=200;";
    }
    return $"Server={server};Database={database};{win_connection_setting}";

}

static async Task<(bool IsConnected, string ErrorMessage)> CheckDatabaseConnectionAsync(string connectionString)
{
    try
    {
        using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        return (true, string.Empty);
    }
    catch (Exception ex)
    {
        ErrorLogger.LogError("Checking database connection", ex);
        return (false, ex.Message);
    }
}
