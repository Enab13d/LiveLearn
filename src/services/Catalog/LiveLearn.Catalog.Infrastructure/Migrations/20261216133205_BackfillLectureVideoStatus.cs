using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LiveLearn.Catalog.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class BackfillLectureVideoStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // CourseEnrollmentProjectionAndLectureVideo filled lectures that already existed with an empty
            // VideoStatus; the domain's initial status is None.
            migrationBuilder.Sql("""UPDATE lectures SET "VideoStatus" = 'None' WHERE "VideoStatus" = '';""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Nothing to undo: an empty status was never valid.
        }
    }
}
