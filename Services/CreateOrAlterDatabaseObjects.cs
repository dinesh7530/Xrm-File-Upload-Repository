using Microsoft.Data.SqlClient;
using XrmFileMigration.Logger;


namespace XrmFileMigration.Services
{
    public static class CreateOrAlterDatabaseObjects
    {
        public static async Task EnsureDatabaseObjectsAsync(string connectionString)
        {
            const string sql = @"
                -- Create TVP Type
                IF NOT EXISTS (
                    SELECT 1
                    FROM sys.types t
                    INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
                    WHERE t.is_table_type = 1
                      AND t.name = 'UploadedDocumentsUpdateType'
                      AND s.name = 'dm'
                )
                BEGIN
                CREATE TYPE dm.UploadedDocumentsUpdateType AS TABLE
(
    Id INT,
    SectorId INT,
    DmsId INT,
    WorkFlowId INT,
    Remark NVARCHAR(MAX),
    IsUploaded INT,
    CommonDmsId INT,
    DocumentName NVARCHAR(MAX)
);
END;

-- Create Stored Procedure

IF NOT EXISTS (
    SELECT 1
    FROM sys.procedures
    WHERE name = 'usp_UpdateUploadedDocuments'
)
BEGIN
EXEC('CREATE OR ALTER PROCEDURE dm.usp_UpdateUploadedDocuments
(
    @Documents dm.UploadedDocumentsUpdateType READONLY
)
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE U
    SET
        U.Remark = D.Remark,
        U.IsUploaded = D.IsUploaded,
        U.CommonDmsId = D.CommonDmsId
    FROM dm.UploadedDocumentsData U
    INNER JOIN @Documents D
        ON U.Id = D.Id
       AND U.SectorId = D.SectorId
       AND U.DMSId = D.DmsId
       AND U.WorkFlowId = D.WorkFlowId
        AND U.DocumentName = D.DocumentName;
END');
END; ";

    try

            {
                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                using var command = new SqlCommand(sql, connection);
                command.CommandTimeout = 120;

                await command.ExecuteNonQueryAsync();

                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("Verified database objects.");
                Console.ResetColor();

            }
            catch (Exception ex)
            {
                ErrorLogger.LogError("Creating or altering required database objects", ex);
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("Failed to create required database objects.");
                Console.WriteLine(ex.Message);
                Console.ResetColor();

                throw;
            }

        }
    }
}
