using Robust.Shared.Serialization;
using Robust.Shared.Configuration;
using Content.Shared._DV.CCVars;
using Content.Shared.GameTicking;

namespace Content.Shared.Psionics.Glimmer
{
    /// <summary>
    /// This handles setting / reading the value of glimmer.
    /// </summary>
    public sealed partial class GlimmerSystem : EntitySystem
    {
        [Dependency] private IConfigurationManager _cfg = default!;
        private int _glimmer = 0;
        public int Glimmer
        {
            get { return _glimmer; }
            set
            {
                var newGlimmer = _enabled ? Math.Clamp(value, 0, 1000) : 0;
                if (_glimmer == newGlimmer)
                    return;

                _glimmer = newGlimmer;
                RaiseNetworkEvent(new GlimmerChangedEvent(_glimmer));
            }
        }
        private bool _enabled;
        public override void Initialize()
        {
            base.Initialize();
            _enabled = _cfg.GetCVar(DCCVars.GlimmerEnabled);
            _cfg.OnValueChanged(DCCVars.GlimmerEnabled, value => _enabled = value, true);
        }

        [SubscribeLocalEvent]
        private void Reset(RoundRestartCleanupEvent args)
        {
            Glimmer = 0;
        }

        /// <summary>
        /// Return an abstracted range of a glimmer count.
        /// </summary>
        /// <param name="glimmer">What glimmer count to check. Uses the current glimmer by default.</param>
        public GlimmerTier GetGlimmerTier(int? glimmer = null)
        {
            if (glimmer == null)
                glimmer = Glimmer;

            return (glimmer) switch
            {
                <= 49 => GlimmerTier.Minimal,
                >= 50 and <= 99 => GlimmerTier.Low,
                >= 100 and <= 299 => GlimmerTier.Moderate,
                >= 300 and <= 499 => GlimmerTier.High,
                >= 500 and <= 899 => GlimmerTier.Dangerous,
                _ => GlimmerTier.Critical,
            };
        }

        /// <summary>
        /// Gets the current research points multiplier due to glimmer level
        /// </summary>
        public float GetGlimmerResearchMultiplier()
        {
            var normalizedGlimmer = Math.Clamp(_glimmer / 1000f, 0, 1);
            // Prevents extreme glimmer multipliers
            return (float)(.5f + Math.Clamp(Math.Pow(normalizedGlimmer, 0.5f) + 1.5f * Math.Pow(normalizedGlimmer, 10f), 0f, 2.5f));
        }

        /// <summary>
        /// Updates glimmer on the client after being changed on the server
        /// </summary>
        [SubscribeNetworkEvent]
        private void OnGlimmerChanged(GlimmerChangedEvent args)
        {
            _glimmer = args.Glimmer;
        }
    }

    [Serializable, NetSerializable]
    public enum GlimmerTier : byte
    {
        Minimal,
        Low,
        Moderate,
        High,
        Dangerous,
        Critical,
    }

    [Serializable, NetSerializable]
    public sealed class GlimmerChangedEvent : EntityEventArgs
    {
        public int Glimmer { get; }

        public GlimmerChangedEvent(int glimmer)
        {
            Glimmer = glimmer;
        }
    }
}
