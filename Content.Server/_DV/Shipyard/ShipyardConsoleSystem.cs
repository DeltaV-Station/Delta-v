using Content.Server.Cargo.Systems;
using Content.Server.NukeOps;
using Content.Server.Radio.EntitySystems;
using Content.Server.Station.Systems;
using Content.Shared.Cargo.Components;
using Content.Shared.Popups;
using Content.Shared._DV.Shipyard;
using Content.Shared._DV.Shipyard.Prototypes;
using Content.Shared.Whitelist;
using Robust.Shared.Random;

namespace Content.Server._DV.Shipyard;

public sealed partial class ShipyardConsoleSystem : SharedShipyardConsoleSystem
{
    [Dependency] private CargoSystem _cargo = default!;
    [Dependency] private EntityWhitelistSystem _whitelist = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private MetaDataSystem _meta = default!;
    [Dependency] private RadioSystem _radio = default!;
    [Dependency] private SharedUserInterfaceSystem _ui = default!;
    [Dependency] private ShipyardSystem _shipyard = default!;
    [Dependency] private StationSystem _station = default!;

    public override void Initialize()
    {
        base.Initialize();

        Subs.BuiEvents<ShipyardConsoleComponent>(ShipyardConsoleUiKey.Key,
            subs =>
        {
            subs.Event<BoundUIOpenedEvent>(OnOpened);
        });
    }

    protected override void TryPurchase(Entity<ShipyardConsoleComponent> ent, EntityUid user, VesselPrototype vessel)
    {
        // client prevents asking for this so dont need feedback for validation
        if (_whitelist.IsWhitelistFail(vessel.Whitelist, ent))
            return;

        if (ent.Comp.Used)
        {
            var popup = Loc.GetString("shipyard-console-error-single-use");
            Popup.PopupEntity(popup, ent, user, PopupType.SmallCaution);
            Audio.PlayPvs(ent.Comp.DenySound, ent);
            return;
        }

        if (vessel.WarOnly && !ent.Comp.WarDeclared)
        {
            var popup = Loc.GetString("shipyard-console-error-war-only");
            Popup.PopupEntity(popup, ent, user, PopupType.SmallCaution);
            Audio.PlayPvs(ent.Comp.DenySound, ent);
            return;
        }

        var purchasingGrid = Transform(ent).GridUid;
        Entity<StationBankAccountComponent>? bankAccount = null;
        if (!CanBuyVessel(ent, bankAccount, user, vessel))
            return;

        if (purchasingGrid is not { } grid
            || !_shipyard.TrySendShuttle(grid, vessel.Path, out var shuttle))
        {
            var popup = Loc.GetString("shipyard-console-error");
            Popup.PopupEntity(popup, ent, user, PopupType.SmallCaution);
            Audio.PlayPvs(ent.Comp.DenySound, ent);
            return;
        }

        if (ent.Comp.UseTokens)
        {
            ent.Comp.Tokens -= vessel.TokenPrice;
            UpdateUI(ent.Owner);
            Dirty(ent);
        }
        else if (bankAccount.HasValue && !ent.Comp.IsFree)
        {
            _cargo.UpdateBankAccount(bankAccount.Value.Owner, -vessel.Price, _cargo.CreateAccountDistribution(bankAccount.Value));
        }

        if (ent.Comp.SingleUse)
            ent.Comp.Used = true;

        _meta.SetEntityName(shuttle.Value, $"{vessel.Name} {_random.Next(1000):000}");
        var message = Loc.GetString("shipyard-console-docking", ("vessel", vessel.Name));
        _radio.SendRadioMessage(ent, message, ent.Comp.Channel, ent);
        Audio.PlayPvs(ent.Comp.ConfirmSound, ent);
    }

    [SubscribeLocalEvent]
    private void OnBalanceUpdated(ref BankBalanceUpdatedEvent args)
    {
        var query = EntityQueryEnumerator<ShipyardConsoleComponent>();

        while (query.MoveNext(out var uid, out var comp))
        {
            if (!_ui.IsUiOpen(uid, ShipyardConsoleUiKey.Key))
                return;

            if (GetBankAccount(uid) is { } bank)
                UpdateUI(uid, args.Balance[bank.Comp.PrimaryAccount]);
        }
    }

    private void OnOpened(Entity<ShipyardConsoleComponent> ent, ref BoundUIOpenedEvent args)
    {
        if (GetBankAccount(ent) is { } bank)
            UpdateUI(ent, bank.Comp.Accounts[bank.Comp.PrimaryAccount]);
        else
            UpdateUI(ent.Owner);
    }

    private void UpdateUI(EntityUid uid, int balance = 0)
    {
        if (!_shipyard.Enabled)
            return;

        var state = new ShipyardConsoleState(balance);
        _ui.SetUiState(uid, ShipyardConsoleUiKey.Key, state);
    }

    private Entity<StationBankAccountComponent>? GetBankAccount(EntityUid console)
    {
        if (_station.GetOwningStation(console) is not { } station)
            return null;

        if (!TryComp<StationBankAccountComponent>(station, out var bank))
            return null;

        return (station, bank);
    }

    [SubscribeLocalEvent]
    private void OnWarDeclared(Entity<ShipyardConsoleComponent> ent, ref WarDeclaredEvent args)
    {
        ent.Comp.WarDeclared = true;
    }

    private bool CanBuyVessel(Entity<ShipyardConsoleComponent> ent, Entity<StationBankAccountComponent>? bankAccount, EntityUid user, VesselPrototype vessel)
    {
        if (!ent.Comp.IsFree && !ent.Comp.UseTokens)
        {
            bankAccount = GetBankAccount(ent);
            if (!bankAccount.HasValue)
            {
                var popup = Loc.GetString("shipyard-console-error-bank");
                Popup.PopupEntity(popup, ent, user, PopupType.SmallCaution);
                Audio.PlayPvs(ent.Comp.DenySound, ent);
                return false;
            }

            if (bankAccount.Value.Comp.Accounts[bankAccount.Value.Comp.PrimaryAccount] < vessel.Price)
            {
                var popup = Loc.GetString("cargo-console-insufficient-funds", ("cost", vessel.Price));
                Popup.PopupEntity(popup, ent, user, PopupType.SmallCaution);
                Audio.PlayPvs(ent.Comp.DenySound, ent);
                return false;
            }
        }

        if (ent.Comp.UseTokens && ent.Comp.Tokens < vessel.TokenPrice)
        {
            var popup = Loc.GetString("cargo-console-insufficient-funds", ("cost", vessel.TokenPrice));
            Popup.PopupEntity(popup, ent, user, PopupType.SmallCaution);
            Audio.PlayPvs(ent.Comp.DenySound, ent);
            return false;
        }

        return true;
    }
}
