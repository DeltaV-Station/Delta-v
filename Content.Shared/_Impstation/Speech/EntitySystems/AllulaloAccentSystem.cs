using System.Text.RegularExpressions;
using Content.Shared._Impstation.Speech.Components;
using Content.Shared.Speech.EntitySystems;

namespace Content.Shared._Impstation.Speech.EntitySystems;

public sealed class AllulaloAccentSystem : RelayAccentSystem<AllulaloAccentComponent>
{
    private static readonly Regex RegexLowerslurR = new Regex("r{1,3}");
    private static readonly Regex RegexUpperslurR = new Regex("R{1,3}");
    private static readonly Regex RegexLowerdoubleCK = new Regex("ck{1,3}");
    private static readonly Regex RegexUpperdoubleCK = new Regex("CK{1,3}");
    private static readonly Regex RegexCasedoubleCK = new Regex("Ck{1,3}");
    private static readonly Regex RegexCameldoubleCK = new Regex("cK{1,3}");
    private static readonly Regex RegexLowerdoubleCKT = new Regex("ct{1,3}");
    private static readonly Regex RegexUpperdoubleCKT = new Regex("CT{1,3}");
    private static readonly Regex RegexCasedoubleCKT = new Regex("Ct{1,3}");
    private static readonly Regex RegexCameldoubleCKT = new Regex("cT{1,3}");

    public override string Accentuate(string message, Entity<AllulaloAccentComponent>? ent = null)
    {

        // Im not writing music in this one
        message = RegexLowerslurR.Replace(message, "rr");
        // Sorry to the snalienaccentsystem fans
        message = RegexUpperslurR.Replace(message, "RR");
        //
        message = RegexLowerdoubleCK.Replace(message, "ck-ck");
        //
        message = RegexUpperdoubleCK.Replace(message, "CK-CK");
        //
        message = RegexCasedoubleCK.Replace(message, "Ck-ck");
        //
        message = RegexCameldoubleCK.Replace(message, "cK-CK");
        //
        message = RegexLowerdoubleCKT.Replace(message, "ck-ct");
        //
        message = RegexUpperdoubleCKT.Replace(message, "CK-CT");
        //
        message = RegexCasedoubleCKT.Replace(message, "Ck-ct");
        //
        message = RegexCameldoubleCKT.Replace(message, "cK-CT");
        return message;
    }
}
