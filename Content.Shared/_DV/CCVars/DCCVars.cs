using Robust.Shared.Configuration;

namespace Content.Shared._DV.CCVars;

/// <summary>
/// DeltaV specific cvars.
/// </summary>
[CVarDefs]
// ReSharper disable once InconsistentNaming - Shush you
public sealed partial class DCCVars
{
    /*
     * Glimmer
     */

    /// <summary>
    ///    Whether glimmer is enabled.
    /// </summary>
    public static readonly CVarDef<bool> GlimmerEnabled =
        CVarDef.Create("glimmer.enabled", true, CVar.REPLICATED);

    /// <summary>
    ///     Passive glimmer drain per second.
    ///     Note that this is randomized and this is an average value.
    /// </summary>
    public static readonly CVarDef<float> GlimmerLostPerSecond =
        CVarDef.Create("glimmer.passive_drain_per_second", 0.1f, CVar.SERVERONLY);

    /// <summary>
    ///     Whether random rolls for psionics are allowed.
    ///     Guaranteed psionics will still go through.
    /// </summary>
    public static readonly CVarDef<bool> PsionicRollsEnabled =
        CVarDef.Create("psionics.rolls_enabled", true, CVar.SERVERONLY);

    /// <summary>
    /// Anti-EORG measure. Will add pacified to all players upon round end.
    /// Its not perfect, but gets the job done.
    /// </summary>
    public static readonly CVarDef<bool> RoundEndPacifist =
        CVarDef.Create("game.round_end_pacifist", false, CVar.SERVERONLY);

    /*
     * No EORG
     */

    /// <summary>
    /// Whether the no EORG popup is enabled.
    /// </summary>
    public static readonly CVarDef<bool> RoundEndNoEorgPopup =
        CVarDef.Create("game.round_end_eorg_popup_enabled", true, CVar.SERVER | CVar.REPLICATED);

    /// <summary>
    /// Skip the no EORG popup.
    /// </summary>
    public static readonly CVarDef<bool> SkipRoundEndNoEorgPopup =
        CVarDef.Create("game.skip_round_end_eorg_popup", false, CVar.CLIENTONLY | CVar.ARCHIVE);

    /// <summary>
    /// How long to display the EORG popup for.
    /// </summary>
    public static readonly CVarDef<float> RoundEndNoEorgPopupTime =
        CVarDef.Create("game.round_end_eorg_popup_time", 5f, CVar.SERVER | CVar.REPLICATED);

    /*
     * Auto ACO
     */

    /// <summary>
    /// How long after the announcement before the spare ID is unlocked
    /// </summary>
    public static readonly CVarDef<TimeSpan> SpareIdUnlockDelay =
        CVarDef.Create("game.spare_id.unlock_delay", TimeSpan.FromMinutes(5), CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    /// How long to wait before checking for a captain after roundstart
    /// </summary>
    public static readonly CVarDef<TimeSpan> SpareIdAlertDelay =
        CVarDef.Create("game.spare_id.alert_delay", TimeSpan.FromMinutes(15), CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    /// Determines if the automatic spare ID process should automatically unlock the cabinet
    /// </summary>
    public static readonly CVarDef<bool> SpareIdAutoUnlock =
        CVarDef.Create("game.spare_id.auto_unlock", true, CVar.SERVERONLY | CVar.ARCHIVE);

    /*
     * Station planets
     */

    /// <summary>
    /// Whether stations with a StationPlanetSpawner load their planet (e.g. Lavaland) on mapinit.
    /// </summary>
    public static readonly CVarDef<bool> StationPlanetsEnabled =
        CVarDef.Create("game.station_planets_enabled", true, CVar.SERVERONLY);

    /*
     * Misc.
     */

    /// <summary>
    /// Disables all vision filters for species like Vulpkanin or Harpies. There are good reasons someone might want to disable these.
    /// </summary>
    public static readonly CVarDef<bool> NoVisionFilters =
        CVarDef.Create("accessibility.no_vision_filters", true, CVar.CLIENTONLY | CVar.ARCHIVE);

    /// <summary>
    /// Disables the fullscreen shader at 700+ glimmer.
    /// </summary>
    public static readonly CVarDef<bool> DisableGlimmerShader =
        CVarDef.Create("accessibility.disable_glimmer_shader", false, CVar.CLIENTONLY | CVar.ARCHIVE);

    /// <summary>
    /// Disables all tips for a player.
    /// </summary>
    public static readonly CVarDef<bool> DisableTips =
        CVarDef.Create("game.disable_tips", false, CVar.CLIENTONLY | CVar.ARCHIVE);

    /// <summary>
    /// Disables all tips for ALL PLAYERS.
    /// </summary>
    public static readonly CVarDef<bool> DisableTipsGlobal =
        CVarDef.Create("game.disable_tips_global", false, CVar.ARCHIVE | CVar.SERVER | CVar.REPLICATED);

    /// <summary>
    /// Whether the Shipyard is enabled.
    /// </summary>
    public static readonly CVarDef<bool> Shipyard =
        CVarDef.Create("shuttle.shipyard", true, CVar.SERVERONLY);

    /// <summary>
    /// What year it is in the game. Actual value shown in game is server date + this value.
    /// </summary>
    public static readonly CVarDef<int> YearOffset =
        CVarDef.Create("game.current_year_offset", 550, CVar.SERVERONLY);

    /// <summary>
    /// What species to hide, as a comma seperated list.
    /// </summary>
    public static readonly CVarDef<string> HiddenSpecies =
        CVarDef.Create("species.hidden", "Motorkind", CVar.SERVER | CVar.REPLICATED);

    /// <summary>
    /// Whether a stunned entity will show the stun visuals (seeing stars effect) above their head.
    /// </summary>
    public static readonly CVarDef<bool> ShowStunVisuals =
        CVarDef.Create("game.see_stun_visuals", false, CVar.CLIENTONLY | CVar.ARCHIVE);

    /// <summary>
    /// Whether you see interaction particles
    /// </summary>
    public static readonly CVarDef<bool> HideInteractionParticles =
        CVarDef.Create("game.see_interaction_particles", false, CVar.CLIENTONLY | CVar.ARCHIVE);

    /*
     * Traits
     */

    /// <summary>
    /// Maximum number of traits that can be selected globally.
    /// </summary>
    public static readonly CVarDef<int> MaxTraitCount =
        CVarDef.Create("traits.max_count", 25, CVar.SERVER | CVar.REPLICATED);

    /// <summary>
    /// Maximum trait points available to spend.
    /// Traits with positive cost consume points, negative cost traits grant points.
    /// </summary>
    public static readonly CVarDef<int> MaxTraitPoints =
        CVarDef.Create("traits.max_points", 15, CVar.SERVER | CVar.REPLICATED);

    /// <summary>
    /// Whether to skip showing the disabled traits popup when spawning.
    /// </summary>
    public static readonly CVarDef<bool> SkipDisabledTraitsPopup =
        CVarDef.Create("traits.skip_disabled_traits_popup", false, CVar.CLIENT | CVar.ARCHIVE);

    /*
     * Feedback webhook
     */

    /// <summary>
    ///     Discord webhook URL for getting feedback from players. If empty, will not relay the feedback.
    /// </summary>
    public static readonly CVarDef<string> DiscordPlayerFeedbackWebhook =
        CVarDef.Create("discord.player_feedback_webhook", string.Empty, CVar.SERVERONLY | CVar.CONFIDENTIAL);

    /// <summary>
    ///     Use the admin's Admin OOC color in bwoinks.
    ///     If either the ooc color or this is not set, uses the admin.admin_bwoink_color value.
    /// </summary>
    public static readonly CVarDef<bool> UseAdminOOCColorInBwoinks =
        CVarDef.Create("admin.bwoink_use_admin_ooc_color", false, CVar.SERVERONLY);

    /// <summary>
    ///     If an admin replies to users from discord, should it use their discord role color? (if applicable)
    ///     Overrides DiscordReplyColor and AdminBwoinkColor.
    /// </summary>
    public static readonly CVarDef<bool> UseDiscordRoleColor =
        CVarDef.Create("admin.use_discord_role_color", false, CVar.SERVERONLY);

    /// <summary>
    ///     If an admin replies to users from discord, should it use their discord role name? (if applicable)
    /// </summary>
    public static readonly CVarDef<bool> UseDiscordRoleName =
        CVarDef.Create("admin.use_discord_role_name", false, CVar.SERVERONLY);

    /// <summary>
    ///     The text before an admin's name when replying from discord to indicate they're speaking from discord.
    /// </summary>
    public static readonly CVarDef<string> DiscordReplyPrefix =
        CVarDef.Create("admin.discord_reply_prefix", "(DC) ", CVar.SERVERONLY);

    /// <summary>
    ///     The color of the names of admins. This is the fallback color for admins.
    /// </summary>
    public static readonly CVarDef<string> AdminBwoinkColor =
        CVarDef.Create("admin.admin_bwoink_color", "red", CVar.SERVERONLY);

    /// <summary>
    ///     The color of the names of admins who reply from discord. Leave empty to disable.
    ///     Overrides AdminBwoinkColor.
    /// </summary>
    public static readonly CVarDef<string> DiscordReplyColor =
        CVarDef.Create("admin.discord_reply_color", string.Empty, CVar.SERVERONLY);

    /// <summary>
    ///     The maximum amount of hours that will trigger an admin alert on late join.
    /// </summary>
    public static readonly CVarDef<double> LateJoinAlertMaxHours =
        CVarDef.Create("admin.alerts.latejoin_max_hours", 2.0, CVar.SERVERONLY);

    /// <summary>
    ///    Whether preset cooldowns should be considered by the SecretRuleSystem. Should be true in production.
    ///    False by default to avoid breaking unit tests
    ///    DeltaV specific, but ImpStation preset cooldown code is gated behind this.
    /// </summary>
    public static readonly CVarDef<bool> EnablePresetCooldowns =
        CVarDef.Create("game.enable_preset_cooldowns", false, CVar.SERVERONLY);

    /// <summary>
    ///     The amount of time a player must wait after spawning as a vent critter ghost role before spawning as another one
    /// </summary>
    public static readonly CVarDef<TimeSpan> VentCritterGhostRoleSpawnCooldown =
        CVarDef.Create("ghost.vent_critter_spawn_cooldown", TimeSpan.FromMinutes(3), CVar.SERVERONLY);

    /// <summary>
    /// A string containing a list of newline-separated strings to be highlighted in the chat. Use this instead of Wizden's CVar.
    /// </summary>
    public static readonly CVarDef<string> ChatHighlights =
        CVarDef.Create("deltav.chat.highlights",
            "",
            CVar.CLIENTONLY | CVar.ARCHIVE,
            "A list of newline-separated strings to be highlighted in the chat.");

    /// <summary>
    /// An option to toggle the automatic filling of the highlights with the character's info, if available.
    /// </summary>
    [Obsolete("Use CCVar.ChatAutoFillHighlights instead.")]
    public static readonly CVarDef<bool> ChatAutoFillHighlights =
        CVarDef.Create("deltav.chat.auto_fill_highlights",
            false,
            CVar.CLIENTONLY | CVar.ARCHIVE,
            "Toggles automatically filling the highlights with the character's information.");

    /// <summary>
    /// The color in which the highlights will be displayed.
    /// </summary>
    [Obsolete("Use CCVar.ChatHighlightsColor instead.")]
    public static readonly CVarDef<string> ChatHighlightsColor =
        CVarDef.Create("deltav.chat.highlights_color",
            "#17FFC1FF",
            CVar.CLIENTONLY | CVar.ARCHIVE,
            "The color in which the highlights will be displayed.");

    /// <summary>
    ///    Maximum number of characters in objective summaries.
    /// </summary>
    public static readonly CVarDef<int> MaxObjectiveSummaryLength =
        CVarDef.Create("game.max_objective_summary_length", 256, CVar.SERVER | CVar.REPLICATED);

    /* OOC shuttle vote */

    /// <summary>
    /// How long players should have to vote on the round end shuttle being sent
    /// </summary>
    public static readonly CVarDef<TimeSpan> EmergencyShuttleVoteTime =
        CVarDef.Create("shuttle.vote_time", TimeSpan.FromMinutes(1), CVar.SERVER);

    /*
     * Cosmic Cult
     */
    /// <summary>
    /// How much entropy a convert is worth towards the next monument tier.
    /// </summary>
    public static readonly CVarDef<int> CosmicCultistEntropyValue =
        CVarDef.Create("cosmiccult.cultist_entropy_value", 8, CVar.SERVER);

    /// <summary>
    /// How much of the crew the cult is aiming to convert for a tier 3 monument.
    /// </summary>
    public static readonly CVarDef<int> CosmicCultTargetConversionPercent =
        CVarDef.Create("cosmiccult.target_conversion_percent", 40, CVar.SERVER);

    /// <summary>
    /// How long the timer for the cult's stewardship vote lasts.
    /// </summary>
    public static readonly CVarDef<int> CosmicCultStewardVoteTimer =
        CVarDef.Create("cosmiccult.steward_vote_timer", 80, CVar.SERVER);

    /// <summary>
    /// How long we wait before starting the stewardship vote.
    /// </summary>
    public static readonly CVarDef<int> CosmicCultStewardVoteDelayTimer =
        CVarDef.Create("cosmiccult.steward_vote_delay", 25, CVar.SERVER);

    /// <summary>
    /// The delay between the monument getting upgraded to tier 2 and rifts starting to appear. the monument cannot be upgraded again in this time.
    /// </summary>
    public static readonly CVarDef<int> CosmicCultT2RevealDelaySeconds =
        CVarDef.Create("cosmiccult.t2_reveal_delay_seconds", 30, CVar.SERVER);

    /// <summary>
    /// The delay between the monument getting upgraded to tier 3 and the crew learning of that fact. the monument cannot be upgraded again in this time.
    /// </summary>
    public static readonly CVarDef<int> CosmicCultT3RevealDelaySeconds =
        CVarDef.Create("cosmiccult.t3_reveal_delay_seconds", 180, CVar.SERVER);

    /// <summary>
    /// The delay between the monument getting upgraded to tier 3 and the finale starting.
    /// </summary>
    public static readonly CVarDef<int> CosmicCultFinaleDelaySeconds =
        CVarDef.Create("cosmiccult.extra_entropy_for_finale", 1, CVar.SERVER);

    /// <summary>
    /// Whether the screenshake ported from ES should be disabled.
    /// False by default, so enabled. Players can change this in accessiblity settings.
    /// </summary>
    public static readonly CVarDef<bool> EsScreenshakeDisabled =
        CVarDef.Create("deltav.es_screenshake.disabled", false, CVar.CLIENTONLY | CVar.ARCHIVE);

    /// <summary>
    /// The total time a player has to be SSD to be considered cryoable (stage 3).
    /// Default is 20 minutes. Value should be bigger than <see cref="SsdIndicatorRecentAfterSeconds"/>.
    /// </summary>
    public static readonly CVarDef<float> SsdIndicatorCryoableAfterSeconds =
        CVarDef.Create("deltav.ssd.cryoable_after_seconds", 1200f, CVar.SERVER | CVar.REPLICATED);

    /// <summary>
    /// The total time a player has to be SSD to be considered recently SSD (stage 2).
    /// If the player has been SSD for less than this time, they are considered "very recently" SSD (stage 1).
    /// Default is 5 minutes. Value should be smaller than <see cref="SsdIndicatorCryoableAfterSeconds"/>.
    /// </summary>
    public static readonly CVarDef<float> SsdIndicatorRecentAfterSeconds =
        CVarDef.Create("deltav.ssd.recent_after_seconds", 300f, CVar.SERVER | CVar.REPLICATED);

    /// <summary>
    /// Whether the round end is an OOC vote.
    /// </summary>
    public static readonly CVarDef<bool> RoundEndIsOOCVote =
        CVarDef.Create("deltav.round_end_is_ooc_vote", false, CVar.SERVER);

    /// <summary>
    /// How long the timer for the Conspirator leader vote lasts.
    /// </summary>
    public static readonly CVarDef<int> ConspiratorLeaderVoteTimer =
        CVarDef.Create("conspirator.leader_vote_timer", 60, CVar.SERVER);

    /// <summary>
    /// How long we wait before starting the Conspirator leader vote.
    /// </summary>
    public static readonly CVarDef<int> ConspiratorLeaderVoteDelayTimer =
        CVarDef.Create("conspirator.leader_vote_delay", 150, CVar.SERVER);

    /// <summary>
    /// How long the timer for the Conspirator objective vote lasts.
    /// </summary>
    public static readonly CVarDef<int> ConspiratorObjectiveVoteTimer =
        CVarDef.Create("conspirator.objective_vote_timer", 120, CVar.SERVER);

    /// <summary>
    /// How long we wait before starting the Conspirator objective vote.
    /// </summary>
    public static readonly CVarDef<int> ConspiratorObjectiveVoteDelayTimer =
        CVarDef.Create("conspirator.objective_vote_delay", 25, CVar.SERVER);
}
