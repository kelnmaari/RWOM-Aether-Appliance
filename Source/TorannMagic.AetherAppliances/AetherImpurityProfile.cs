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

        private static readonly AetherImpurityEffect Fire = new AetherImpurityEffect(
            slot: -1,
            efficiencyMult: 1.25f,
            crematoriumEfficiencyMult: 1.35f,
            drainMult: 1.05f,
            glowColor: new Color(1.00f, 0.56f, 0.22f),
            ambientEmissionPerPulse: 0.015f,
            wildOverloadChancePerPulse: 0f);

        private static readonly AetherImpurityEffect Frost = new AetherImpurityEffect(
            slot: -1,
            efficiencyMult: 1.20f,
            crematoriumEfficiencyMult: 0.90f,
            drainMult: 0.90f,
            glowColor: new Color(0.58f, 0.88f, 1.00f),
            ambientEmissionPerPulse: 0.012f,
            wildOverloadChancePerPulse: 0f);

        private static readonly AetherImpurityEffect Lightning = new AetherImpurityEffect(
            slot: -1,
            efficiencyMult: 1.30f,
            crematoriumEfficiencyMult: 1.25f,
            drainMult: 1.15f,
            glowColor: new Color(0.62f, 0.95f, 1.00f),
            ambientEmissionPerPulse: 0.020f,
            wildOverloadChancePerPulse: 0.04f);

        private static readonly AetherImpurityEffect Gale = new AetherImpurityEffect(
            slot: -1,
            efficiencyMult: 1.05f,
            crematoriumEfficiencyMult: 1.05f,
            drainMult: 0.80f,
            glowColor: new Color(0.74f, 0.96f, 0.86f),
            ambientEmissionPerPulse: 0.010f,
            wildOverloadChancePerPulse: 0f);

        private static AetherImpurityEffect WithSlot(AetherImpurityEffect template, int slot) =>
            new AetherImpurityEffect(
                slot,
                template.EfficiencyMult,
                template.CrematoriumEfficiencyMult,
                template.DrainMult,
                template.GlowColor,
                template.AmbientEmissionPerPulse,
                template.WildOverloadChancePerPulse);

        public static AetherImpurityEffect Get(int impuritySlot)
        {
            if (impuritySlot < 0) return Pure;
            switch (impuritySlot)
            {
                case 0: return Necrotic;
                case 1: return Wild;
                case 2: return Anima;
                case 3: return Void;
            }
            if (impuritySlot == TMAetherImpurityRegistry.GetSlotIndex("TM_EA_Impurity_Fire"))
                return WithSlot(Fire, impuritySlot);
            if (impuritySlot == TMAetherImpurityRegistry.GetSlotIndex("TM_EA_Impurity_Frost"))
                return WithSlot(Frost, impuritySlot);
            if (impuritySlot == TMAetherImpurityRegistry.GetSlotIndex("TM_EA_Impurity_Lightning"))
                return WithSlot(Lightning, impuritySlot);
            if (impuritySlot == TMAetherImpurityRegistry.GetSlotIndex("TM_EA_Impurity_Gale"))
                return WithSlot(Gale, impuritySlot);
            return Pure;
        }

        public static string DescribeTraitKey(int impuritySlot, bool isCrematorium)
        {
            if (impuritySlot < 0) return "TM_AA_Imp_Pure";
            switch (impuritySlot)
            {
                case 0: return isCrematorium ? "TM_AA_Imp_NecroticCrem" : "TM_AA_Imp_Necrotic";
                case 1: return "TM_AA_Imp_Wild";
                case 2: return "TM_AA_Imp_Anima";
                case 3: return "TM_AA_Imp_Void";
            }
            if (impuritySlot == TMAetherImpurityRegistry.GetSlotIndex("TM_EA_Impurity_Fire"))
                return "TM_AA_Imp_Fire";
            if (impuritySlot == TMAetherImpurityRegistry.GetSlotIndex("TM_EA_Impurity_Frost"))
                return "TM_AA_Imp_Frost";
            if (impuritySlot == TMAetherImpurityRegistry.GetSlotIndex("TM_EA_Impurity_Lightning"))
                return "TM_AA_Imp_Lightning";
            if (impuritySlot == TMAetherImpurityRegistry.GetSlotIndex("TM_EA_Impurity_Gale"))
                return "TM_AA_Imp_Gale";
            return "TM_AA_Imp_Pure";
        }
    }
}
