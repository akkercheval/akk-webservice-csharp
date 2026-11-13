/*
    AKK Cookie Cutter Catalog - Schema v2
    ------------------------------------------------------------------
    Replaces the original single-table design in
    "akk_kercheval CookieCutters table create.sql".

    SAFETY: This script DROPS and recreates the catalog tables. It refuses to
    run if CookieCutters already contains rows, so it cannot destroy catalog data.

    New in v2:
      Materials               lookup list (replaces the Type CHECK constraint)
      Totes                   storage totes (label, location, contents photo)
      CookieCutterSets        groups of cutters sold as a set (e.g. 5 circles)
      Tags / CookieCutterTags occasion / subject / style tags, many per cutter
      CookieCutterDuplicates  pairs of cutters that are duplicates of each other
      CookieCutters           Type -> MaterialId, plus ToteId, SetId, SetSortOrder,
                              Brand, MaxDimensionInches (computed)

    Deleting a cutter automatically removes its tag links and any duplicate-pair
    rows that mention it. Deleting a set keeps its cutters (they just become
    ungrouped). Totes and Materials cannot be deleted while cutters use them.
*/
USE akk_kercheval;
GO

SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;   -- required for the persisted computed column and its index
SET ANSI_NULLS ON;
GO

-- Safety guard: never wipe a populated catalog.
IF OBJECT_ID(N'dbo.CookieCutters', N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.CookieCutters', N'CookieCutterId') IS NOT NULL
BEGIN
    DECLARE @rows INT;
    EXEC sp_executesql N'SELECT @n = COUNT(*) FROM dbo.CookieCutters', N'@n INT OUTPUT', @n = @rows OUTPUT;
    IF @rows > 0
        THROW 50000, N'CookieCutters contains data. Schema v2 script aborted; write a data-preserving migration instead.', 1;
END
GO

-- Drop in dependency order (children first). Triggers drop with their tables.
DROP TABLE IF EXISTS dbo.CookieCutterDuplicates;
DROP TABLE IF EXISTS dbo.CookieCutterTags;
DROP TABLE IF EXISTS dbo.CookieCutters;
DROP TABLE IF EXISTS dbo.CookieCutterSets;
DROP TABLE IF EXISTS dbo.Tags;
DROP TABLE IF EXISTS dbo.Totes;
DROP TABLE IF EXISTS dbo.Materials;
GO

------------------------------------------------------------------------
-- Materials (lookup)
------------------------------------------------------------------------
CREATE TABLE dbo.Materials
(
    MaterialId  INT           IDENTITY(1,1) NOT NULL,
    Name        NVARCHAR(30)  NOT NULL,

    CONSTRAINT PK_Materials PRIMARY KEY CLUSTERED (MaterialId),
    CONSTRAINT UQ_Materials_Name UNIQUE (Name)
);
GO

INSERT INTO dbo.Materials (Name)
VALUES (N'plastic'), (N'plastic with stamp'), (N'metal'), (N'copper');
GO

------------------------------------------------------------------------
-- Totes (storage)
------------------------------------------------------------------------
CREATE TABLE dbo.Totes
(
    ToteId    INT            IDENTITY(1,1) NOT NULL,
    Label     NVARCHAR(30)   NOT NULL,          -- e.g. 'T07'
    Location  NVARCHAR(100)  NULL,              -- e.g. 'Basement shelf 2'
    Notes     NVARCHAR(MAX)  NULL,              -- e.g. 'Christmas A: trees, stars'
    ImageUrl  NVARCHAR(500)  NULL,              -- optional photo of the tote's contents

    CONSTRAINT PK_Totes PRIMARY KEY CLUSTERED (ToteId),
    CONSTRAINT UQ_Totes_Label UNIQUE (Label)
);
GO

------------------------------------------------------------------------
-- CookieCutterSets (a group of cutters sold together)
------------------------------------------------------------------------
CREATE TABLE dbo.CookieCutterSets
(
    SetId     INT            IDENTITY(1,1) NOT NULL,
    Name      NVARCHAR(100)  NOT NULL,          -- e.g. 'Round cutters, 5 piece'
    Comments  NVARCHAR(MAX)  NULL,

    CONSTRAINT PK_CookieCutterSets PRIMARY KEY CLUSTERED (SetId)
);
GO

CREATE NONCLUSTERED INDEX IX_CookieCutterSets_Name ON dbo.CookieCutterSets (Name);
GO

------------------------------------------------------------------------
-- Tags
------------------------------------------------------------------------
CREATE TABLE dbo.Tags
(
    TagId     INT            IDENTITY(1,1) NOT NULL,
    Name      NVARCHAR(50)   NOT NULL,          -- e.g. 'Christmas', 'tree'
    Category  NVARCHAR(30)   NOT NULL,          -- Occasion | Subject | Style
    Synonyms  NVARCHAR(200)  NULL,              -- comma separated, e.g. 'Xmas, holiday'

    CONSTRAINT PK_Tags PRIMARY KEY CLUSTERED (TagId),
    CONSTRAINT UQ_Tags_Name UNIQUE (Name),
    CONSTRAINT CK_Tags_Category CHECK (Category IN (N'Occasion', N'Subject', N'Style'))
);
GO

------------------------------------------------------------------------
-- CookieCutters
------------------------------------------------------------------------
CREATE TABLE dbo.CookieCutters
(
    CookieCutterId     BIGINT         IDENTITY(1,1) NOT NULL,
    Name               NVARCHAR(100)  NOT NULL,
    LengthInches       DECIMAL(6,2)   NULL,          -- longest direction, e.g. 3.50
    WidthInches        DECIMAL(6,2)   NULL,          -- e.g. 2.25
    MaxDimensionInches AS (
        CASE
            WHEN LengthInches IS NULL THEN WidthInches
            WHEN WidthInches  IS NULL THEN LengthInches
            WHEN LengthInches >= WidthInches THEN LengthInches
            ELSE WidthInches
        END
    ) PERSISTED,                                     -- for "3 to 4 inch" searches
    MaterialId         INT            NOT NULL,
    Brand              NVARCHAR(100)  NULL,
    Color              NVARCHAR(25)   NULL,          -- mainly to tell plastic cutters apart
    HasImprint         BIT            NOT NULL
        CONSTRAINT DF_CookieCutters_HasImprint DEFAULT (0),  -- presses a design into the cookie
    ToteId             INT            NULL,
    SetId              INT            NULL,
    SetSortOrder       INT            NULL,          -- position within the set (largest = 1, etc.)
    Comments           NVARCHAR(MAX)  NULL,
    DateAcquired       DATE           NULL,
    ImageUrl           NVARCHAR(500)  NULL,
    CreatedAt          DATETIME2(0)   NOT NULL
        CONSTRAINT DF_CookieCutters_CreatedAt DEFAULT (SYSUTCDATETIME()),
    UpdatedAt          DATETIME2(0)   NOT NULL
        CONSTRAINT DF_CookieCutters_UpdatedAt DEFAULT (SYSUTCDATETIME()),
    CreatedBy          NVARCHAR(100)  NULL,
    UpdatedBy          NVARCHAR(100)  NULL,

    CONSTRAINT PK_CookieCutters PRIMARY KEY CLUSTERED (CookieCutterId),
    -- All NO ACTION on purpose: the INSTEAD OF DELETE trigger below cannot coexist
    -- with cascading referential actions defined on this table.
    CONSTRAINT FK_CookieCutters_Materials FOREIGN KEY (MaterialId) REFERENCES dbo.Materials (MaterialId),
    CONSTRAINT FK_CookieCutters_Totes     FOREIGN KEY (ToteId)     REFERENCES dbo.Totes (ToteId),
    CONSTRAINT FK_CookieCutters_Sets      FOREIGN KEY (SetId)      REFERENCES dbo.CookieCutterSets (SetId),
    CONSTRAINT CK_CookieCutters_Sizes CHECK (
        (LengthInches IS NULL OR LengthInches > 0) AND (WidthInches IS NULL OR WidthInches > 0)
    )
);
GO

CREATE NONCLUSTERED INDEX IX_CookieCutters_Name        ON dbo.CookieCutters (Name);
CREATE NONCLUSTERED INDEX IX_CookieCutters_MaxDim      ON dbo.CookieCutters (MaxDimensionInches);
CREATE NONCLUSTERED INDEX IX_CookieCutters_ToteId      ON dbo.CookieCutters (ToteId);
CREATE NONCLUSTERED INDEX IX_CookieCutters_SetId       ON dbo.CookieCutters (SetId, SetSortOrder);
CREATE NONCLUSTERED INDEX IX_CookieCutters_MaterialId  ON dbo.CookieCutters (MaterialId);
GO

------------------------------------------------------------------------
-- CookieCutterTags (many-to-many)
------------------------------------------------------------------------
CREATE TABLE dbo.CookieCutterTags
(
    CookieCutterId  BIGINT  NOT NULL,
    TagId           INT     NOT NULL,

    CONSTRAINT PK_CookieCutterTags PRIMARY KEY CLUSTERED (CookieCutterId, TagId),
    CONSTRAINT FK_CookieCutterTags_CookieCutters FOREIGN KEY (CookieCutterId)
        REFERENCES dbo.CookieCutters (CookieCutterId) ON DELETE CASCADE,
    CONSTRAINT FK_CookieCutterTags_Tags FOREIGN KEY (TagId)
        REFERENCES dbo.Tags (TagId) ON DELETE CASCADE
);
GO

-- Supports "all cutters with tag X"
CREATE NONCLUSTERED INDEX IX_CookieCutterTags_TagId ON dbo.CookieCutterTags (TagId, CookieCutterId);
GO

------------------------------------------------------------------------
-- CookieCutterDuplicates (pairs of cutters that duplicate each other)
------------------------------------------------------------------------
-- A pair is stored once, with the smaller id in CookieCutterIdA. The CHECK also
-- prevents a cutter being a duplicate of itself.
CREATE TABLE dbo.CookieCutterDuplicates
(
    CookieCutterIdA  BIGINT  NOT NULL,
    CookieCutterIdB  BIGINT  NOT NULL,

    CONSTRAINT PK_CookieCutterDuplicates PRIMARY KEY CLUSTERED (CookieCutterIdA, CookieCutterIdB),
    CONSTRAINT CK_CookieCutterDuplicates_Order CHECK (CookieCutterIdA < CookieCutterIdB),
    CONSTRAINT FK_CookieCutterDuplicates_A FOREIGN KEY (CookieCutterIdA) REFERENCES dbo.CookieCutters (CookieCutterId),
    CONSTRAINT FK_CookieCutterDuplicates_B FOREIGN KEY (CookieCutterIdB) REFERENCES dbo.CookieCutters (CookieCutterId)
);
GO

-- Supports "is cutter X a duplicate of anything?" from the B side
CREATE NONCLUSTERED INDEX IX_CookieCutterDuplicates_B ON dbo.CookieCutterDuplicates (CookieCutterIdB);
GO

------------------------------------------------------------------------
-- Triggers
------------------------------------------------------------------------

-- Keep UpdatedAt current (same behavior as v1).
CREATE TRIGGER dbo.TR_CookieCutters_UpdateTimestamp
ON dbo.CookieCutters
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE c
    SET UpdatedAt = SYSUTCDATETIME()
    FROM dbo.CookieCutters c
    INNER JOIN inserted i ON c.CookieCutterId = i.CookieCutterId;
END;
GO

-- Deleting a cutter also removes any duplicate-pair rows that mention it.
-- (Both ids reference CookieCutters, and SQL Server does not allow two cascading
-- foreign keys from one table to the same parent, so this is done in a trigger.)
-- Tag links are removed by their ON DELETE CASCADE foreign key.
CREATE TRIGGER dbo.TR_CookieCutters_Delete
ON dbo.CookieCutters
INSTEAD OF DELETE
AS
BEGIN
    SET NOCOUNT ON;

    DELETE d
    FROM dbo.CookieCutterDuplicates d
    WHERE d.CookieCutterIdA IN (SELECT CookieCutterId FROM deleted)
       OR d.CookieCutterIdB IN (SELECT CookieCutterId FROM deleted);

    -- Counting on again so the caller sees the real number of cutters deleted.
    SET NOCOUNT OFF;

    DELETE c
    FROM dbo.CookieCutters c
    WHERE c.CookieCutterId IN (SELECT CookieCutterId FROM deleted);
END;
GO

-- Deleting a set keeps its cutters; they simply become ungrouped.
CREATE TRIGGER dbo.TR_CookieCutterSets_Delete
ON dbo.CookieCutterSets
INSTEAD OF DELETE
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE c
    SET SetId = NULL, SetSortOrder = NULL
    FROM dbo.CookieCutters c
    WHERE c.SetId IN (SELECT SetId FROM deleted);

    SET NOCOUNT OFF;

    DELETE s
    FROM dbo.CookieCutterSets s
    WHERE s.SetId IN (SELECT SetId FROM deleted);
END;
GO
