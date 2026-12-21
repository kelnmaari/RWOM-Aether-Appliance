# RWOM-Aether-Appliance

Independent RimWorld 1.7 add-on for **A RimWorld of Magic: Aetheric** adding Aether-powered analogues of vanilla electrical workbenches, lighting, climate control, and an Aether Generator (Aether -> electricity).

- Visual style: **Group 1 — Slate Steel & Sapphire** (`#6d7682` riveted slate steel, rounded collars, `#5ec8ff` sapphire glass tubes).
- Network hook: implements `TorannMagic.AetherFlow.IAetherPipeConsumer` so pressurized pipes route Pure Mana and dissolved impurities straight into appliances.
- Solar-flare immunity: appliances use Aether instead of electricity (`CompPowerTrader`-free), and the Aether Generator continues outputting power through solar flares.
- Impurity bonuses & risks: Pure Mana, Anima Grace, Wild Surge, Necrotic Miasma, and Void Haze each modify efficiency, drain, glow tint, and ambient side-effects.
