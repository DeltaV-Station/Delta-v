using Robust.Shared.GameStates;

namespace Content.Shared.Emoting;

public abstract partial class SharedAnimatedEmotesSystem : EntitySystem
{

    [SubscribeLocalEvent]
    private void OnGetState(Entity<AnimatedEmotesComponent> ent, ref ComponentGetState args)
    {
        args.State = new AnimatedEmotesComponentState(ent.Comp.Emote);
    }
}
