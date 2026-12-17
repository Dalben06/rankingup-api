-- =============================================================================
-- 0002 - Users: the accounts behind sign-up and sign-in (plan step 3.4a).
--    Read and written by the Dapper user store of ASP.NET Core Identity core
--    (tech plan decision 8). The email is also the Identity user name.
--    One account is one player (R2): PlayerId is required and unique.
--    Inherits: AuditEntity → Entity
-- =============================================================================
CREATE TABLE Users (
    Id                  SERIAL       NOT NULL,
    UUId                UUID         NOT NULL,
    -- own columns
    PlayerId            INTEGER      NOT NULL,
    Email               VARCHAR(256) NOT NULL,
    NormalizedEmail     VARCHAR(256) NOT NULL,
    PasswordHash        TEXT,
    SecurityStamp       TEXT,
    LockoutEnabled      BOOLEAN      NOT NULL DEFAULT TRUE,
    LockoutEnd          TIMESTAMPTZ,
    AccessFailedCount   INTEGER      NOT NULL DEFAULT 0,
    -- audit columns (AuditEntity)
    CreateDate          TIMESTAMPTZ  NOT NULL,
    CreatePersonId      INTEGER      NOT NULL,
    UpdateDate          TIMESTAMPTZ  NOT NULL,
    UpdatePersonId      INTEGER      NOT NULL,
    IsDeleted           BOOLEAN      NOT NULL DEFAULT FALSE,
    DeleteDate          TIMESTAMPTZ,
    DeletePersonId      INTEGER,

    CONSTRAINT PK_Users                 PRIMARY KEY (Id),
    CONSTRAINT UQ_Users_UUId            UNIQUE (UUId),
    CONSTRAINT UQ_Users_NormalizedEmail UNIQUE (NormalizedEmail),
    CONSTRAINT UQ_Users_PlayerId        UNIQUE (PlayerId),
    CONSTRAINT FK_Users_Players         FOREIGN KEY (PlayerId) REFERENCES Players(Id)
);
