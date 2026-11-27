using DocumentFormat.OpenXml.Packaging;
using Microsoft.AspNetCore.Http;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Core;
using XrmFileMigration.Logger;
using XrmFileMigration.Models;

namespace XrmFileMigration.Helpers
{
    public static  class FileValidator
    {
        private static readonly HashSet<string> AllowedContentTypes = new HashSet<string>
    {
        "application/pdf",
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        "application/msword",
        "application/vnd.ms-excel",
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        "text/csv",
        "text/calendar",
        "image/jpeg",
        "image/png",
        "image/gif",
        "application/zip",
        "application/x-rar-compressed",
        "application/xml",
        "video/mp4",
        "text/plain"
    };

        private static readonly Dictionary<string, List<byte[]>> FileSignatures = new()
    {
       { "pdf", new List<byte[]> { new byte[] { 0x25, 0x50, 0x44, 0x46 } } },
       { "docx", new List<byte[]>
         {
           new byte[] { 0x50, 0x4B },
            new byte[] { 0x50, 0x4B, 0x03, 0x04 },
            new byte[] { 0x50, 0x4B, 0x05, 0x06 },
            new byte[] { 0x50, 0x4B, 0x07, 0x08 },
            new byte[] { 0xD0, 0xCF, 0x11, 0xE0 }
        }
       },
       { "doc", new List<byte[]> { new byte[] { 0xD0, 0xCF, 0x11, 0xE0 } } },
       { "xls", new List<byte[]> { new byte[] { 0xD0, 0xCF, 0x11, 0xE0 } } },
       { "xlsx", new List<byte[]> { new byte[] { 0x50, 0x4B, 0x03, 0x04 } } },
       { "jpeg", new List<byte[]>
           {
               new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 },
               new byte[] { 0xFF, 0xD8, 0xFF, 0xE1 }
           }
       },
       { "jpg", new List<byte[]>
           {
               new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 },
               new byte[] { 0xFF, 0xD8, 0xFF, 0xE1 }
           }
       },
       { "png", new List<byte[]> { new byte[] { 0x89, 0x50, 0x4E, 0x47 } } },
       { "gif", new List<byte[]> { new byte[] { 0x47, 0x49, 0x46, 0x38 } } },
       { "ics", new List<byte[]> { new byte[] { 0x42, 0x45, 0x47, 0x49 } } },
       {
            "mp4", new List<byte[]>
            {
                new byte[] { 0x00, 0x00, 0x00, 0x18, 0x66, 0x74, 0x79, 0x70 },
                new byte[] { 0x00, 0x00, 0x00, 0x20, 0x66, 0x74, 0x79, 0x70 },
                new byte[] { 0x00, 0x00, 0x00, 0x14, 0x66, 0x74, 0x79, 0x70 },
                new byte[] { 0x1A, 0x45, 0xDF, 0xA3, 0x9F, 0x42, 0x86, 0x81 }
            }
       },
       { "zip", new List<byte[]> { new byte[] { 0x50, 0x4B, 0x03, 0x04 } } },
       { "rar", new List<byte[]> { new byte[] { 0x52, 0x61, 0x72, 0x21 } } },
       { "xsl", new List<byte[]> { new byte[] { 0x3C } } },
       { "txt", new List<byte[]> {new byte[] {} } }
    };

        private static readonly string[] DisallowedExtensions = { ".php", ".exe", ".bat", ".cmd", ".sh", ".js", ".py", ".pl", ".asp", ".jsp", ".html", ".cgi" };

        private static readonly char[] SpecialShellCharacters = { ';', '&', '|', '$', '>', '<', '(', ')', '{', '}', '~', '*', '?', '[', ']', '\\', '\'', '\"', '\0', '!', '#' };


        public static bool IsValidFileExtensions(string fileExtensions, List<string> fileAllowedExtesions)
        {
           var fileExtension = Path.GetExtension(fileExtensions).Replace(".", "", StringComparison.OrdinalIgnoreCase);
            return fileAllowedExtesions.Contains(fileExtension);
        }

        public static string ValidateFileName(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                return "File name cannot be empty or null.";

            if (fileName.Length > 255)
                return "File name exceeds the maximum allowed length (255 characters).";

            if (fileName.StartsWith("."))
                return "Hidden files are not allowed.";

            if (fileName.EndsWith(" "))
                return "File name should not end with whitespace.";

            if (fileName.Contains("/") || fileName.Contains("\\"))
                return "File name should not contain directory separators.";

            if (fileName.Any(c => char.IsControl(c)))
                return "File name contains control characters.";

            if (fileName.IndexOfAny(SpecialShellCharacters) != -1)
                return "File name contains special shell characters.";

            string nameWithoutExtension = Path.GetFileNameWithoutExtension(fileName).ToUpper();

            if (Regex.IsMatch(fileName, @"\.(php|exe|bat|cmd|sh|js|py|pl|asp|jsp|html|cgi)(\.[a-zA-Z0-9]+)?$", RegexOptions.IgnoreCase))
                return "File name contains a dangerous or misleading extension.";

            return string.Empty;
        }

        private static bool HasPdfText(Stream stream)
        {
            try
            {
                if (stream.CanSeek)
                    stream.Position = 0;
                using var pdf = PdfDocument.Open(stream);


                int pagesToCheck = Math.Min(pdf.NumberOfPages, 3);

                for (int i = 1; i <= pagesToCheck; i++)
                {
                    var page = pdf.GetPage(i);

                    var text = page.Text;
                    if (!string.IsNullOrWhiteSpace(text))
                        return true;

                    var resources = page.GetImages();
                   

                    if (resources.Any())
                        return true;
                }
                return false;
            }
            catch (CryptographicException ex)
            {
                ErrorLogger.LogError("Checking PDF text content (encrypted PDF)", ex);
                return true;
            }
            catch (PdfDocumentFormatException ex)
            {
                ErrorLogger.LogError("Checking PDF text content (malformed PDF)", ex);
                if (ex.Message.Contains("encrypted", StringComparison.OrdinalIgnoreCase) ||
                    ex.Message.Contains("password", StringComparison.OrdinalIgnoreCase) ||
                    ex.Message.Contains("security", StringComparison.OrdinalIgnoreCase) ||
                    ex.Message.Contains("decrypt", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                return false;
            }
            catch (Exception ex)
            {
                ErrorLogger.LogError("Checking PDF text content", ex);
                return false;
            }
        }

        private static bool HasDocxText(Stream stream)
        {
            try
            {
                if (stream.CanSeek)
                    stream.Position = 0;

                using var doc = WordprocessingDocument.Open(stream, false);

                var mainPart = doc.MainDocumentPart;

                if (mainPart == null)
                    return false;

                var body = mainPart.Document?.Body;

                if (body == null)
                    return false;

                if (!string.IsNullOrWhiteSpace(body.InnerText))
                    return true;

                if (mainPart.ImageParts.Any())
                    return true;

                return false;
            }
            catch (System.IO.FileFormatException ex)
            {
                ErrorLogger.LogError("Checking DOCX text content (malformed DOCX)", ex);
                return true;
            }
            catch (Exception ex)
            {
                ErrorLogger.LogError("Checking DOCX text content", ex);
                return false;
            }
        }

        public static bool IsFileHasContent(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return false;

            if (!AllowedContentTypes.Contains(file.ContentType))
                return false;

            string extension = Path.GetExtension(file.FileName).ToLowerInvariant();

            using var stream = file.OpenReadStream();

            return extension switch
            {
                ".pdf" => HasPdfText(stream),
                ".docx" => HasDocxText(stream),
                _ => true
            };
        }


        private static bool IsValidIFormFileContent(IFormFile file)
        {
            var fileExtension = Path.GetExtension(file.FileName).TrimStart('.').ToLowerInvariant();
            using var reader = new BinaryReader(file.OpenReadStream());
            var headerBytes = reader.ReadBytes(8);
            return IsSignatureValid(fileExtension, headerBytes);
        }

        private static bool IsSignatureValid(string fileExtension, byte[] headerBytes)
        {
            if (!FileSignatures.ContainsKey(fileExtension))
                return false;

            return FileSignatures[fileExtension]
                .Any(signature => headerBytes.Take(signature.Length).SequenceEqual(signature));
        }

        public static string Validate(IFormFile file,ClassicDocumentsData documentsData, List<string> allowedExtensions)
        {
            if(!IsValidFileExtensions(documentsData.FileExt, allowedExtensions))
                return "DocumentInvalidExtensionValidation";

            if (!IsFileHasContent(file))
                return "InvalidFileOrBlank";

            if (!IsValidIFormFileContent(file))
                return "Invalid file type or content.";

            var nameValidationMessage = ValidateFileName(documentsData.FileName+documentsData.FileExt);
            if (!string.IsNullOrEmpty(nameValidationMessage))
                return "DmsFileNameSanityValidation";

            return string.Empty;
        }

        public static bool IsValidIFormFile(IFormFile file) => file != null && file.Length > 0;


    }
}
