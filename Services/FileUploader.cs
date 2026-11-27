using Microsoft.AspNetCore.Http;
using System.Diagnostics;
using XrmFileMigration.Helpers;
using XrmFileMigration.Logger;
using XrmFileMigration.Models;
using XrmFileMigration.Services;

namespace XrmFileMigration.Services
{
    public class FileUploader
    {

        private const string _fileSuffix = "_XRMENC";
        private string _connectionString;
        private readonly XrmCryptoService _crypto = new();
        private readonly UploadDmsAndUpdateStatusService _updatedmsService;
        public FileUploader(string connectionString)
        {
            _connectionString = connectionString;
            _updatedmsService = new UploadDmsAndUpdateStatusService(connectionString);
        }

        public async Task UploadSuccessfulDocumentsAsync(
            List<ClassicDocumentsData> successDocuments,
            string documentPath,
            string uploadDirectory,
            string serverDecryptedKey,
            bool dryRun)
        {
            List<DocumentManagementSystemAddDto> listOfDocumentToUploadToDms = new List<DocumentManagementSystemAddDto>();

            if (successDocuments.Count == 0)
            {
                Console.WriteLine("No valid documents found for upload.");
                return;
            }

            int count = 1;
            Console.WriteLine($"Uploading valid documents: {successDocuments.Count}");
            foreach (var document in successDocuments)
            {
                
                string classicsourceFilePath = Path.Combine(documentPath, document.DocumentName);

                if (dryRun)
                {
                    string tempDestinationPath = GetAvailableFilePath(uploadDirectory, classicsourceFilePath);
                    Console.WriteLine($"[DRY-RUN] Would upload valid file: {classicsourceFilePath} -> {uploadDirectory}");
                    Console.WriteLine($"[DRY-RUN] Would move valid file to temp: {classicsourceFilePath} -> {tempDestinationPath}");
                    continue;
                }

                var uploadedDocument = await ProcessUploadDocument(document, classicsourceFilePath, uploadDirectory, serverDecryptedKey);

                if (string.IsNullOrWhiteSpace(uploadedDocument.EncryptedFileNameWithExtension))
                {
                    document.remark = uploadedDocument.Message ?? "File Failed In Process Documents";
                    document.IsUploaded = 0;
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"[UPLOAD FAILED] -> Count : {count} {document.DocumentName}: {uploadedDocument.Message}");
                    Console.ResetColor();
                    continue;
                }

                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"[UPLOADED] -> Count : {count} {document.DocumentName} -> {uploadedDocument.EncryptedFileNameWithExtension}");
                Console.ResetColor();

                listOfDocumentToUploadToDms.Add(new DocumentManagementSystemAddDto()
                {
                    Id = 0,
                    StatusId = 1,
                    DocumentConfigurationId = document.DmsId,
                    FileName = uploadedDocument.FileName ?? document.FileName,
                    FileExtension = uploadedDocument.FileExtension ?? document.FileExt,
                    FileNameWithExtension = uploadedDocument.FileNameWithExtension ?? document.FileName + document.FileExt,
                    FileSize = uploadedDocument.FileSize,
                    EncryptedFileName = uploadedDocument.EncryptedFileName,
                    RecordId = document.Id,
                    WorkFlowId = document.WorkFlowId,
                    SectorId = document.SectorId,
                    UploadedBy = document.UploadedBy,
                    UploadedOn = document.UploadedOn,
                    DocumentName = document.DocumentName,
                    RowId = document.RowId
                });
                count++;

            }
            var result =  await SaveDMSRecords(listOfDocumentToUploadToDms);
            var listToUpdateRemark =  await _updatedmsService.InsertIntoDms(result,successDocuments);
            await _updatedmsService.UpdateRemarks(listToUpdateRemark);
            await _updatedmsService.UpdateDataIntoExpenseEntriesDetails(
                                    listToUpdateRemark
                                    .Where(x => x.WorkFlowId == 36 && x.DmsId == 3)
                                    .ToList());


        }
        
        public async Task<DocumentProperties> ProcessUploadDocument(
            ClassicDocumentsData dto,
            string sourceFilePath,
            string uploadDirectory,
            string serverDecryptedKey,
            CancellationToken ct = default)
        {
            if (!File.Exists(sourceFilePath))
            {
                return new DocumentProperties
                {
                    FileName = dto.FileNameWithoutExtension,
                    FileNameWithExtension = dto.DocumentName,
                    FileExtension = dto.FileExt,
                    Message = $"Source file not found: {sourceFilePath}"
                };
            }

            var fileInfo = new FileInfo(sourceFilePath);
            await using var fileStream = new FileStream(sourceFilePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            var formFile = new FormFile(fileStream, 0, fileStream.Length, "file", Path.GetFileName(dto.FileName+dto.FileExt))
            {
                Headers = new HeaderDictionary(),
                ContentType = FileHelper.GetContentType(Path.GetExtension(dto.FileName + dto.FileExt))
            };

            string uploadedFilePath = await UploadIFormFileAsync(formFile, uploadDirectory);
            if (string.IsNullOrWhiteSpace(uploadedFilePath))
            {
                return new DocumentProperties
                {
                    FileName = dto.FileNameWithoutExtension,
                    FileNameWithExtension = dto.DocumentName,
                    FileExtension = dto.FileExt,
                    FileSize = fileInfo.Length,
                    Message = "File upload failed."
                };
            }
            string encryptedPath = uploadedFilePath;

            if (FileHelper.IsFileEncryptionRequired(uploadedFilePath))
            {
                var result = await EncryptAsync(uploadedFilePath, serverDecryptedKey);
                encryptedPath = result.status ? result.filepath : uploadedFilePath;

            }
            string fileName = dto.FileName;
            string extension = FileHelper.RemoveDotFromExtension(dto.FileExt);

            var encFileNameWithExt = FileHelper.GetFileNameWithExtension(encryptedPath);

            return new DocumentProperties
            {
                FileName = fileName,
                FileNameWithExtension = fileName+dto.FileExt,
                EncryptedFileName = Path.GetFileNameWithoutExtension(encryptedPath),
                EncryptedFileNameWithExtension = Path.HasExtension(encryptedPath) ? encFileNameWithExt : $"{encFileNameWithExt}.{FileHelper.RemoveDotFromExtension(extension)}",
                FileExtension = $".{extension}",
                FileSize = fileInfo.Length,
                Message = $"File uploaded successfully."
            };
        }

        public async ValueTask<string> UploadIFormFileAsync(IFormFile file, string directoryPath)
        {
            try
            {
                if (!FileValidator.IsValidIFormFile(file))
                {
                    return string.Empty;
                }
                DirectoryHelper.CreateDirectory(directoryPath);
                var _fileInBytes = await FileHelper.ConvertIFormFileToByteArray(file);
                string _encryptedFilename = await FileHelper.GenerateEncryptedFileNameAsync(true, _fileInBytes);
                string _fileName = _encryptedFilename + Path.GetExtension(file.FileName);
                string _filePath = Path.Combine(directoryPath, _fileName);
                await FileHelper.WriteFileAsync(file, _filePath);
                return _filePath;
            }
            catch (Exception ex)
            {
                ErrorLogger.LogError($"Uploading form file to directory '{directoryPath}'", ex);
                return string.Empty;
            }
        }

        public async Task<ResponseDataDto> EncryptAsync(string inputFilePath, string serverDecryptedKey, string outputfilePath = "", string location = "", bool isInputFileDelete = true)
        {
            string errorText = "Success";
            bool isError = false;
            var stopwatch = Stopwatch.StartNew();
            bool isEncrypted = FileHelper.IsFileAlreadyEncrypted(inputFilePath);
            if (string.IsNullOrEmpty(outputfilePath))
                outputfilePath = CreateOutputPath(inputFilePath, "encrypt");
            outputfilePath = Path.GetDirectoryName(outputfilePath) + "\\" + Path.GetFileNameWithoutExtension(outputfilePath);

            if (isEncrypted) {

                return new ResponseDataDto()
                {
                    status = false,
                    message = "FilAlreadyEncrypted",
                    filename = Path.GetFileName(outputfilePath),
                    filepath  = outputfilePath
                };

            }
            try
            {
                await _crypto.EncryptFileAsync(inputFilePath, outputfilePath, serverDecryptedKey);
            }
            catch (Exception ex)
            {
                ErrorLogger.LogError($"Encrypting file '{inputFilePath}'", ex);
                isError = true;
                errorText = ex.Message;
                File.Delete(outputfilePath);
            }
            stopwatch.Stop();
            if (isInputFileDelete && !isError)
            {
               File.Delete(inputFilePath);
            }

            var msg = isError ? errorText : "FileEncryptedSuccessfully.";
            return new ResponseDataDto()
            {
                status = !isError,
                message = msg,
                filename = Path.GetFileName(outputfilePath),
                filepath = outputfilePath
            };
        }

        private static string CreateOutputPath(string inputPath, string type = "")
        {
            var str = type == "encrypt" ? _fileSuffix : "_dec";
            string? directoryName = Path.GetDirectoryName(inputPath);
            string fileName = Path.GetFileNameWithoutExtension(inputPath) + str;
            string extension = Path.GetExtension(inputPath);
            return directoryName + "/" + fileName + extension;
        }

        static string GetAvailableFilePath(string targetFolder, string sourceFilePath)
        {
            string fileName = Path.GetFileName(sourceFilePath);
            string destinationPath = Path.Combine(targetFolder, fileName);

            if (!File.Exists(destinationPath))
            {
                return destinationPath;
            }

            string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(fileName);
            string extension = Path.GetExtension(fileName);

            for (int count = 1; ; count++)
            {
                string candidate = Path.Combine(targetFolder, $"{fileNameWithoutExtension}_{count}{extension}");
                if (!File.Exists(candidate))
                {
                    return candidate;
                }
            }
        }

        public async Task<List<DocumentManagementSystem>> SaveDMSRecords(List<DocumentManagementSystemAddDto> listOfSaveDmsRecords)
        {
            List<DocumentManagementSystem> listOfDocumentsToSave = new List<DocumentManagementSystem>();
            if(listOfSaveDmsRecords is null)
                return listOfDocumentsToSave;

            foreach (var documentProperties in listOfSaveDmsRecords)
            {
                var result = await _updatedmsService.GetDocumentVisibleTos(documentProperties.DocumentConfigurationId, documentProperties.SectorId);

                listOfDocumentsToSave.Add(new DocumentManagementSystem()
                {
                    DocumentConfigurationId = documentProperties.DocumentConfigurationId,
                    RecordId = documentProperties.RecordId,
                    WorkflowId = documentProperties.WorkFlowId,
                    VisibleTo = result.VisibleTos,
                    DocumentType = documentProperties.FileExtension,
                    DocumentSize = documentProperties.FileSize,
                    DocumentName = documentProperties.FileName,
                    DocumentFile = documentProperties.EncryptedFileName,
                    UploadedOn = documentProperties.UploadedOn,
                    UploadedBy = documentProperties.UploadedBy,
                    ClassicDocumentName = documentProperties.DocumentName,
                    RowId = documentProperties.RowId,
                });
            }

            return listOfDocumentsToSave;


        }

    }
}
