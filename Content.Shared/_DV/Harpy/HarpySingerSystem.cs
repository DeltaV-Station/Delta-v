using Content.Shared.Actions;

namespace Content.Shared._DV.Harpy
{
    public sealed partial class HarpySingerSystem : EntitySystem
    {
        [Dependency] private SharedActionsSystem _actionsSystem = default!;

        [SubscribeLocalEvent]
        private void OnStartup(EntityUid uid, HarpySingerComponent component, ComponentStartup args)
        {
            _actionsSystem.AddAction(uid, ref component.MidiAction, component.MidiActionId);
        }

        [SubscribeLocalEvent]
        private void OnShutdown(EntityUid uid, HarpySingerComponent component, ComponentShutdown args)
        {
            _actionsSystem.RemoveAction(uid, component.MidiAction);
        }
    }
}
