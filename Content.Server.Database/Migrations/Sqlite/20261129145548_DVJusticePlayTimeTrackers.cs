// DeltaV - Justice Playtime Trackers updates
// Lawyer -> Attorney
// Give Armorer 10 hours of playtime or less based on the playtime of the Warden job
// Detective -> JusticeDetective

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Content.Server.Database.Migrations.Sqlite
{
    /// <inheritdoc />
    public partial class DVJusticePlayTimeTrackers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Lawyer -> Attorney
            migrationBuilder.Sql("""
                UPDATE OR REPLACE play_time
                SET tracker = 'JobAttorney'
                WHERE tracker = 'JobLawyer';
                """);

            // Detective -> JusticeDetective
            migrationBuilder.Sql("""
                UPDATE OR REPLACE play_time
                SET tracker = 'JobJusticeDetective'
                WHERE tracker = 'JobDetective';
                """);

            migrationBuilder.Sql("""
                INSERT OR REPLACE INTO play_time (player_id, tracker, time_spent)
                SELECT
                    player_id,
                    'JobArmorer',
                    CASE
                        -- Since this is a string, it needs to be done manually.
                        -- Format: [d.]hh:mm:ss[.fffffff]
                        -- If >= 1 day
                        WHEN instr(substr(time_spent, 1, instr(time_spent, ':')), '.') > 0
                        -- OR if >= 10 hours
                          OR CAST(substr(time_spent, 1, instr(time_spent, ':') - 1) AS INTEGER) >= 10
                        -- Clamp time to 10 hours
                        THEN '10:00:00'
                        -- Otherwise copy the time spent from Warden
                        ELSE time_spent
                    END
                FROM play_time
                WHERE tracker = 'JobWarden';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Attorney -> Lawyer
            migrationBuilder.Sql("""
                UPDATE OR REPLACE play_time
                SET tracker = 'JobLawyer'
                WHERE tracker = 'JobAttorney';
                """);
            // JusticeDetective -> Detective
            migrationBuilder.Sql("""
                UPDATE OR REPLACE play_time
                SET tracker = 'JobDetective'
                WHERE tracker = 'JobJusticeDetective';
                """);
            // Remove Armorer playtime
            migrationBuilder.Sql("""
                DELETE FROM play_time
                WHERE tracker = 'JobArmorer';
                """);
        }
    }
}
