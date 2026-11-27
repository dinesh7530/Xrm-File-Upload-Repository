
namespace XrmFileMigration.Models
{
    public class DocumentProperties
    {
        /// <summary>
        /// It holds the Original File Name
        /// </summary>
        public string? FileName { get; init; }
        /// <summary>
        /// It holds the Original File Name with Extension
        /// </summary>
        public string? FileNameWithExtension { get; init; }
        /// <summary>
        /// It holds the Encrypted File Name which is changed at the time of upload
        /// </summary>
        public string? EncryptedFileName { get; init; }
        /// <summary>
        /// It holds the Encrypted File Name with Extension
        /// </summary>
        public string? EncryptedFileNameWithExtension { get; init; }
        /// <summary>
        /// It holds the File Extension
        /// </summary>
        public string? FileExtension { get; init; }
        /// <summary>
        /// It holds the File Size
        /// </summary>
        public long FileSize { get; init; }

        /// <summary>
        /// It holds the Message
        /// </summary>
        public string? Message { get; init; }
    }
}
