using Microsoft.AspNetCore.Http;
using System.Security.Cryptography;
using System.Text;
using XrmFileMigration.Logger;

namespace XrmFileMigration.Helpers
{
    public static class FileHelper
    {
        private static readonly char[] Delimiters = new char[] { ',' };
        private const string _fileSuffix = "_XRMENC";


        public static async ValueTask<string> GenerateEncryptedFileNameAsync(bool isToGenerateHashedName = false, byte[]? byteData = null)
        {
            try
            {
                if (isToGenerateHashedName && byteData != null)
                    return await GenerateSHA256Async(byteData);
                else
                    return Guid.NewGuid().ToString();
            }
            catch (Exception ex)
            {
                ErrorLogger.LogError("Generating encrypted file name", ex);
                return string.Empty;
            }
        }

        public static async ValueTask<string> GenerateSHA256Async(byte[] byteData)
        {
            using (SHA256 sha256Hash = SHA256.Create())
            {
                byte[] bytes = sha256Hash.ComputeHash(byteData);
                return await Task.Run(() =>
                {
                    StringBuilder builder = new StringBuilder();
                    for (int i = 0; i < bytes.Length; i++)
                    {
                        builder.Append(bytes[i].ToString("x2"));
                    }
                    return builder.ToString();
                });
            }
        }
        public static async ValueTask WriteFileAsync(IFormFile file, string filePath)
        {
            try
            {
                if (File.Exists(filePath))
                {
                    return;
                }
                using (var sourceStream = file.OpenReadStream())
                using (var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    if (sourceStream.CanSeek)
                    {
                        sourceStream.Position = 0;
                    }

                    await sourceStream.CopyToAsync(fileStream);
                }
            }
            catch (Exception ex)
            {
                ErrorLogger.LogError($"Writing file '{filePath}'", ex);
                Console.WriteLine(ex.ToString());
            }
        }

        public static bool IsFileEncryptionRequired(string path)
        {
            try
            {
                List<string> allowedExtensions = new List<string> { ".pdf", ".docx", ".xlsx", ".doc", ".xls", ".txt", ".png", ".jpeg", ".Jpg" };
                string fileExtension = Path.GetExtension(path);
                return allowedExtensions.Contains(fileExtension);
            }
            catch (Exception ex)
            {
                ErrorLogger.LogError($"Checking if file encryption is required for '{path}'", ex);
                return false;
            }
        }

        public static bool IsFileAlreadyEncrypted(string filePath)
        {
            string lastFourChars = string.Empty;
            string nameWithoutExtension = Path.GetFileNameWithoutExtension(filePath);
            if (nameWithoutExtension.Contains(_fileSuffix))
            {
                lastFourChars = nameWithoutExtension.Substring(nameWithoutExtension.Length - 7);
            }
            else
                lastFourChars = nameWithoutExtension;
            return lastFourChars.Contains(_fileSuffix);

        }

        public static string GetFileNameWithExtension(string path)
        {
            try
            {
                return Path.GetFileName(path);
            }
            catch (Exception ex)
            {
                ErrorLogger.LogError($"Getting file name with extension for '{path}'", ex);
                return string.Empty;
            }
        }

        public static string RemoveDotFromExtension(string extension)
        {
            try
            {
                return extension.Replace(".", "");
            }
            catch (Exception ex)
            {
                ErrorLogger.LogError($"Removing dot from extension '{extension}'", ex);
                return string.Empty;
            }
        }
        public static async ValueTask<byte[]> ConvertIFormFileToByteArray(IFormFile formFile)
        {
            try
            {
                using (var memoryStream = new MemoryStream())
                {
                    await formFile.CopyToAsync(memoryStream);
                    return memoryStream.ToArray();
                }
            }
            catch (Exception ex)
            {
                ErrorLogger.LogError("Converting IFormFile to byte array", ex);
                return new byte[0];
            }
        }



        /// <summary>
        /// Downloads a document file.
        /// </summary>
        /// <param name="_filePath">The file path of the document to be downloaded.</param>
        /// <param name="newFileName">The new file name for the downloaded file.</param>
        /// <param name="isDeleteRequired">Indicates whether the file should be deleted after download.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a FileResult object for the downloaded file.
        /// </returns>
        public static string GetContentType(string fileExtension)
        {
            try
            {
                switch (fileExtension.ToLowerInvariant())
                {
                    case ".png": return "image/png";
                    case ".jpg": return "image/jpeg";
                    case ".jpeg": return "image/jpeg";
                    case ".gif": return "image/gif";
                    case ".pdf": return "application/pdf";
                    case ".doc": return "application/msword";
                    case ".docx": return "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
                    case ".xls": return "application/vnd.ms-excel";
                    case ".xlsx": return "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                    case ".xsl": return "application/xml";
                    default: return "application/octet-stream";
                }
            }
            catch (Exception ex)
            {
                ErrorLogger.LogError($"Getting content type for extension '{fileExtension}'", ex);
                return string.Empty;
            }
        }

        /// <summary>
        /// Gets the decrypted file path.
        /// </summary>
        /// <param name="path">The file path of the document.</param>
        /// <returns>The decrypted file path.</returns>
        public static string GetDecryptedFilePath(string path)
        {
            try
            {
                if (string.IsNullOrEmpty(path))
                {
                    throw new ArgumentException("Path cannot be null or empty.", nameof(path));
                }
                string? directoryName = Path.GetDirectoryName(path);
                string? fileNameWithoutExtension = Path.GetFileNameWithoutExtension(path);
                string? fileExtension = Path.GetExtension(path);
                if (directoryName == null)
                {
                    throw new ArgumentException("Directory name cannot be determined from the path.", nameof(path));
                }
                if (fileNameWithoutExtension == null)
                {
                    throw new ArgumentException("File name without extension cannot be determined from the path.", nameof(path));
                }
                fileExtension ??= string.Empty;
                return Path.Combine(directoryName, fileNameWithoutExtension + "_dec" + fileExtension);
            }
            catch (Exception ex)
            {
                ErrorLogger.LogError($"Getting decrypted file path for '{path}'", ex);
                return string.Empty;
            }
        }

        /// <summary>
        /// Gets the Plain file path.
        /// </summary>
        /// <param name="path">The file path of the document.</param>
        /// <returns>The decrypted file path.</returns>
        public static string GetFilePath(string path)
        {
            try
            {
                if (string.IsNullOrEmpty(path))
                {
                    throw new ArgumentException("Path cannot be null or empty.", nameof(path));
                }
                string? directoryName = Path.GetDirectoryName(path);
                string? fileNameWithoutExtension = Path.GetFileNameWithoutExtension(path);
                string? fileExtension = Path.GetExtension(path);
                if (directoryName == null)
                {
                    throw new ArgumentException("Directory name cannot be determined from the path.", nameof(path));
                }
                if (fileNameWithoutExtension == null)
                {
                    throw new ArgumentException("File name without extension cannot be determined from the path.", nameof(path));
                }
                fileExtension ??= string.Empty;
                return Path.Combine(directoryName, fileNameWithoutExtension + fileExtension);
            }
            catch (Exception ex)
            {
                ErrorLogger.LogError($"Getting file path for '{path}'", ex);
                return string.Empty;
            }
        }

        public static List<string> ConvertExtensionStringToList(string fileExtensionsString)
        {
            try
            {
                string[] extensionsArray = fileExtensionsString.Split(Delimiters, StringSplitOptions.RemoveEmptyEntries);
                return new List<string>(extensionsArray);
            }
            catch (Exception ex)
            {
                ErrorLogger.LogError($"Converting extension string '{fileExtensionsString}' to list", ex);
                return new List<string>();
            }
        }

    }
}
