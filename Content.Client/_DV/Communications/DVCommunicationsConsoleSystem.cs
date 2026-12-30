using Content.Shared._DV.Communications;
using Robust.Client.GameObjects;

namespace Content.Client._DV.Communications;

public sealed partial class DVCommunicationsConsoleSystem : SharedDVCommunicationsConsoleSystem
{
    [Dependency] private UserInterfaceSystem _userInterface = default!;

    [SubscribeLocalEvent]
    private void OnHandleState(Entity<DVCommunicationsConsoleComponent> ent, ref AfterAutoHandleStateEvent args)
    {
        if (!_userInterface.TryGetOpenUi<DVCommunicationsConsoleBoundUserInterface>(ent.Owner,
                DVCommunicationsConsoleUi.Key,
                out var bui))
            return;

        bui.Update(ent);
    }
}
