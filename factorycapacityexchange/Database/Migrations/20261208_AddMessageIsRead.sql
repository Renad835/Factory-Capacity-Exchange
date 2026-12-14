-- Adds per-message read tracking without changing existing message content or relationships.
-- Existing rows are marked read; newly inserted rows default to unread.
SET XACT_ABORT ON;

IF OBJECT_ID(N'dbo.Messages', N'U') IS NULL
    THROW 51000, 'dbo.Messages was not found; message read tracking was not applied.', 1;

IF COL_LENGTH(N'dbo.Messages', N'IsRead') IS NOT NULL
    THROW 51001, 'dbo.Messages.IsRead already exists; this migration must not be rerun.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    ALTER TABLE [dbo].[Messages]
        ADD [IsRead] bit NULL;

    -- Run the statements that reference the newly added column as a new batch so
    -- SQL Server resolves IsRead after the ALTER TABLE above has taken effect.
    EXEC sys.sp_executesql N'
        UPDATE [dbo].[Messages]
            SET [IsRead] = 1;

        ALTER TABLE [dbo].[Messages]
            ALTER COLUMN [IsRead] bit NOT NULL;

        ALTER TABLE [dbo].[Messages]
            ADD CONSTRAINT [DF_Messages_IsRead] DEFAULT ((0)) FOR [IsRead];
    ';

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;
