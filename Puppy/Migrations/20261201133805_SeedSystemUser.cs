using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Puppy.Migrations
{
    /// <summary>
    /// UserRepository.Register sends a welcome message from the system user with Id = 0,
    /// so that row must exist. Its password is a hash of a random value, so it cannot log in.
    /// </summary>
    public partial class SeedSystemUser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                INSERT INTO "Users" ("Id", "Avatar", "Username", "FirstName", "LastName", "Email", "Password")
                OVERRIDING SYSTEM VALUE
                VALUES (0, '', 'petpaw', 'PetPaw', '', 'system@petpaw.local',
                        '$2a$12$FDYxN3YIPkhRRBwObwIJhODIsheBMzpwsOYVb7d9u9NwpkhWfrZhq')
                ON CONFLICT ("Id") DO NOTHING;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""DELETE FROM "Users" WHERE "Id" = 0;""");
        }
    }
}
