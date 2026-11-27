using Microsoft.Data.SqlClient;
using System.Data;
using XrmFileMigration.Models;

namespace XrmFileMigration.Services
{
    public class DocumentUploadConfigurationService
    {
        private readonly string _connectionString;

        public DocumentUploadConfigurationService(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<List<DocumentUploadConfiguration>> GetAllConfigurationsAsync()
        {
            var configurations = new List<DocumentUploadConfiguration>();

            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                using (SqlCommand command = new SqlCommand(
                    @"SELECT Id, WorkFlowId, DMSId, DocumentPath, Disabled, IsProcessed, TotalFiles, SuccessFiles, FailedFiles
                      FROM dm.DocumentUploadConfigurations
                      WHERE ISNULL(Disabled, 0) = 0 AND ISNULL(IsProcessed, 0) = 0", connection))
                {
                    command.CommandType = CommandType.Text;
                    await connection.OpenAsync();

                    using (SqlDataReader reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            configurations.Add(new DocumentUploadConfiguration
                            {
                                Id = reader["Id"] != DBNull.Value ? Convert.ToInt32(reader["Id"]) : 0,
                                WorkflowId = reader["WorkFlowId"] != DBNull.Value ? Convert.ToInt32(reader["WorkflowId"]) : 0,
                                DmsId = reader["DMSId"] != DBNull.Value ? Convert.ToInt32(reader["DmsId"]) : 0,
                                DocumentPath = reader["DocumentPath"] != DBNull.Value ? Convert.ToString(reader["DocumentPath"]) ?? string.Empty : string.Empty,
                                Disabled = reader["Disabled"] != DBNull.Value && Convert.ToBoolean(reader["Disabled"]),
                                IsProcessed = reader["IsProcessed"] != DBNull.Value && Convert.ToBoolean(reader["IsProcessed"]),
                                TotalFiles = reader["TotalFiles"] != DBNull.Value ? Convert.ToInt32(reader["TotalFiles"]) : 0,
                                SuccessFiles = reader["SuccessFiles"] != DBNull.Value ? Convert.ToInt32(reader["SuccessFiles"]) : 0,
                                FailedFiles = reader["FailedFiles"] != DBNull.Value ? Convert.ToInt32(reader["FailedFiles"]) : 0
                            });
                        }
                    }
                }
            }

            return configurations;
        }

        public async Task MarkConfigurationProcessedAsync(int id, int totalFiles, int successFiles, int failedFiles)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                using (SqlCommand command = new SqlCommand(
                    @"UPDATE dm.DocumentUploadConfigurations
                      SET IsProcessed = 1, TotalFiles = @TotalFiles, SuccessFiles = @SuccessFiles, FailedFiles = @FailedFiles
                      WHERE Id = @Id", connection))
                {
                    command.CommandType = CommandType.Text;
                    command.Parameters.Add(new SqlParameter("@TotalFiles", SqlDbType.Int) { Value = totalFiles });
                    command.Parameters.Add(new SqlParameter("@SuccessFiles", SqlDbType.Int) { Value = successFiles });
                    command.Parameters.Add(new SqlParameter("@FailedFiles", SqlDbType.Int) { Value = failedFiles });
                    command.Parameters.Add(new SqlParameter("@Id", SqlDbType.Int) { Value = id });
                    await connection.OpenAsync();
                    await command.ExecuteNonQueryAsync();
                }
            }
        }
    }
}
