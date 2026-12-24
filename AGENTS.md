# AGENTS.md — RWoM: Aether Appliances (`RWOM-Aether-Appliance`)

Contributor and AI-agent guide for developing **RWoM: Aether Appliances** on **RimWorld 1.7 (.NET 10)**.

## 1. Architecture

Small add-on providing pressurized-aether colony appliances connected to RWoM's `AetherPipeNetwork`:

- `Source/TorannMagic.AetherAppliances/CompAetherConsumer.cs` — `ThingComp` implementing `TorannMagic.AetherFlow.IAetherPipeConsumer`.
- `Source/TorannMagic.AetherAppliances/AetherApplianceBuildings.cs` — appliance building behaviors.
- `Source/TorannMagic.AetherAppliances/AetherImpurityProfile.cs` — impurity slot handling (`-1` Pure Mana, `0..3` impurities).
- `Source/TorannMagic.AetherAppliances/AetherAppliancesStartup.cs` — startup & Harmony initialization.
- `v1.7/Defs/` & `v1.7/Patches/` — building defs, recipes, research, and XML patches.

See [`TorannMagic.Core/Docs/API.md`](https://github.com/kelnmaari/RWOM-Core/blob/main/Docs/API.md) for the `IAetherPipeConsumer` specification.

## 2. `IAetherPipeConsumer` contract

- Implement `TorannMagic.AetherFlow.IAetherPipeConsumer` directly on a `ThingComp` (do **not** redefine the interface; reference `TorannMagic.Core.dll`). `MapComponent_AetherFlow` auto-discovers it on `building.AllComps` and skips self-delivery via `(ext as ThingComp)?.parent == sender`.
- Keep `CanAcceptFromPipe` cheap and side-effect-free (`parent.Spawned`, `!parent.IsBrokenDown()`, buffer space).
- Return the **exact** accepted units from `AcceptFluidFromPipe(int impuritySlot, float offeredPipeUnits)`, clamped to `[0, offeredPipeUnits]`. Return `0f` for rejected impurity slots or full buffers.
- Handle Pure Mana (`-1`) and each impurity (`0` Necrotic, `1` Wild, `2` Anima, `3` Void) explicitly.

## 3. Performance rules

- Use `CompTickRare` (250 ticks) or throttled intervals instead of scanning rooms, pawns, or stockpiles every tick.
- Cache sibling comps (`CompGlower`, `CompFlickable`, `CompPowerTrader`, etc.) in `PostSpawnSetup` rather than calling `GetComp<T>()` repeatedly.
- Avoid LINQ and unnecessary string formatting in `CompInspectStringExtra()` and `PostDraw()`.
- Use `Log.ErrorOnce` with `GenText.StableStringHash(...)` in repeating code paths.

## 4. Building & headless testing

Build with outputs outside the repository (`-p:GameDir`, `-p:HarmonyPath`, `-p:ModAssemblyPath`, `-p:CoreAssemblyPath` override local defaults):

```powershell
dotnet build Source/TorannMagic.AetherAppliances/TorannMagic.AetherAppliances.csproj -c Release `
  "-p:GameDir=<RimWorldDir>" `
  "-p:HarmonyPath=<Harmony17AssembliesDir>/0Harmony.dll" `
  "-p:ModAssemblyPath=<TorannMagicDll>" `
  "-p:CoreAssemblyPath=<TorannMagicCoreDll>" `
  "-p:OutputPath=<OutDir>/appliance/out/" `
  "-p:BaseIntermediateOutputPath=<OutDir>/appliance/obj/" `
  -p:NuGetAudit=false
```

**Headless verification:**
- Confirm clean Release compilation against the target `TorannMagic.dll` and `TorannMagic.Core.dll`.
- Validate XML well-formedness for every edited file under `v1.7/Defs/` and `v1.7/Patches/` (`[xml](Get-Content -Raw <file>)`).
- For pipe-network contract checks, run the `AetherFlow` filter in `kelnmaari/RWoM/tests/run-regression-tests.ps1`.
- Write any addon-specific headless assertions (e.g. `AcceptFluidFromPipe` clamping, impurity rejection, `PostExposeData` round-trip) against `UnityStubs.dll` + `Assembly-CSharp.dll` with `COMPlus_JitNoInline=1` if using Harmony patches.
- **In-game check:** connect an appliance to a live `AetherPipeNetwork`, test Pure Mana and impurity feeding, save/reload, and verify no duplicate effects or `Player.log` errors.

## 5. Hygiene & safety

- Never delete or overwrite `About/PublishedFileId.txt` (ASCII, no BOM).
- Preserve Scribe field names on stored units/settings across updates.
- Only bump `modVersion` in `About/About.xml` when preparing a release.
