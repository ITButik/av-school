using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AvSchool.Data.Migrations
{
    /// <inheritdoc />
    public partial class RestrictClassSectionDeleteFromAcademicRecord : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StudentAcademicRecords_ClassGrades_ClassGradeId",
                table: "StudentAcademicRecords");

            migrationBuilder.DropForeignKey(
                name: "FK_StudentAcademicRecords_Sections_SectionId",
                table: "StudentAcademicRecords");

            migrationBuilder.AddForeignKey(
                name: "FK_StudentAcademicRecords_ClassGrades_ClassGradeId",
                table: "StudentAcademicRecords",
                column: "ClassGradeId",
                principalTable: "ClassGrades",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_StudentAcademicRecords_Sections_SectionId",
                table: "StudentAcademicRecords",
                column: "SectionId",
                principalTable: "Sections",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StudentAcademicRecords_ClassGrades_ClassGradeId",
                table: "StudentAcademicRecords");

            migrationBuilder.DropForeignKey(
                name: "FK_StudentAcademicRecords_Sections_SectionId",
                table: "StudentAcademicRecords");

            migrationBuilder.AddForeignKey(
                name: "FK_StudentAcademicRecords_ClassGrades_ClassGradeId",
                table: "StudentAcademicRecords",
                column: "ClassGradeId",
                principalTable: "ClassGrades",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_StudentAcademicRecords_Sections_SectionId",
                table: "StudentAcademicRecords",
                column: "SectionId",
                principalTable: "Sections",
                principalColumn: "Id");
        }
    }
}
