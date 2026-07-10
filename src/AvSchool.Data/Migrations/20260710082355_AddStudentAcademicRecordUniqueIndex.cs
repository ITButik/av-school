using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AvSchool.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddStudentAcademicRecordUniqueIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_StudentAcademicRecords_StudentId",
                table: "StudentAcademicRecords");

            migrationBuilder.CreateIndex(
                name: "ux_academic_record_student_year",
                table: "StudentAcademicRecords",
                columns: new[] { "StudentId", "AcademicYearId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_academic_record_student_year",
                table: "StudentAcademicRecords");

            migrationBuilder.CreateIndex(
                name: "IX_StudentAcademicRecords_StudentId",
                table: "StudentAcademicRecords",
                column: "StudentId");
        }
    }
}
