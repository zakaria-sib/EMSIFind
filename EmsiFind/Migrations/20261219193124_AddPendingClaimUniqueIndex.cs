using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EmsiFind.Migrations;

/// <inheritdoc />
public partial class _20261219193124_AddPendingClaimUniqueIndex : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "UX_Claims_ItemId_ClaimantId_Pending",
            table: "Claims",
            columns: new[] { "ItemId", "ClaimantId" },
            unique: true,
            filter: "[Status] = 'Pending'");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "UX_Claims_ItemId_ClaimantId_Pending",
            table: "Claims");
    }
}
