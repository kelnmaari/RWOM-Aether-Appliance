using TorannMagic.AetherFlow;
using UnityEngine;

namespace TorannMagic.AetherAppliances
{
    public readonly struct AetherImpurityEffect
    {
        public readonly int Slot;
        public readonly float EfficiencyMult;
        public readonly float CrematoriumEfficiencyMult;
        public readonly float DrainMult;
        public readonly Color GlowColor;
        public readonly float AmbientEmissionPerPulse;
        public readonly float WildOverloadChancePerPulse;

        public AetherImpurityEffect(
            int slot,
            float efficiencyMult,
            float crematoriumEfficiencyMult,
            float drainMult,
            Color glowColor,
            float ambientEmissionPerPulse,
            float wildOverloadChancePerPulse)
        {
            Slot = slot;
            EfficiencyMult = efficiencyMult;
            CrematoriumEfficiencyMult = crematoriumEfficiencyMult;
            DrainMult = drainMult;
            GlowColor = glowColor;
            AmbientEmissionPerPulse = ambientEmissionPerPulse;
            WildOverloadChancePerPulse = wildOverloadChancePerPulse;
        }

        public float GetEfficiency(bool isCrematorium) =>
            isCrematorium ? CrematoriumEfficiencyMult : EfficiencyMult;
    }

    public static class AetherImpurityProfile
    {
        private static readonly AetherImpurityEffect Pure = new AetherImpurityEffect(
            slot: -1,
            efficiencyMult: 1.00f,
            crematoriumEfficiencyMult: 1.00f,
            drainMult: 1.00f,
            glowColor: new Color(0.37f, 0.78f, 1.00f),
            ambientEmissionPerPulse: 0f,
            wildOverloadChancePerPulse: 0f);

        private static readonly AetherImpurityEffect Necrotic = new AetherImpurityEffect(
            slot: TMAetherImpurityRegistry.SlotNecrotic,
            efficiencyMult: 0.85f,
            crematoriumEfficiencyMult: 1.40f,
            drainMult: 1.10f,
            glowColor: new Color(0.27f, 0.86f, 0.52f),
            ambientEmissionPerPulse: 0.035f,
            wildOverloadChancePerPulse: 0f);

        private static readonly AetherImpurityEffect Wild = new AetherImpurityEffect(
            slot: TMAetherImpurityRegistry.SlotWildSurge,
            efficiencyMult: 1.35f,
            crematoriumEfficiencyMult: 1.35f,
            drainMult: 1.25f,
            glowColor: new Color(0.83f, 0.44f, 1.00f),
            ambientEmissionPerPulse: 0.025f,
            wildOverloadChancePerPulse: 0.08f);

        private static readonly AetherImpurityEffect Anima = new AetherImpurityEffect(
            slot: TMAetherImpurityRegistry.SlotAnimaGrace,
            efficiencyMult: 1.10f,
            crematoriumEfficiencyMult: 1.05f,
            drainMult: 0.85f,
            glowColor: new Color(0.38f, 0.96f, 0.88f),
            ambientEmissionPerPulse: 0.020f,
            wildOverloadChancePerPulse: 0f);

        private static readonly AetherImpurityEffect Void = new AetherImpurityEffect(
            slot: TMAetherImpurityRegistry.SlotVoidHaze,
            efficiencyMult: 1.15f,
            crematoriumEfficiencyMult: 1.20f,
            drainMult: 1.20f,
            glowColor: new Color(0.88f, 0.24f, 0.38f),
            ambientEmissionPerPulse: 0.035f,
            wildOverloadChancePerPulse: 0f);

        public static AetherImpurityEffect Get(int impuritySlot)
        {
            return impuritySlot switch
            {
                0 => Necrotic,
                1 => Wild,
                2 => Anima,
                3 => Void,
                _ => Pure
            };
        }

        public static string DescribeTraitKey(int impuritySlot, bool isCrematorium)
        {
            return impuritySlot switch
            {
                0 => isCrematorium ? "TM_AA_Imp_NecroticCrem" : "TM_AA_Imp_Necrotic",
                1 => "TM_AA_Imp_Wild",
                2 => "TM_AA_Imp_Anima",
                3 => "TM_AA_Imp_Void",
                _ => "TM_AA_Imp_Pure"
            };
        }
    }
}
