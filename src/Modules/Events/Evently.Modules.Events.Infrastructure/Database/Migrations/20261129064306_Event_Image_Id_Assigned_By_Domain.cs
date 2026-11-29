using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Evently.Modules.Events.Infrastructure.Database.Migrations;

/// <summary>
/// Model-only: event image ids are assigned by the domain (ValueGeneratedNever). No schema change; the column
/// never had a database default.
/// </summary>
public partial class Event_Image_Id_Assigned_By_Domain : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // No schema change: only the model snapshot records that the domain assigns the id.
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Nothing to undo.
    }
}
