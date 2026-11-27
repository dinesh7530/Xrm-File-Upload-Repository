------------------------------ Use Domain Database --------------------------

IF NOT EXISTS (
    SELECT 1
    FROM sys.tables
    WHERE name = 'DocumentUploadConfigurations'
      AND schema_id = SCHEMA_ID('dm')
)
BEGIN
    CREATE TABLE dm.DocumentUploadConfigurations
    (
        Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        DMSId INT NOT NULL,
        WorkFlowId INT NOT NULL,
        DocumentPath NVARCHAR(2000) NOT NULL,
        IsProcessed BIT NULL,
        TotalFiles INT NULL,
        SuccessFiles INT NULL,
        FailedFiles INT NULL,
        Disabled BIT NOT NULL
    );
END




--------------------------- Insert to Document Upload configuration to process files -----------------------------

INSERT INTO dm.DocumentUploadConfigurations
(
    DMSId,
    WorkFlowId,
    DocumentPath,
    IsProcessed,
    TotalFiles,
    SuccessFiles,
    FailedFiles,
    Disabled
)
SELECT 
    DMSId,
    WorkFlowId,
    '' AS DocumentPath, -- Documents folder path like 'D:\NextGen Utlities\Assets\SourceFolder'
    0 AS IsProcessed,
    NULL AS TotalFiles,
    NULL AS SuccessFiles,
    NULL AS FailedFiles,
    0 AS Disabled
FROM dm.UploadedDocumentsData
GROUP BY DMSId, WorkFlowId
