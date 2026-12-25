using Content.Client.SubFloor;
using Content.Shared._DV.NodeCrawl;
using Robust.Client.Player;
using Robust.Shared.Player;

namespace Content.Client._DV.NodeCrawl;

public sealed partial class NodeCrawlSystem : SharedNodeCrawlSystem
{
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private SubFloorHideSystem _subfloor = default!;

    [SubscribeLocalEvent]
    private void OnAttached(Entity<NodeCrawlerComponent> ent, ref LocalPlayerAttachedEvent args)
    {
        if (ent.Comp.Mover is not null)
            _subfloor.Types = ent.Comp.RevealedComponents;
    }

    [SubscribeLocalEvent]
    private void OnDetached(Entity<NodeCrawlerComponent> ent, ref LocalPlayerDetachedEvent args)
    {
        _subfloor.Types = new Type[] { };
    }

    [SubscribeLocalEvent]
    private void OnAfterAutoHandleState(Entity<NodeCrawlerComponent> ent, ref AfterAutoHandleStateEvent args)
    {
        if (_player.LocalEntity != ent)
            return;

        if (ent.Comp.Mover is not null)
            _subfloor.Types = ent.Comp.RevealedComponents;
        else
            _subfloor.Types = new Type[] { };
    }
}
