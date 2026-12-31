using RimWorld;
using TorannMagic.AetherFlow;
using UnityEngine;
using Verse;

namespace TorannMagic.AetherAppliances
{
    public class CompProperties_AetherConsumer : CompProperties
    {
        public float maxBufferUnits = 40f;
        public float baseDrainPerSecond = 0.08f;
        public float standbyDrainFraction = 0.15f;
        public float minOperatingUnits = 0.20f;
        public float initialBufferUnits = 0f;
        public bool isCrematorium;
        public bool alwaysHighLoad;
        public bool emitImpurityWhenActive = true;
        public bool updateGlowerTint = true;
        public int impurityPulseIntervalTicks = 500;
        public bool allowAmbientTrickle;
        public float ambientTrickleMinDensity = 0.50f;
        public float ambientTricklePerSecond = 0.04f;
        public bool suppressGlowerWhenUnpressurized = true;

        public CompProperties_AetherConsumer()
        {
            compClass = typeof(CompAetherConsumer);
        }
    }

    /// <summary>
    /// Pressurized Aether pipe consumer backing RWoM Aether Appliances.
    /// Completely independent of CompPowerTrader, making appliances naturally immune to Solar Flares and EMP.
    /// </summary>
    public sealed class CompAetherConsumer : ThingComp, IAetherPipeConsumer, IThingGlower
    {
        private const int ActiveWorkWindowTicks = 30;
        private const float SwitchTransitionRatio = 0.35f;

        private float bufferedUnits;
        private int activeImpuritySlot = -1;
        private int lastUsedTick = -99999;
        private int pulseAccumTicks;
        private bool wasOperating;
        private int lastGlowerSlot = -99;
        private CompGlower cachedGlower;
        private CompSchedule cachedSchedule;
        private float externalDrainMultiplier = 1f;

        public CompProperties_AetherConsumer Props => (CompProperties_AetherConsumer)props;
        public float BufferedUnits => bufferedUnits;
        public int ActiveImpuritySlot => activeImpuritySlot;
        public float ExternalDrainMultiplier
        {
            get => externalDrainMultiplier;
            set => externalDrainMultiplier = Mathf.Clamp(value, 0.25f, 3f);
        }
        public AetherImpurityEffect CurrentEffect => AetherImpurityProfile.Get(activeImpuritySlot);
        public float CurrentEfficiency => CurrentEffect.GetEfficiency(Props.isCrematorium);

        public bool IsSwitchedOn =>
            parent != null
            && !parent.IsBrokenDown()
            && FlickUtility.WantsToBeOn(parent)
            && (cachedSchedule == null || cachedSchedule.Allowed);

        public bool HasSufficientAether => bufferedUnits >= Props.minOperatingUnits;

        public bool IsOperatingNow =>
            AetherFlowToggleUtility.IsEnabled
            && parent != null
            && parent.Spawned
            && IsSwitchedOn
            && HasSufficientAether;

        public bool CanAcceptFromPipe =>
            AetherFlowToggleUtility.IsEnabled
            && parent != null
            && parent.Spawned
            && !parent.IsBrokenDown()
            && bufferedUnits < Props.maxBufferUnits - 0.05f;

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            cachedGlower = parent.GetComp<CompGlower>();
            cachedSchedule = parent.GetComp<CompSchedule>();
            if (!respawningAfterLoad && Props.initialBufferUnits > 0f && bufferedUnits <= 0.001f)
            {
                bufferedUnits = Mathf.Min(Props.maxBufferUnits, Props.initialBufferUnits);
            }
            SyncGlower(force: true);
        }

        public float AcceptFluidFromPipe(int impuritySlot, float offeredPipeUnits)
        {
            if (!CanAcceptFromPipe || offeredPipeUnits <= 0.0001f) return 0f;
            if (bufferedUnits > 0.5f && activeImpuritySlot != impuritySlot)
            {
                // Allow fluid changeover once buffer falls below 35%, matching CompAetherTurretFeed.
                if (bufferedUnits > Props.maxBufferUnits * SwitchTransitionRatio)
                    return 0f;
            }
            activeImpuritySlot = impuritySlot;
            float space = Mathf.Max(0f, Props.maxBufferUnits - bufferedUnits);
            float take = Mathf.Min(offeredPipeUnits, space);
            bufferedUnits += take;
            SyncGlower(force: false);
            return take;
        }

        public void SetBufferForTesting(float units, int impuritySlot = -1)
        {
            bufferedUnits = Mathf.Clamp(units, 0f, Props.maxBufferUnits);
            activeImpuritySlot = impuritySlot;
            SyncGlower(force: true);
        }

        public void NotifyUsedThisTick()
        {
            lastUsedTick = Find.TickManager?.TicksGame ?? lastUsedTick;
        }

        public bool IsHighLoadNow()
        {
            if (Props.alwaysHighLoad) return true;
            int now = Find.TickManager?.TicksGame ?? 0;
            return now - lastUsedTick <= ActiveWorkWindowTicks;
        }

        public bool ShouldBeLitNow()
        {
            if (!Props.suppressGlowerWhenUnpressurized)
                return true;
            return IsOperatingNow;
        }

        public override void CompTick()
        {
            base.CompTick();
            if (parent == null || !parent.Spawned || parent.Map == null) return;
            // Fast path: lightweight per-tick only when used or operating continuously.
            if (parent.IsHashIntervalTick(60))
                StepConsumption(60, IsHighLoadNow());
        }

        public override void CompTickRare()
        {
            base.CompTickRare();
            if (parent == null || !parent.Spawned || parent.Map == null) return;
            if (parent.def.tickerType == TickerType.Rare)
                StepConsumption(GenTicks.TickRareInterval, IsHighLoadNow());
        }

        /// <summary>
        /// Advances fluid consumption, impurity reactions, and optional ambient siphon by the specified ticks.
        /// Safe to call directly from headless regression tests.
        /// </summary>
        public bool StepConsumption(int ticks, bool highLoad, MapComponent_AetherFlow aetherCompOverride = null)
        {
            if (ticks <= 0) return IsOperatingNow;
            if (!AetherFlowToggleUtility.IsEnabled || parent == null || !IsSwitchedOn)
            {
                SyncGlower(force: false);
                return false;
            }

            float seconds = ticks / 60f;
            MapComponent_AetherFlow flowComp = aetherCompOverride ?? (parent.Map != null ? MapComponent_AetherFlow.For(parent.Map) : null);

            // Optional trickle from strong ambient currents if unpiped (never enabled on Aether Generator).
            if (Props.allowAmbientTrickle && flowComp != null && bufferedUnits < Props.maxBufferUnits * 0.5f && flowComp.GetPipeNetworkFor(parent) == null)
            {
                if (flowComp.TrySampleLocalCellDensityFast(parent.Position, out float localDensity) && localDensity >= Props.ambientTrickleMinDensity)
                {
                    float want = Mathf.Min(Props.ambientTricklePerSecond * seconds, Props.maxBufferUnits - bufferedUnits);
                    float drawn = flowComp.TryConsumeAetherAt(parent.Position, want);
                    if (drawn > 0.0001f)
                    {
                        if (bufferedUnits < 0.1f) activeImpuritySlot = -1;
                        bufferedUnits = Mathf.Min(Props.maxBufferUnits, bufferedUnits + drawn);
                    }
                }
            }

            bool operating = bufferedUnits >= Props.minOperatingUnits;
            if (operating)
            {
                AetherImpurityEffect eff = CurrentEffect;
                float drainRate = Props.baseDrainPerSecond * (highLoad ? 1f : Props.standbyDrainFraction) * eff.DrainMult * externalDrainMultiplier;
                float drain = drainRate * seconds;
                bufferedUnits = Mathf.Max(0f, bufferedUnits - drain);
                if (bufferedUnits <= 0.001f)
                {
                    bufferedUnits = 0f;
                }

                if (highLoad && Props.emitImpurityWhenActive)
                {
                    pulseAccumTicks += ticks;
                    int interval = Mathf.Max(60, Props.impurityPulseIntervalTicks);
                    if (pulseAccumTicks >= interval)
                    {
                        pulseAccumTicks -= interval;
                        TriggerImpurityPulse(eff, flowComp);
                    }
                }
            }

            SyncGlower(force: false);
            return bufferedUnits >= Props.minOperatingUnits || operating;
        }

        private void TriggerImpurityPulse(AetherImpurityEffect eff, MapComponent_AetherFlow flowComp)
        {
            if (parent?.Map == null || !parent.Spawned) return;

            if (eff.AmbientEmissionPerPulse > 0f && eff.Slot >= 0 && flowComp?.Solver != null)
            {
                int idx = flowComp.Solver.CellToIndex(parent.Position.x, parent.Position.z);
                if (idx >= 0)
                {
                    flowComp.Solver.AddImpurityImmediate(idx, eff.Slot, eff.AmbientEmissionPerPulse);
                }
            }

            if (eff.WildOverloadChancePerPulse > 0f && Rand.Chance(eff.WildOverloadChancePerPulse))
            {
                FleckMaker.ThrowMicroSparks(parent.DrawPos, parent.Map);
                if (parent.def.useHitPoints)
                {
                    int dmg = Mathf.Max(1, Mathf.RoundToInt(parent.MaxHitPoints * 0.02f));
                    parent.TakeDamage(new DamageInfo(DamageDefOf.Burn, dmg, 0f, -1f, parent));
                }
            }
        }

        private void SyncGlower(bool force)
        {
            if (parent == null || !parent.Spawned || parent.Map == null) return;
            if (cachedGlower == null) return;

            bool operating = IsOperatingNow;
            bool colorChanged = Props.updateGlowerTint && lastGlowerSlot != activeImpuritySlot;
            if (!force && operating == wasOperating && !colorChanged)
                return;

            wasOperating = operating;
            if (Props.updateGlowerTint && colorChanged)
            {
                lastGlowerSlot = activeImpuritySlot;
                Color c = CurrentEffect.GlowColor;
                // Keep SunLamp white-bright instead of dimming its 370% grow light.
                if (cachedGlower.Props.glowColor.r <= 255)
                {
                    cachedGlower.GlowColor = new ColorInt(
                        Mathf.RoundToInt(c.r * 255f),
                        Mathf.RoundToInt(c.g * 255f),
                        Mathf.RoundToInt(c.b * 255f),
                        0);
                }
            }
            cachedGlower.UpdateLit(parent.Map);
        }

        public override void PostDrawExtraSelectionOverlays()
        {
            base.PostDrawExtraSelectionOverlays();
            if (parent?.Map != null)
                MapComponent_AetherFlow.For(parent.Map)?.DrawPipeConduitHighlights();
        }

        public override string CompInspectStringExtra()
        {
            string fluid = AetherFluidUtility.GetSlotLabel(activeImpuritySlot);
            string statusKey = !AetherFlowToggleUtility.IsEnabled
                ? "TM_AA_Status_Disabled"
                : !IsSwitchedOn
                    ? "TM_AA_Status_Off"
                    : HasSufficientAether
                        ? "TM_AA_Status_Active"
                        : "TM_AA_Status_Unpressurized";
            string effectLine = AetherImpurityProfile.DescribeTraitKey(activeImpuritySlot, Props.isCrematorium).TranslateSimple();
            return "TM_AA_Inspect".Translate(
                statusKey.TranslateSimple(),
                fluid,
                bufferedUnits.ToString("F1"),
                Props.maxBufferUnits.ToString("F0"),
                effectLine);
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref bufferedUnits, "TM_aa_buffer", 0f);
            Scribe_Values.Look(ref activeImpuritySlot, "TM_aa_slot", -1);
            Scribe_Values.Look(ref pulseAccumTicks, "TM_aa_pulseAccum", 0);
        }
    }
}
