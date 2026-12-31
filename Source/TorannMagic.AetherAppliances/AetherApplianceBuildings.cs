using RimWorld;
using TorannMagic.AetherFlow;
using UnityEngine;
using Verse;

namespace TorannMagic.AetherAppliances
{
    /// <summary>
    /// Aether-powered workbench. Uses CompAetherConsumer instead of CompPowerTrader, so it is immune to Solar Flares.
    /// </summary>
    public class Building_AetherWorkTable : Building_WorkTable
    {
        private CompAetherConsumer aetherComp;

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            aetherComp = GetComp<CompAetherConsumer>();
        }

        public override void UsedThisTick()
        {
            base.UsedThisTick();
            aetherComp ??= GetComp<CompAetherConsumer>();
            aetherComp?.NotifyUsedThisTick();
        }
    }

    /// <summary>
    /// Aether-powered room heater. Mirrors vanilla Building_Heater without requiring CompPowerTrader.
    /// </summary>
    public class Building_AetherHeater : Building
    {
        private const float EfficiencyFalloffSpan = 100f;
        private CompTempControl compTempControl;
        private CompAetherConsumer aetherComp;

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            compTempControl = GetComp<CompTempControl>();
            aetherComp = GetComp<CompAetherConsumer>();
        }

        public override void TickRare()
        {
            base.TickRare();
            if (!Spawned || compTempControl == null || aetherComp == null) return;

            bool active = aetherComp.IsOperatingNow;
            if (!active)
            {
                compTempControl.operatingAtHighPower = false;
                return;
            }

            float ambientTemp = AmbientTemperature;
            float falloff;
            if (ambientTemp < 20f)
                falloff = 1f;
            else if (ambientTemp > 120f)
                falloff = 0f;
            else
                falloff = Mathf.InverseLerp(120f, 20f, ambientTemp);

            float energyLimit = compTempControl.Props.energyPerSecond * falloff * aetherComp.CurrentEfficiency * 4.1666665f;
            float tempChange = GenTemperature.ControlTemperatureTempChange(Position, Map, energyLimit, compTempControl.TargetTemperature);
            bool heating = !Mathf.Approximately(tempChange, 0f);
            if (heating)
            {
                Room room = this.GetRoom();
                if (room != null)
                    room.Temperature += tempChange;
                aetherComp.NotifyUsedThisTick();
            }
            compTempControl.operatingAtHighPower = heating;
            aetherComp.StepConsumption(GenTicks.TickRareInterval, heating);
        }
    }

    /// <summary>
    /// Aether-powered wall cooler. Mirrors vanilla Building_Cooler without requiring CompPowerTrader.
    /// </summary>
    public class Building_AetherCooler : Building
    {
        private const float HeatOutputMultiplier = 1.25f;
        private const float EfficiencyLossPerDegreeDifference = 1f / 130f;
        private CompTempControl compTempControl;
        private CompAetherConsumer aetherComp;

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            compTempControl = GetComp<CompTempControl>();
            aetherComp = GetComp<CompAetherConsumer>();
        }

        public override void TickRare()
        {
            base.TickRare();
            if (!Spawned || compTempControl == null || aetherComp == null) return;

            if (!aetherComp.IsOperatingNow)
            {
                compTempControl.operatingAtHighPower = false;
                return;
            }

            IntVec3 coldCell = Position + IntVec3.South.RotatedBy(Rotation);
            IntVec3 hotCell = Position + IntVec3.North.RotatedBy(Rotation);
            bool cooling = false;
            if (!hotCell.Impassable(Map) && !coldCell.Impassable(Map))
            {
                float hotTemp = hotCell.GetTemperature(Map);
                float coldTemp = coldCell.GetTemperature(Map);
                float diff = Mathf.Max(hotTemp - coldTemp, hotTemp - 40f);
                float eff = Mathf.Max(0f, 1f - diff * EfficiencyLossPerDegreeDifference);
                float energyLimit = compTempControl.Props.energyPerSecond * eff * aetherComp.CurrentEfficiency * 4.1666665f;
                float tempChange = GenTemperature.ControlTemperatureTempChange(coldCell, Map, energyLimit, compTempControl.TargetTemperature);
                cooling = !Mathf.Approximately(tempChange, 0f);
                if (cooling)
                {
                    Room coldRoom = coldCell.GetRoom(Map);
                    if (coldRoom != null)
                        coldRoom.Temperature += tempChange;
                    GenTemperature.PushHeat(hotCell, Map, (-energyLimit) * HeatOutputMultiplier);
                    aetherComp.NotifyUsedThisTick();
                }
            }
            compTempControl.operatingAtHighPower = cooling;
            aetherComp.StepConsumption(GenTicks.TickRareInterval, cooling);
        }
    }

    /// <summary>
    /// Converts pressurized Aether pipe fluid straight into vanilla colony electricity.
    /// Continues outputting electricity during Solar Flares as long as Aether buffer remains.
    /// </summary>
    public class CompPowerPlantAether : CompPowerPlant
    {
        private CompAetherConsumer aetherComp;
        private bool overdrive;
        private int overdrivePulseAccum;

        public bool Overdrive => overdrive;

        public void SetOverdrive(bool active)
        {
            overdrive = active;
            SyncOverdriveDrain();
            SyncPowerOn();
        }

        private void SyncOverdriveDrain()
        {
            aetherComp ??= parent?.GetComp<CompAetherConsumer>();
            if (aetherComp != null)
                aetherComp.ExternalDrainMultiplier = overdrive ? 1.40f : 1f;
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref overdrive, "TM_aa_overdrive", false);
            Scribe_Values.Look(ref overdrivePulseAccum, "TM_aa_overdrivePulse", 0);
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            aetherComp = parent.GetComp<CompAetherConsumer>();
            SyncOverdriveDrain();
            SyncPowerOn();
        }

        private void SyncPowerOn()
        {
            aetherComp ??= parent.GetComp<CompAetherConsumer>();
            bool shouldProduce = DesiredPowerOutput > 0.01f;
            if (PowerOn != shouldProduce)
            {
                PowerOn = shouldProduce;
            }
        }

        protected override float DesiredPowerOutput
        {
            get
            {
                if (!AetherFlowToggleUtility.IsEnabled) return 0f;
                aetherComp ??= parent.GetComp<CompAetherConsumer>();
                if (aetherComp == null || !aetherComp.IsOperatingNow) return 0f;
                float mult = overdrive ? 1.35f : 1f;
                return (-Props.PowerConsumption) * aetherComp.CurrentEfficiency * mult;
            }
        }

        public override void CompTick()
        {
            base.CompTick();
            // Keep PowerOn synchronized with Aether pressure on a 60-tick interval instead of every tick.
            if (parent != null && parent.IsHashIntervalTick(60))
            {
                SyncOverdriveDrain();
                SyncPowerOn();
                if (overdrive && PowerOn && parent.Spawned && parent.Map != null)
                {
                    overdrivePulseAccum += 60;
                    if (overdrivePulseAccum >= 500)
                    {
                        overdrivePulseAccum = 0;
                        if (Rand.Chance(0.06f))
                        {
                            var solver = MapComponent_AetherFlow.For(parent.Map)?.Solver;
                            if (solver != null && solver.InBounds(parent.Position.x, parent.Position.z))
                            {
                                solver.AddImpurityImmediate(solver.CellToIndex(parent.Position.x, parent.Position.z), TMAetherImpurityRegistry.SlotWildSurge, 0.20f);
                            }
                            FleckMaker.ThrowMicroSparks(parent.DrawPos, parent.Map);
                            Messages.Message("TM_AA_OverdriveSpark".Translate(), parent, MessageTypeDefOf.NegativeEvent, false);
                        }
                    }
                }
            }
        }

        public override System.Collections.Generic.IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (var g in base.CompGetGizmosExtra()) yield return g;
            yield return new Command_Toggle
            {
                defaultLabel = "TM_AA_OverdriveLabel".Translate(),
                defaultDesc = "TM_AA_OverdriveDesc".Translate(),
                icon = TexCommand.DesirePower,
                isActive = () => overdrive,
                toggleAction = () => SetOverdrive(!overdrive)
            };
        }

        public override string CompInspectStringExtra()
        {
            string baseStr = base.CompInspectStringExtra();
            if (!overdrive) return baseStr;
            string line = "TM_AA_OverdriveActive".Translate();
            return string.IsNullOrEmpty(baseStr) ? line : baseStr + "\n" + line;
        }
    }
}
