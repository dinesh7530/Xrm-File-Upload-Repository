using Microsoft.Data.SqlClient;
using System.Data;
using XrmFileMigration.Logger;
using XrmFileMigration.Models;

namespace XrmFileMigration.Services
{
    public class UploadDmsAndUpdateStatusService
    {
        private readonly string _connectionString;
        public UploadDmsAndUpdateStatusService(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task UpdateRemarks(List<ClassicDocumentsData> listOfDocument)
        {
            if (listOfDocument == null) { return; }
            try
            {
                DataTable table = new DataTable();

                table.Columns.Add("Id", typeof(int));
                table.Columns.Add("SectorId", typeof(int));
                table.Columns.Add("DmsId", typeof(int));
                table.Columns.Add("WorkFlowId", typeof(int));
                table.Columns.Add("Remark", typeof(string));
                table.Columns.Add("IsUploaded", typeof(int));
                table.Columns.Add("CommonDmsId", typeof(int));
                table.Columns.Add("DocumentName", typeof(string));

                foreach (var item in listOfDocument)
                {
                    table.Rows.Add(
                        item.Id,
                        item.SectorId,
                        item.DmsId,
                        item.WorkFlowId,
                        item.remark ?? (object)DBNull.Value,
                        item.IsUploaded,
                        item.CommonDmsID,
                        item.DocumentName
                    );
                }

                using (SqlConnection connection = new SqlConnection(_connectionString))
                {
                    using (SqlCommand command = new SqlCommand("dm.usp_UpdateUploadedDocuments", connection))
                    {
                        command.CommandType = CommandType.StoredProcedure;
                        SqlParameter tvp = command.Parameters.AddWithValue("@Documents", table);
                        tvp.SqlDbType = SqlDbType.Structured;
                        tvp.TypeName = "dm.UploadedDocumentsUpdateType";
                        await connection.OpenAsync();
                        await command.ExecuteNonQueryAsync();
                    }


                }

            }
            catch (Exception ex)
            {
                ErrorLogger.LogError("Updating document remarks", ex);
                Console.WriteLine(ex.ToString());
            }
        }

        public async Task<AllowedExtensionAndVisibleToDto> GetDocumentVisibleTos(int dmsConfigId, int? sectorId)
        {
            AllowedExtensionAndVisibleToDto allowedExtensionAndVisibleToDto = new AllowedExtensionAndVisibleToDto();
            try
            {
                string query = @"SELECT
                    dc.Id,
                    dc.AllowedExtensions,
                    STRING_AGG(CAST(
                        CASE
                            WHEN dvSec.VisibleTo IS NOT NULL THEN dvSec.VisibleTo
                            ELSE dcvt.VisibleTo
                        END AS VARCHAR(20)), ',') AS VisibleToIds
                    FROM master.DocumentConfigurations dc
                     
                    LEFT JOIN master.DocumentConfigurationSectors docSec
                        ON dc.Id = docSec.DocumentConfigurationId
                     
                    LEFT JOIN master.DocumentConfigurationVisibleTo dvSec
                        ON dvSec.DocumentConfigurationSectorId = docSec.Id
                        AND dvSec.DocumentConfigurationId IS NULL
                        AND dc.ConfigurationBySector = 1
                        AND docSec.Disabled = 0
                        AND @SectorId IS NOT NULL
                        AND docSec.SectorId = @SectorId
                     
                    LEFT JOIN master.DocumentConfigurationVisibleTo dcvt
                        ON dcvt.DocumentConfigurationId = dc.Id
                        AND dcvt.DocumentConfigurationSectorId IS NULL
                        AND dc.ConfigurationBySector = 0
                     
                    WHERE dc.Id IN (@DmsConfigId)
                        AND (
                            (dvSec.Id IS NOT NULL AND dvSec.Disabled = 0)
                            OR
                            (dcvt.Id IS NOT NULL AND dcvt.Disabled = 0)
                        )
                    GROUP BY
                        dc.Id,
                        dc.AllowedExtensions;";

                using (SqlConnection connection = new SqlConnection(_connectionString))
                {
                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        command.CommandType = CommandType.Text;
                        command.Parameters.Add(new SqlParameter("@SectorId", SqlDbType.Int) { Value = sectorId });
                        command.Parameters.Add(new SqlParameter("@DmsConfigId", SqlDbType.Int) { Value = dmsConfigId }); ;
                        await connection.OpenAsync();

                        using (SqlDataReader reader = await command.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {

                                allowedExtensionAndVisibleToDto.Extension = reader["AllowedExtensions"] != DBNull.Value ? Convert.ToString(reader["AllowedExtensions"]) : string.Empty;
                                allowedExtensionAndVisibleToDto.VisibleTos = reader["VisibleToIds"] != DBNull.Value ? Convert.ToString(reader["VisibleToIds"]) : string.Empty;

                            }
                        }


                    }

                }
                return allowedExtensionAndVisibleToDto;

            }
            catch (Exception ex)
            {
                ErrorLogger.LogError($"Getting document visible-to list for DMS config Id={dmsConfigId}", ex);
                Console.WriteLine(ex.ToString());
                return allowedExtensionAndVisibleToDto;
            }
        }

        public async Task<List<ClassicDocumentsData>> InsertIntoDms(List<DocumentManagementSystem> listOfDocument,List<ClassicDocumentsData> classicList)
        {
            if (listOfDocument == null) { return classicList; }

            using SqlConnection connection = new SqlConnection(_connectionString);

            await connection.OpenAsync();

            using SqlTransaction transaction = connection.BeginTransaction();
            try
            {

                    string parentQuery = @"INSERT INTO common.DocumentManagementSystems
                                           (DocumentConfigurationId,DocumentFile,DocumentName,DocumentType,DocumentSize,Disabled,UploadedBy,UploadedOn,IsDraft)
                                            Values(@DMSId,@DocumentFile,@DocumentName,@DocumentType,@DocumentSize,@Disabled,@UploadedBy,@UploadedOn,@IsDraft);
                                            SELECT CAST(SCOPE_IDENTITY() AS INT);
                                            ";
                    string childQuery = @"INSERT INTO common.DocumentDetails 
                                            (DocumentManagementSystemId,WorkflowId,RecordId,VisibleTo,RoleGroupId)
                                            values
                                            (@DocumentManagementSystemId,@WorkflowId,@RecordId,@VisibleTo,@RoleGroupId)";


                    using SqlCommand command = new SqlCommand(parentQuery, connection, transaction);
                    using SqlCommand childCommand =  new SqlCommand(childQuery, connection, transaction);

                    command.Parameters.Add(new SqlParameter("@DMSId", SqlDbType.Int));
                    command.Parameters.Add(new SqlParameter("@DocumentFile", SqlDbType.NVarChar));
                    command.Parameters.Add(new SqlParameter("@DocumentName", SqlDbType.NVarChar));
                    command.Parameters.Add(new SqlParameter("@DocumentType", SqlDbType.NVarChar));
                    command.Parameters.Add(new SqlParameter("@DocumentSize", SqlDbType.BigInt));
                    command.Parameters.Add(new SqlParameter("@Disabled", SqlDbType.Bit));
                    command.Parameters.Add(new SqlParameter("@UploadedBy", SqlDbType.Int));
                    command.Parameters.Add(new SqlParameter("@UploadedOn", SqlDbType.DateTime2));
                    command.Parameters.Add(new SqlParameter("@IsDraft", SqlDbType.Bit));


                    childCommand.Parameters.Add(new SqlParameter("@DocumentManagementSystemId", SqlDbType.Int));
                    childCommand.Parameters.Add(new SqlParameter("@WorkflowId", SqlDbType.Int));
                    childCommand.Parameters.Add(new SqlParameter("@RecordId", SqlDbType.Int));
                    childCommand.Parameters.Add(new SqlParameter("@VisibleTo", SqlDbType.NVarChar));
                    childCommand.Parameters.Add(new SqlParameter("@RoleGroupId", SqlDbType.Int));

                foreach (var item in listOfDocument)
                {
                    command.Parameters["@DMSId"].Value = item.DocumentConfigurationId;
                    command.Parameters["@DocumentFile"].Value = item.DocumentFile;
                    command.Parameters["@DocumentName"].Value = item.DocumentName;
                    command.Parameters["@DocumentType"].Value = item.DocumentType;
                    command.Parameters["@DocumentSize"].Value = item.DocumentSize;
                    command.Parameters["@Disabled"].Value = item.Disabled;
                    command.Parameters["@UploadedBy"].Value = item.UploadedBy;
                    command.Parameters["@UploadedOn"].Value = item.UploadedOn;
                    command.Parameters["@IsDraft"].Value = item.IsDraft;

                    int parentId = Convert.ToInt32(await command.ExecuteScalarAsync());

                    childCommand.Parameters["@DocumentManagementSystemId"].Value = parentId;
                    childCommand.Parameters["@WorkflowId"].Value = item.WorkflowId;
                    childCommand.Parameters["@RecordId"].Value = item.RecordId;
                    childCommand.Parameters["@VisibleTo"].Value = item.VisibleTo;
                    childCommand.Parameters["@RoleGroupId"].Value = DBNull.Value;

                    await childCommand.ExecuteNonQueryAsync();
                    var exist = classicList.FirstOrDefault(a => a.RowId == item.RowId);
                    if (exist != null)
                    {
                        exist.IsUploaded = 1;
                        exist.remark = "Document Uploaded SuccessFully";
                        exist.CommonDmsID = parentId;

                    }
                }

                await transaction.CommitAsync();
                return classicList;
            }
            catch (Exception ex)
            {
                ErrorLogger.LogError("Inserting documents into DMS", ex);
                Console.WriteLine(ex.ToString());
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task UpdateDataIntoExpenseEntriesDetails(List<ClassicDocumentsData> classicList)
        {
            try
            {

                string query = @"
                                UPDATE ed
                                SET ed.DocumentId = dm.CommonDmsId
                                FROM expense.ExpenseEntries AS e
                                INNER JOIN expense.ExpenseEntryDetails AS ed
                                    ON e.Id = ed.ExpenseEntryId
                                INNER JOIN dm.UploadedDocumentsData AS dm
                                    ON dm.Id = e.Id
                                    AND dm.DetailRecordId = ed.Id
                                WHERE dm.WorkFlowId = @WorkFlowId
                                  AND dm.DMSId = @DMSId
                                  AND (dm.Commondmsid IS NOT null AND dm.Commondmsid  <> 0);
";

                using (SqlConnection connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    using (SqlTransaction transaction = connection.BeginTransaction())
                    using (SqlCommand command = new SqlCommand(query, connection, transaction))
                    {
                        command.Parameters.Add("@WorkFlowId", SqlDbType.Int);
                        command.Parameters.Add("@DMSId", SqlDbType.Int);

                        foreach (var item in classicList)
                        {
                            command.Parameters["@WorkFlowId"].Value = item.WorkFlowId;
                            command.Parameters["@DMSId"].Value = item.DmsId;

                            int rowsAffected = await command.ExecuteNonQueryAsync();

                            Console.WriteLine($"Workflow: {item.WorkFlowId}, DMS: {item.DmsId}, Updated: {rowsAffected}");
                            Console.WriteLine($"Workflow: {item.WorkFlowId}, DMS: {item.DmsId}, Updated: {rowsAffected}");
                        }

                        transaction.Commit();
                    }
                }


            }
            catch (Exception ex)
            {
                ErrorLogger.LogError("Updating data into expense entries details", ex);
                Console.WriteLine(ex.ToString());
                throw;
            }
        }
    }

}