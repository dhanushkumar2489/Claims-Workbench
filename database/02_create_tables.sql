/*
    02_create_tables.sql
    Creates the ClaimsWorkbench schema.

    Run after 01_create_database.sql:
        sqlcmd -S "(localdb)\MSSQLLocalDB" -d ClaimsWorkbench -i database\02_create_tables.sql

    WARNING: re-running this script DROPS and recreates all tables (all data is lost).
    That is intentional so the script doubles as a "reset" for local development.

    Conventions
    - Enum-like values (status, type, ...) are stored as readable strings and guarded by CHECK constraints.
      The allowed values must match the C# enums in ClaimsWorkbench.Api/Data/Entities.
    - Claims.Version is the optimistic-concurrency token. The API sends the version it read,
      and the update only succeeds if it still matches, after which the API increments it.
    - Money is DECIMAL(18,2) in the policy's currency. There is no currency conversion (see README "Known gaps").
    - All timestamps are UTC (DATETIME2).
*/
USE ClaimsWorkbench;
GO

SET NOCOUNT ON;
GO

-- Drop in reverse dependency order
DROP TABLE IF EXISTS dbo.Communications;
DROP TABLE IF EXISTS dbo.ClaimDocuments;
DROP TABLE IF EXISTS dbo.ClaimEvents;
DROP TABLE IF EXISTS dbo.Claims;
DROP TABLE IF EXISTS dbo.Policies;
DROP TABLE IF EXISTS dbo.Claimants;
GO

/* ---------------------------------------------------------------- Claimants */
CREATE TABLE dbo.Claimants
(
    Id           INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Claimants PRIMARY KEY,
    FullName     NVARCHAR(150)     NOT NULL,
    Email        NVARCHAR(256)     NULL,
    Phone        NVARCHAR(30)      NULL,
    AddressLine  NVARCHAR(200)     NULL,
    City         NVARCHAR(100)     NULL,
    Country      NVARCHAR(100)     NULL
);
GO

/* ---------------------------------------------------------------- Policies */
CREATE TABLE dbo.Policies
(
    Id             INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Policies PRIMARY KEY,
    PolicyNumber   NVARCHAR(30)      NOT NULL CONSTRAINT UQ_Policies_PolicyNumber UNIQUE,
    ClaimantId     INT               NOT NULL CONSTRAINT FK_Policies_Claimants REFERENCES dbo.Claimants(Id),
    Market         NVARCHAR(50)      NOT NULL,
    ProductType    NVARCHAR(20)      NOT NULL,
    Currency       CHAR(3)           NOT NULL,
    CoverageLimit  DECIMAL(18,2)     NOT NULL,
    Excess         DECIMAL(18,2)     NOT NULL CONSTRAINT DF_Policies_Excess DEFAULT (0),
    StartDate      DATE              NOT NULL,
    EndDate        DATE              NOT NULL,

    CONSTRAINT CK_Policies_ProductType CHECK (ProductType IN (N'Motor', N'Property', N'Travel')),
    CONSTRAINT CK_Policies_Amounts     CHECK (CoverageLimit >= 0 AND Excess >= 0),
    CONSTRAINT CK_Policies_Dates       CHECK (EndDate > StartDate)
);
GO

CREATE INDEX IX_Policies_ClaimantId ON dbo.Policies (ClaimantId);
GO

/* ---------------------------------------------------------------- Claims */
CREATE TABLE dbo.Claims
(
    Id                 INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Claims PRIMARY KEY,
    ClaimNumber        NVARCHAR(30)      NOT NULL CONSTRAINT UQ_Claims_ClaimNumber UNIQUE,
    PolicyId           INT               NOT NULL CONSTRAINT FK_Claims_Policies REFERENCES dbo.Policies(Id),
    ClaimType          NVARCHAR(20)      NOT NULL,
    Status             NVARCHAR(30)      NOT NULL CONSTRAINT DF_Claims_Status DEFAULT (N'Submitted'),
    Description        NVARCHAR(2000)    NOT NULL,
    IncidentDate       DATE              NOT NULL,
    IncidentLocation   NVARCHAR(200)     NULL,
    ReportedAt         DATETIME2(0)      NOT NULL,
    EstimatedAmount    DECIMAL(18,2)     NOT NULL CONSTRAINT DF_Claims_EstimatedAmount DEFAULT (0),
    PaidAmount         DECIMAL(18,2)     NOT NULL CONSTRAINT DF_Claims_PaidAmount DEFAULT (0),
    AssignedAdjuster   NVARCHAR(100)     NULL,
    LiabilityDecision  NVARCHAR(20)      NOT NULL CONSTRAINT DF_Claims_LiabilityDecision DEFAULT (N'Pending'),
    LiabilityPercent   TINYINT           NULL,
    LiabilityNotes     NVARCHAR(1000)    NULL,
    CreatedAt          DATETIME2(0)      NOT NULL CONSTRAINT DF_Claims_CreatedAt DEFAULT (SYSUTCDATETIME()),
    UpdatedAt          DATETIME2(0)      NOT NULL CONSTRAINT DF_Claims_UpdatedAt DEFAULT (SYSUTCDATETIME()),
    Version            INT               NOT NULL CONSTRAINT DF_Claims_Version DEFAULT (1),

    CONSTRAINT CK_Claims_ClaimType CHECK (ClaimType IN (N'Motor', N'Property', N'Travel')),
    CONSTRAINT CK_Claims_Status    CHECK (Status IN (N'Submitted', N'UnderReview', N'AwaitingDocuments',
                                                     N'Approved', N'AwaitingPayment', N'Closed', N'Rejected')),
    CONSTRAINT CK_Claims_Liability CHECK (LiabilityDecision IN (N'Pending', N'Accepted', N'Partial', N'Denied')),
    CONSTRAINT CK_Claims_LiabilityPercent CHECK (LiabilityPercent IS NULL OR LiabilityPercent BETWEEN 0 AND 100),
    CONSTRAINT CK_Claims_Amounts   CHECK (EstimatedAmount >= 0 AND PaidAmount >= 0),
    CONSTRAINT CK_Claims_Version   CHECK (Version >= 1)
);
GO

CREATE INDEX IX_Claims_PolicyId   ON dbo.Claims (PolicyId);
CREATE INDEX IX_Claims_Status     ON dbo.Claims (Status);
CREATE INDEX IX_Claims_ReportedAt ON dbo.Claims (ReportedAt DESC);
GO

/* ---------------------------------------------------------------- ClaimEvents (audit trail / timeline) */
CREATE TABLE dbo.ClaimEvents
(
    Id           INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ClaimEvents PRIMARY KEY,
    ClaimId      INT               NOT NULL CONSTRAINT FK_ClaimEvents_Claims REFERENCES dbo.Claims(Id) ON DELETE CASCADE,
    EventType    NVARCHAR(30)      NOT NULL,
    FromStatus   NVARCHAR(30)      NULL,
    ToStatus     NVARCHAR(30)      NULL,
    Comment      NVARCHAR(1000)    NULL,
    PerformedBy  NVARCHAR(100)     NOT NULL,
    OccurredAt   DATETIME2(0)      NOT NULL CONSTRAINT DF_ClaimEvents_OccurredAt DEFAULT (SYSUTCDATETIME()),

    CONSTRAINT CK_ClaimEvents_EventType CHECK (EventType IN (N'Created', N'StatusChanged',
                                                             N'DocumentUploaded', N'CommunicationLogged'))
);
GO

CREATE INDEX IX_ClaimEvents_ClaimId_OccurredAt ON dbo.ClaimEvents (ClaimId, OccurredAt DESC);
GO

/* ---------------------------------------------------------------- ClaimDocuments (metadata; file lives in uploads/) */
CREATE TABLE dbo.ClaimDocuments
(
    Id                INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ClaimDocuments PRIMARY KEY,
    ClaimId           INT               NOT NULL CONSTRAINT FK_ClaimDocuments_Claims REFERENCES dbo.Claims(Id) ON DELETE CASCADE,
    OriginalFileName  NVARCHAR(255)     NOT NULL,
    StoredFileName    NVARCHAR(100)     NOT NULL CONSTRAINT UQ_ClaimDocuments_StoredFileName UNIQUE,
    ContentType       NVARCHAR(100)     NOT NULL,
    SizeBytes         BIGINT            NOT NULL,
    UploadedBy        NVARCHAR(100)     NOT NULL,
    UploadedAt        DATETIME2(0)      NOT NULL CONSTRAINT DF_ClaimDocuments_UploadedAt DEFAULT (SYSUTCDATETIME()),

    CONSTRAINT CK_ClaimDocuments_Size CHECK (SizeBytes > 0)
);
GO

CREATE INDEX IX_ClaimDocuments_ClaimId ON dbo.ClaimDocuments (ClaimId);
GO

/* ---------------------------------------------------------------- Communications */
CREATE TABLE dbo.Communications
(
    Id             INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Communications PRIMARY KEY,
    ClaimId        INT               NOT NULL CONSTRAINT FK_Communications_Claims REFERENCES dbo.Claims(Id) ON DELETE CASCADE,
    Direction      NVARCHAR(10)      NOT NULL,
    RecipientType  NVARCHAR(20)      NOT NULL,
    Recipient      NVARCHAR(150)     NOT NULL,
    Subject        NVARCHAR(200)     NOT NULL,
    Body           NVARCHAR(4000)    NOT NULL,
    SentBy         NVARCHAR(100)     NOT NULL,
    SentAt         DATETIME2(0)      NOT NULL CONSTRAINT DF_Communications_SentAt DEFAULT (SYSUTCDATETIME()),

    CONSTRAINT CK_Communications_Direction     CHECK (Direction IN (N'Outbound', N'Inbound')),
    CONSTRAINT CK_Communications_RecipientType CHECK (RecipientType IN (N'Claimant', N'Repairer'))
);
GO

CREATE INDEX IX_Communications_ClaimId_SentAt ON dbo.Communications (ClaimId, SentAt DESC);
GO

PRINT 'ClaimsWorkbench tables created.';
GO
