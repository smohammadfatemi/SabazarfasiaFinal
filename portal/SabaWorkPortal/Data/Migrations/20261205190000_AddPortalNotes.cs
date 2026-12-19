using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SabaWorkPortal.Data;

#nullable disable

namespace SabaWorkPortal.Data.Migrations;

[DbContext(typeof(PortalDbContext))]
[Migration("20261205190000_AddPortalNotes")]
public partial class AddPortalNotes : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF OBJECT_ID(N'dbo.Notes', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[Notes] (
                    [Id] int IDENTITY(1,1) NOT NULL,
                    [CompanyId] int NOT NULL,
                    [UserId] nvarchar(450) NOT NULL,
                    [Title] nvarchar(160) NOT NULL,
                    [Body] nvarchar(4000) NOT NULL,
                    [ReminderAtUtc] datetime2 NULL,
                    [IsCompleted] bit NOT NULL,
                    [CreatedAtUtc] datetime2 NOT NULL,
                    [UpdatedAtUtc] datetime2 NOT NULL,
                    CONSTRAINT [PK_Notes] PRIMARY KEY ([Id])
                );
            END;

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Notes_CompanyId_UserId_IsCompleted_ReminderAtUtc' AND object_id = OBJECT_ID(N'dbo.Notes'))
                CREATE INDEX [IX_Notes_CompanyId_UserId_IsCompleted_ReminderAtUtc] ON [dbo].[Notes] ([CompanyId], [UserId], [IsCompleted], [ReminderAtUtc]);
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Forward-only compatibility migration: preserve notes across historical migration lineages.
    }
}
