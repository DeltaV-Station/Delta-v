using Content.Server._DV.Station.Components;
using Content.Server._DV.Station.Systems;
using Content.Shared.AlertLevel;
using Content.Server.Communications;
using Content.Server.RoundEnd;
using Content.Server.Shuttles.Systems;
using Content.Shared._DV.Communications;
using Content.Shared.CCVar;
using Content.Shared.Database;
using Content.Shared.Station;
using Robust.Shared.Configuration;
using Robust.Shared.Timing;

namespace Content.Server._DV.Communications;

public sealed partial class DVCommunicationsConsoleSystem : SharedDVCommunicationsConsoleSystem
{
    [Dependency] private SharedStationSystem _station = default!;
    [Dependency] private EmergencyShuttleSystem _emergencyShuttle = default!;
    [Dependency] private RoundEndSystem _roundEnd = default!;
    [Dependency] private IConfigurationManager _configuration = default!;
    [Dependency] private AlertLevelSystem _alertLevel = default!;
    [Dependency] private StationExfiltrationSystem _stationExfiltration = default!;
    [Dependency] private IGameTiming _timing = default!;

    private TimeSpan? _expectedTurningPoint = null;

     public override void Update(float frameTime)
     {
        base.Update(frameTime);

        if (_expectedTurningPoint is not { } expectedTurningPoint)
            return;

        if (_timing.CurTime >= expectedTurningPoint)
        {
            _expectedTurningPoint = null;
            var query = EntityQueryEnumerator<DVCommunicationsConsoleComponent>();
            while (query.MoveNext(out var uid, out var comp))
            {
                comp.ShuttlesCallable = ShuttlesCallable();
                Dirty(uid, comp);
            }
        }
     }

    [SubscribeLocalEvent]
    private void OnAlertLevelChanged(ref AlertLevelChangedEvent ev)
    {
        var query = EntityQueryEnumerator<DVCommunicationsConsoleComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (_station.GetOwningStation(uid) != ev.Station)
                continue;

            comp.CurrentAlertLevel = ev.AlertLevel;
            comp.CanSetAlertAt = GetCanSetAlertAt(ev.Station);
            Dirty(uid, comp);
        }
    }

    [SubscribeLocalEvent]
    private void OnExfiltrationChanged(ref StationExfiltrationChangedEvent ev)
    {
        var query = EntityQueryEnumerator<DVCommunicationsConsoleComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (_station.GetOwningStation(uid) != ev.Station)
                continue;

            comp.ExpectedExfiltrationArrival = ev.Station.Comp.ArrivalTime;
            Dirty(uid, comp);
        }
    }

    [SubscribeLocalEvent]
    private void OnRoundEndChanged(RoundEndSystemChangedEvent ev)
    {
        var query = EntityQueryEnumerator<DVCommunicationsConsoleComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            comp.ExpectedEvacuationArrival = _roundEnd.ExpectedCountdownEnd;
            comp.ExpectedEvacuationDuration = _roundEnd.ExpectedShuttleLength;
            comp.ShuttlesCallable = ShuttlesCallable();
            Dirty(uid, comp);
        }

        var recallThreshold = _configuration.GetCVar(CCVars.EmergencyRecallTurningPoint);
        _expectedTurningPoint = null;

        // Is the shuttle called?
        if (_roundEnd.LastCountdownStart is { } start && _roundEnd.ExpectedShuttleLength is { } expected)
        {
            // Check if the point of no return has not yet been reached
            TimeSpan expectedTurningPoint = start + (expected * (1f - recallThreshold));
            if (_timing.CurTime < expectedTurningPoint)
                // If it has not been reached, we set the expected turning point to be used in the Update() method
                _expectedTurningPoint = expectedTurningPoint;
        }
    }

    protected override void OnMapInit(Entity<DVCommunicationsConsoleComponent> ent, ref MapInitEvent args)
    {
        base.OnMapInit(ent, ref args);

        if (_station.GetOwningStation(ent) is not { } station)
            return;

        if (!TryComp<AlertLevelComponent>(station, out var alertLevel))
            return;

        ent.Comp.CurrentAlertLevel = alertLevel.CurrentAlertLevel;
        ent.Comp.AlertLevels = new(alertLevel.AvailableAlertLevels);
        ent.Comp.CanSetAlertAt = GetCanSetAlertAt((station, alertLevel));
        ent.Comp.ShuttlesCallable = ShuttlesCallable();

        ent.Comp.ExpectedEvacuationArrival = _roundEnd.ExpectedCountdownEnd;
        ent.Comp.ExpectedEvacuationDuration = _roundEnd.ExpectedShuttleLength;
        if (TryComp<StationExfiltrationComponent>(station, out var exfiltration))
            ent.Comp.ExpectedExfiltrationArrival = exfiltration.ArrivalTime;

        Dirty(ent);
    }

    private bool ShuttlesCallable()
    {
        // Defer to what the round end system thinks we should be able to do.
        if (_emergencyShuttle.EmergencyShuttleArrived || !_roundEnd.CanCallOrRecall())
            return false;

        // Calling shuttle checks
        if (_roundEnd.ExpectedCountdownEnd is null)
            return true;

        // Recalling shuttle checks
        var recallThreshold = _configuration.GetCVar(CCVars.EmergencyRecallTurningPoint);

        // shouldn't really be happening if we got here
        if (_roundEnd.ShuttleTimeLeft is not { } left
            || _roundEnd.ExpectedShuttleLength is not { } expected)
            return false;

        return !((int) left.TotalSeconds / expected.TotalSeconds <= recallThreshold);
    }

    private TimeSpan? GetCanSetAlertAt(Entity<AlertLevelComponent?> station)
    {
        if (!Resolve(station, ref station.Comp, false) || station.Comp.IsLevelLocked)
            return null;

        return Timing.CurTime + _alertLevel.GetAlertLevelDelay(station);
    }

    protected override void OnAlertLevel(Entity<DVCommunicationsConsoleComponent> ent, ref DVCommunicationsConsoleAlertLevelMessage args)
    {
        base.OnAlertLevel(ent, ref args);

        if (!AccessReader.IsAllowed(ent, args.Actor))
            return;

        if (_station.GetOwningStation(ent) is not { } station)
            return;

        _alertLevel.SetLevel(station, args.AlertLevel);
        AdminLog.Add(LogType.Action, LogImpact.High, $"{ToPrettyString(args.Actor):player} has set the alert level to {args.AlertLevel:level} on {ToPrettyString(station):station} using {ToPrettyString(ent):console}");
    }

    protected override void OnEvacuationShuttle(Entity<DVCommunicationsConsoleComponent> ent, ref DVCommunicationsConsoleEvacuationShuttleMessage args)
    {
        base.OnEvacuationShuttle(ent, ref args);

        if (!AccessReader.IsAllowed(ent, args.Actor))
            return;

        if (args.Call)
        {
            var ev = new CommunicationConsoleCallShuttleAttemptEvent(ent, default!, args.Actor);
            RaiseLocalEvent(ref ev);

            _roundEnd.RequestRoundEnd(args.Actor);
            AdminLog.Add(LogType.Action, LogImpact.High, $"{ToPrettyString(args.Actor):player} has called the evacuation shuttle using {ToPrettyString(ent):console}");
        }
        else
        {
            _roundEnd.CancelRoundEndCountdown(args.Actor);
            AdminLog.Add(LogType.Action, LogImpact.High, $"{ToPrettyString(args.Actor):player} has recalled the evacuation shuttle using {ToPrettyString(ent):console}");
        }
    }

    protected override void OnExfiltrationShuttle(Entity<DVCommunicationsConsoleComponent> ent, ref DVCommunicationsConsoleExfiltrationShuttleMessage args)
    {
        base.OnExfiltrationShuttle(ent, ref args);

        if (!AccessReader.IsAllowed(ent, args.Actor))
            return;

        if (_station.GetOwningStation(ent) is not { } station)
            return;

        if (args.Call)
        {
            _stationExfiltration.Call(station);
            AdminLog.Add(LogType.Action, LogImpact.High, $"{ToPrettyString(args.Actor):player} has called the exfiltration shuttle using {ToPrettyString(ent):console}");
        }
        else
        {
            _stationExfiltration.Recall(station);
            AdminLog.Add(LogType.Action, LogImpact.High, $"{ToPrettyString(args.Actor):player} has recalled the exfiltration shuttle using {ToPrettyString(ent):console}");
        }
    }
}
