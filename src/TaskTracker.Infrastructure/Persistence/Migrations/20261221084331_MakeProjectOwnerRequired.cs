using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TaskTracker.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MakeProjectOwnerRequired : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // HAND-EDITED (expand -> BACKFILL -> contract).
            // The scaffolded version set every NULL owner to 00000000-... and left that as the
            // column DEFAULT: an owner that doesn't exist. Instead:
            // 1. Backfill: projects created before auth existed go to the first Admin user.
            //    (Business rule for legacy data: an admin can reassign them later.)
            // 2. If orphans remain (no Admin yet), abort with a clear message instead of
            //    inventing an owner. The whole migration runs in one transaction, so nothing
            //    is half-applied.
            migrationBuilder.Sql(
                """
                UPDATE projects
                SET owner_id = (
                    SELECT ur.user_id
                    FROM user_roles AS ur
                    INNER JOIN roles AS r ON r.id = ur.role_id
                    WHERE r.normalized_name = 'ADMIN'
                    ORDER BY ur.user_id -- Guid v7 = creation order, so this is the OLDEST admin
                    LIMIT 1)
                WHERE owner_id IS NULL;

                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM projects WHERE owner_id IS NULL) THEN
                        RAISE EXCEPTION 'Cannot make projects.owner_id required: ownerless projects exist and there is no Admin user to assign them to. Run the API once in Development (it seeds the admin), then re-run database update.';
                    END IF;
                END $$;
                """);

            // 3. Contract: now that no NULLs remain, enforce NOT NULL. No default value.
            migrationBuilder.AlterColumn<Guid>(
                name: "owner_id",
                table: "projects",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "owner_id",
                table: "projects",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");
        }
    }
}
