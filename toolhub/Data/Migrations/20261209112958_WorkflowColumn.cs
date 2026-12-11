using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace toolhub.Data.Migrations
{
    /// <inheritdoc />
    public partial class WorkflowColumn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Workflow",
                table: "WorkflowUpvotes");

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowUpvotes_WorkflowId",
                table: "WorkflowUpvotes",
                column: "WorkflowId");

            migrationBuilder.AddForeignKey(
                name: "FK_WorkflowUpvotes_Workflows_WorkflowId",
                table: "WorkflowUpvotes",
                column: "WorkflowId",
                principalTable: "Workflows",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_WorkflowUpvotes_Workflows_WorkflowId",
                table: "WorkflowUpvotes");

            migrationBuilder.DropIndex(
                name: "IX_WorkflowUpvotes_WorkflowId",
                table: "WorkflowUpvotes");

            migrationBuilder.AddColumn<int>(
                name: "Workflow",
                table: "WorkflowUpvotes",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }
    }
}
