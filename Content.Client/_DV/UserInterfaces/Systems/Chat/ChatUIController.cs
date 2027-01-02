using System.Linq;
using System.Text.RegularExpressions;
using Content.Client.CharacterInfo;
using Content.Shared.CCVar;
using Content.Shared._DV.CCVars;
using Content.Shared.Dataset;
using Content.Shared.Chat;
using Content.Shared.Chat.TypingIndicator;
using Robust.Shared.Prototypes;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controllers;
using static Content.Client.CharacterInfo.CharacterInfoSystem;

namespace Content.Client.UserInterface.Systems.Chat;

public sealed partial class ChatUIController : IOnSystemChanged<CharacterInfoSystem>
{
    public ChatSelectChannel CurrentChannel = ChatSelectChannel.None;
    private static readonly ProtoId<TypingIndicatorPrototype> WhisperID = "whisper";
    private static readonly ProtoId<TypingIndicatorPrototype> EmoteID = "emote";
    private static readonly ProtoId<TypingIndicatorPrototype> OocID = "ooc";
    private static readonly ProtoId<TypingIndicatorPrototype> RadioID = "radio";

    /// <summary>
    ///     Gets Invoked whenever the autofilled highlights have changed.
    ///     Used to populate the preview in the channel selector window.
    /// </summary>
    public event Action<string>? OnAutoHighlightsUpdated;

    /// <summary>
    ///     A list of words to be highlighted in the chatbox.
    ///     Auto-generated from users's character information.
    /// </summary>
    private string _autoHighlights = String.Empty;

    /// <summary>
    /// Returns the list of auto-generated highlights based on the character's info (job, name, etc). Returns an empty list if the option is disabled.
    /// </summary>
    internal string AutoHighlights => _autoFillHighlightsEnabled ? _autoHighlights : String.Empty;

    internal string CurrentUserHighlights => _config.GetCVar(DCCVars.ChatHighlights);

    /// <summary>
    /// Gets whether the player has auto-generated highlights enabled or not.
    /// </summary>
    internal bool AutoHighlightsEnabled => _autoFillHighlightsEnabled;

    internal void OnCharacterUpdated(CharacterData data)
    {
        // If _charInfoIsAttach is false then the opening of the character panel was the one
        // to generate the event, dismiss it.
        if (!_charInfoIsAttach)
            return;

        var (_, _, _, job, entityName) = data;

        // Mark this entity's name as our character name for the "UpdateHighlights" function.
        string newHighlights = "@" + entityName;

        // Subdivide the character's name based on spaces or hyphens so that every word gets highlighted.
        if (newHighlights.Count(c => (c == ' ' || c == '-')) == 1)
            newHighlights = newHighlights.Replace("-", "\n@").Replace(" ", "\n@");

        // If the character has a name with more than one hyphen assume it is a lizard name and extract the first and
        // last name eg. "Eats-The-Food" -> "@Eats" "@Food"
        if (newHighlights.Count(c => c == '-') > 1)
            newHighlights = newHighlights.Split('-')[0] + "\n@" + newHighlights.Split('-')[^1];

        if (job != null)
        {
            // Convert the job ID to lowercase and use it as a key for the loc file.
            var jobKey = job.Value.Id.Replace(' ', '-').ToLower();

            if (_loc.TryGetString($"highlights-{jobKey}", out var jobMatches))
                newHighlights += '\n' + jobMatches.Replace(", ", "\n");
        }

        _autoHighlights = newHighlights; // DeltaV
        UpdateHighlights(CurrentUserHighlights); // DeltaV
        OnAutoHighlightsUpdated?.Invoke($"{AutoHighlights}"); // DeltaV
        _charInfoIsAttach = false;
    }

    /// <summary>
    ///     Notifies and sets what type of typing indicator should be put.
    /// </summary>
    public void NotifySpecificChatTextChange(ChatSelectChannel selectedChannel)
    {
        var channel = CurrentChannel;
        if (CurrentChannel == ChatSelectChannel.None)
            channel = selectedChannel;

        switch (channel)
        {
            case ChatSelectChannel.Whisper:
                _typingIndicator?.ClientAlternateTyping(WhisperID);
                break;

            case ChatSelectChannel.Radio:
                _typingIndicator?.ClientAlternateTyping(RadioID);
                break;

            case ChatSelectChannel.Emotes:
                _typingIndicator?.ClientAlternateTyping(EmoteID);
                break;

            case ChatSelectChannel.LOOC:
            case ChatSelectChannel.OOC:
                _typingIndicator?.ClientAlternateTyping(OocID);
                break;

            default:
                _typingIndicator?.ClientChangedChatText();
                break;
        }
    }

    /// <summary>
    /// Notifies a chat change with a specific indicator prototype
    /// </summary>
    public void NotifySpecificIndicatorChatChange(ProtoId<TypingIndicatorPrototype> indicatorProto)
    {
        _typingIndicator?.ClientAlternateTyping(indicatorProto);
    }
}
