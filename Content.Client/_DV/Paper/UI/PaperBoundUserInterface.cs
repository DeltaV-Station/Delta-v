using Robust.Shared.Prototypes;
using Content.Shared.Chat.TypingIndicator;
using Content.Client.Chat.TypingIndicator;
namespace Content.Client.Paper.UI;

public sealed partial class PaperBoundUserInterface
{
    private static readonly ProtoId<TypingIndicatorPrototype> TypingIndicator = "paper";

    [Dependency] private TypingIndicatorSystem _typing = default!;

    private void OnTyping()
    {
        _typing.ClientAlternateTyping(TypingIndicator);
    }

    private void OnSubmit()
    {
        _typing.ClientSubmittedChatText();
    }
}
