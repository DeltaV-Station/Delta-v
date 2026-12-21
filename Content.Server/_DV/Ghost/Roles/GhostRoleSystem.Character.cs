using Content.Server.Administration.Commands;
using Content.Server.Clothing.Systems;
using Content.Server.Ghost.Roles.Components;
using Content.Shared.Ghost;
using Content.Server.Preferences.Managers;
using Content.Server.Station.Systems;
using Content.Shared.Mind.Components;
using Content.Shared.Preferences;

namespace Content.Server.Ghost.Roles
{
    public sealed partial class GhostRoleSystem
    {
        [Dependency] private IServerPreferencesManager _prefs = default!;
        [Dependency] private OutfitSystem _outfit = default!;
        [Dependency] private StationSpawningSystem _stationSpawning = default!;

        private void OnSpawnerTakeCharacter(Entity<GhostRoleCharacterSpawnerComponent> ent,
            ref TakeGhostRoleEvent args)
        {
            var uid = ent.Owner;
            var component = ent.Comp;

            if (!TryComp(uid, out GhostRoleComponent? ghostRole) ||
                ghostRole.Taken)
            {
                args.TookRole = false;
                return;
            }

            var character = (HumanoidCharacterProfile) _prefs.GetPreferences(args.Player.UserId).SelectedCharacter;

            var mob = _stationSpawning.SpawnPlayerMob(Transform(uid).Coordinates, null, character, null);
            _transform.AttachToGridOrMap(mob);

            var spawnedEvent = new GhostRoleSpawnerUsedEvent(uid, mob);
            RaiseLocalEvent(mob, ref spawnedEvent);

            EnsureComp<MindContainerComponent>(mob);

            GhostRoleInternalCreateMindAndTransfer(args.Player, uid, mob, ghostRole);

            _outfit.SetOutfit(mob, component.OutfitPrototype);

            EntityManager.AddComponents(mob, component.AddedComponents);

            if (++component.CurrentTakeovers < component.AvailableTakeovers)
            {
                args.TookRole = true;
                return;
            }

            ghostRole.Taken = true;

            if (component.DeleteOnSpawn)
                QueueDel(uid);

            args.TookRole = true;
        }
    }
}
