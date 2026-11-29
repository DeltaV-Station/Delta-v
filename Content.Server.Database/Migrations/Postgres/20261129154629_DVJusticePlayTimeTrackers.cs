// DeltaV - Justice Playtime Trackers updates
// Lawyer -> Attorney
// Give Armorer 10 hours of playtime or less based on the playtime of the Warden job
// Detective -> JusticeDetective

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Content.Server.Database.Migrations.Postgres
{
    /// <inheritdoc />
    public partial class DVJusticePlayTimeTrackers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Lawyer -> Attorney
            migrationBuilder.Sql("""
                -- Delete existing playtime if it exists (it should not exist)
                -- Done to avoid conflict
                DELETE FROM play_time
                WHERE tracker = 'JobAttorney';

                -- Update Lawyer to Attorney
                UPDATE play_time
                SET tracker = 'JobAttorney'
                WHERE tracker = 'JobLawyer';
                """);

            // Detective -> JusticeDetective
            migrationBuilder.Sql("""
                DELETE FROM play_time
                WHERE tracker = 'JobJusticeDetective';

                UPDATE play_time
                SET tracker = 'JobJusticeDetective'
                WHERE tracker = 'JobDetective';
                """);

            migrationBuilder.Sql("""
                -- Delete existing Armorer playtime if it exists (it should not exist)
                DELETE FROM play_time
                WHERE tracker = 'JobArmorer';

                -- Insert Armorer playtime based on Warden playtime
                INSERT INTO play_time (player_id, tracker, time_spent)
                SELECT
                    player_id,
                    'JobArmorer',
                    -- Clamp time to 10 hours
                    LEAST(time_spent, INTERVAL '10 hours')
                FROM play_time
                WHERE tracker = 'JobWarden';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Attorney -> Lawyer
            migrationBuilder.Sql("""
                DELETE FROM play_time
                WHERE tracker = 'JobLawyer';

                UPDATE play_time
                SET tracker = 'JobLawyer'
                WHERE tracker = 'JobAttorney';
                """);
            // JusticeDetective -> Detective
            migrationBuilder.Sql("""
                DELETE FROM play_time
                WHERE tracker = 'JobDetective';

                UPDATE play_time
                SET tracker = 'JobDetective'
                WHERE tracker = 'JobJusticeDetective';
                """);
            // Delete Armorer playtime
            migrationBuilder.Sql("""
                DELETE FROM play_time
                WHERE tracker = 'JobArmorer';
                """);
        }
    }
}
