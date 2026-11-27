
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using System.Data;
using XrmFileMigration.Helpers;
using XrmFileMigration.Logger;
using XrmFileMigration.Models;

namespace XrmFileMigration.Services
{
    public class FileValidationService
    {
        private readonly String _connectionString;
        private List<string> allowedExtensions = new List<string>();

        private List<ClassicDocumentsData> listofFailedDocuments = new List<ClassicDocumentsData>();
        private List<ClassicDocumentsData> listofSuccessDocuments = new List<ClassicDocumentsData>();

        public IReadOnlyList<ClassicDocumentsData> SuccessDocuments => listofSuccessDocuments.AsReadOnly();

        public FileValidationService(String connectionString)
        {
            _connectionString = connectionString;
        }


        public async Task<SuccessAndFailedValidationResponseDto> ValidateFile(int workflowid, int dmsid, string documentPath, string invalidFolder, bool dryRun = false)
        {
            DocumentDtoValidater docval = new DocumentDtoValidater();
            listofFailedDocuments.Clear();
            listofSuccessDocuments.Clear();

            List<ClassicDocumentsData> listOfDocument = await GetClassicDocumentsDataAsync(workflowid, dmsid);

            var allowedext = await GetAllowedExtensionByDMSID(dmsid);
            allowedExtensions = FileHelper.ConvertExtensionStringToList(allowedext);

            foreach (var document in listOfDocument)
            {
                string contentType = FileHelper.GetContentType(document.FileExt);
                string sourceFilePath = Path.Combine(documentPath, document.DocumentName);
                if (File.Exists(sourceFilePath))
                {
                    var result = docval.Validate(document);
                    if (!result.IsValid)
                    {
                        document.remark = result.Errors[0].ErrorMessage;
                        MoveFailedDocument(document, sourceFilePath, invalidFolder, dryRun);
                    }
                    else
                    {
                        string validationMessage;
                        using (var fileStream = new FileStream(sourceFilePath, FileMode.Open, FileAccess.Read))
                        {
                            var formFile = new FormFile(fileStream, 0, fileStream.Length, "file", document.FileName+document.FileExt)
                            {
                                Headers = new HeaderDictionary(),
                                ContentType = contentType
                            };

                            validationMessage = FileValidator.Validate(formFile, document, allowedExtensions);
                        }

                        if (!string.IsNullOrEmpty(validationMessage))
                        {
                            document.remark = validationMessage;
                            MoveFailedDocument(document, sourceFilePath, invalidFolder, dryRun);
                        }
                        else
                        {
                            listofSuccessDocuments.Add(document);
                        }
                    }

                }
                else
                {
                    document.remark = "Document does not exists on source path";
                    Console.WriteLine($"[VALIDATION FAILED] {document.DocumentName}: {document.remark}. Document does not exists on source path.");
                    listofFailedDocuments.Add(document);
                }
            }

            return new SuccessAndFailedValidationResponseDto()
            {
                SuccessFiles = listofSuccessDocuments,
                FailedFiles = listofFailedDocuments
            };
        }

        public async Task<List<ClassicDocumentsData>> GetClassicDocumentsDataAsync(int workflowid, int dmsid)
        {
            List<ClassicDocumentsData> documents = new List<ClassicDocumentsData>();
            try
            {

                using (SqlConnection connection = new SqlConnection(_connectionString))
                {
                    using (SqlCommand command = new SqlCommand("dm.GetDocumentData", connection))
                    {
                        command.CommandType = CommandType.StoredProcedure;
                        command.Parameters.Add(new SqlParameter("@WorkFlowId", SqlDbType.NVarChar) { Value = workflowid });
                        command.Parameters.Add(new SqlParameter("@DocConfigId", SqlDbType.NVarChar) { Value = dmsid });
                        await connection.OpenAsync();
                        using (SqlDataReader reader = await command.ExecuteReaderAsync())
                        {
                            if (reader.HasRows)
                            {
                                while (await reader.ReadAsync())
                                {
                                    documents.Add(
                                        new ClassicDocumentsData
                                        {
                                            Id = reader["Id"] != DBNull.Value ? Convert.ToInt32(reader["Id"]) : 0,
                                            FileName = reader["FileName"] != DBNull.Value ? Convert.ToString(reader["FileName"]) : string.Empty,
                                            FileExt = reader["FileExt"] != DBNull.Value ? Convert.ToString(reader["FileExt"]) : string.Empty,
                                            FileNameWithoutExtension = reader["FileNameWithoutExtention"] != DBNull.Value ? Convert.ToString(reader["FileNameWithoutExtention"]) : string.Empty,
                                            DocumentName = reader["DocumentName"] != DBNull.Value ? Convert.ToString(reader["DocumentName"]) : string.Empty,
                                            SectorId = reader["SectorId"] != DBNull.Value ? Convert.ToInt32(reader["SectorId"]) : 0,
                                            DmsId = reader["DMSId"] != DBNull.Value ? Convert.ToInt32(reader["DMSId"]) : 0,
                                            WorkFlowId = reader["WorkFlowId"] != DBNull.Value ? Convert.ToInt32(reader["WorkFlowId"]) : 0,
                                            UploadedBy = reader["UploadedBy"] != DBNull.Value ? Convert.ToInt32(reader["UploadedBy"]) : 0,
                                            UploadedOn = reader["uploadedOn"] != DBNull.Value ? Convert.ToDateTime(reader["uploadedOn"]) : DateTime.Now,
                                            IsUploaded = reader["IsUploaded"] != DBNull.Value ? Convert.ToInt32(reader["IsUploaded"]) : 0,
                                            RowId = reader["RowId"] != DBNull.Value ? Convert.ToInt32(reader["RowId"]) : 0

                                        }
                                        );
                                }

                            }

                        }
                    }
                }
                return documents;
            }
            catch (Exception ex)
            {
                ErrorLogger.LogError($"Getting classic documents data for WorkflowId={workflowid}, DmsId={dmsid}", ex);
                return documents;
            }
        }

        public async Task<string> GetAllowedExtensionByDMSID(int dmsid)
        {
            var extensions = string.Empty;
            try
            {
                using (SqlConnection connection = new SqlConnection(_connectionString))
                {
                    using (SqlCommand command = new SqlCommand("SELECT AllowedExtensions FROM MASTER.DOCUMENTCONFIGURATIONS WHERE ID = @DmsId", connection))
                    {
                        command.CommandType = CommandType.Text;
                        command.Parameters.Add(new SqlParameter("@DmsId", SqlDbType.Int) { Value = dmsid });
                        await connection.OpenAsync();

                        using (SqlDataReader reader = await command.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                extensions = reader["AllowedExtensions"] != DBNull.Value ? Convert.ToString(reader["AllowedExtensions"]) : string.Empty;

                            }
                        }
                    }


                }
                return extensions;

            }
            catch (Exception ex)
            {
                ErrorLogger.LogError($"Getting allowed extensions for DmsId={dmsid}", ex);
                return extensions;
            }
        }

        private void MoveFailedDocument(ClassicDocumentsData document, string sourceFilePath, string invalidFolder, bool dryRun)
        {
            listofFailedDocuments.Add(document);

            if (!File.Exists(sourceFilePath))
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(invalidFolder))
            {
                Console.WriteLine($"[VALIDATION FAILED] {document.DocumentName}: {document.remark}. InvalidFolder is not configured; file was not moved.");
                return;
            }

            Directory.CreateDirectory(invalidFolder);

            string destinationPath = GetAvailableInvalidFilePath(invalidFolder, sourceFilePath);
            if (dryRun)
            {
                Console.WriteLine($"[DRY-RUN] Would move invalid file: {sourceFilePath} -> {destinationPath}");
                return;
            }

            File.Move(sourceFilePath, destinationPath);
            Console.WriteLine($"[VALIDATION FAILED] Moved invalid file: {sourceFilePath} -> {destinationPath}");
        }

        private static string GetAvailableInvalidFilePath(string invalidFolder, string sourceFilePath)
        {
            string fileName = Path.GetFileName(sourceFilePath);
            string destinationPath = Path.Combine(invalidFolder, fileName);

            if (!File.Exists(destinationPath))
            {
                return destinationPath;
            }

            string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(fileName);
            string extension = Path.GetExtension(fileName);

            for (int count = 1; ; count++)
            {
                string candidate = Path.Combine(invalidFolder, $"{fileNameWithoutExtension}_{count}{extension}");
                if (!File.Exists(candidate))
                {
                    return candidate;
                }
            }
        }

    }
}
