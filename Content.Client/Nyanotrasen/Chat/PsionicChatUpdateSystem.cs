using Content.Client.Chat.Managers;
using Content.Shared._DV.Psionics.Components;
using Robust.Client.Player;

namespace Content.Client.Nyanotrasen.Chat
{
    public sealed partial class PsionicChatUpdateSystem : EntitySystem
    {
        [Dependency] private IChatManager _chatManager = default!;
        [Dependency] private IPlayerManager _playerManager = default!;

        public PsionicComponent? Player => CompOrNull<PsionicComponent>(_playerManager.LocalPlayer?.ControlledEntity);
        public bool IsPsionic => Player != null;

        [SubscribeLocalEvent]
        private void OnInit(EntityUid uid, PsionicComponent component, ComponentInit args)
        {
            _chatManager.UpdatePermissions();
        }

        [SubscribeLocalEvent]
        private void OnRemove(EntityUid uid, PsionicComponent component, ComponentRemove args)
        {
            _chatManager.UpdatePermissions();
        }
    }
}
