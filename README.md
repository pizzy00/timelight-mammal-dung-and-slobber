# TimeLight Mammal Dung and Slobber [MeitouClient Only]

> **MeitouClient Only:** Requires official stable **MeitouClient 0.26.0 through 0.43.3 (`>=0.26.0 <0.44.0`)** ([VlcekM/MeitouClient](https://github.com/VlcekM/MeitouClient)). This is a pure C# code mod using official MeitouClient API 4 hooks, custom Vulkan PostPass shaders, and `ModContext.Streams` audio. It does **not** run in stock Kenshi or RE_Kenshi.

Multi-mammal GPU shader mouth saliva, muscle body sweat, species-shaped dung piles with **Kenshi food diet-based multi-color palettes** and buzzing desert flies, and live 3D mouth slobber and recorded housefly audio for Kenshi mammals (dead or knocked-out animals never poop, drool, or sweat). Poop drop sound effects are **off by default** so visuals persist silently while playing, with optional species-matched CC0 manure drop recordings (real cow patty recording for bulls, heavy organic bolus plops for garrus and gorillos, compact damp drops for bonedogs and landbats, and dry pellet patter for goats) available via Settings > Mods (`Poop drop sound effects`) or `animal dumpsfx on`.

## Supported Mammals & Dung Shapes

- **Bonedogs & Wolves:** Coiled/crossed firm carnivore logs + bone flecks
- **Bulls (Wild, Pack, Domestic):** Broad layered cow patty rings with splash clods + chewing jaw slobber
- **Garrus:** Stacked horse-style boluses extruded straight out of the hollow tail-tip cloaca (`Bip01 TailNub`)
- **Goats:** Scattered clusters of small oval goat pellets
- **Gorillos:** Broad omnivore mounds + heavy shoulder/chest sweat
- **Landbats:** Coiled carnivore/scavenger logs + jaw drool ropes

## Diet-Based Multi-Color Poop Palettes (In-Game Kenshi Foods)

Inspects real carried and recently eaten food in animal inventories (via `ITickSystem`) with species-natural and biome fallbacks for wild beasts:
- `straw` (Wheatstraw / Flour): classic earthy olive-umber
- `green` (Cactus / Greenfruit / Hemp / Riceweed / Chewsticks / Cooked Vegetables): leafy cactus olive-green
- `meat` (Raw Meat / Dried Meat / Meatwrap / Severed Limbs): dark iron-crimson with bone splinters
- `foul` (Foul Raw Meat / Swamp flora): sickly chartreuse-bile green with tinted steam
- `ochre` (Dustwich / Bread / Dried Fish): warm burnt desert ochre
- `bloodrum` (Bloodrum / Grog / Sake / Hashish): deep burgundy-plum
- `ash` (Ashlands grit / soot): smoky charcoal with pale ash flecks
- `gohan` (Gohan / Foodcube / Ration Pack): golden-ochre

## Build & Tests

```bash
dotnet build TimeLightAnimalDung.csproj -c Release
dotnet run --project tests/TimeLightAnimalDungTests.csproj -c Release
```

## Notice (Beta / WIP & AI Disclosure)

- **Beta / WIP:** Active work in progress; report bugs in the MeitouClient Modding Discord: https://discord.gg/uz6HxCxSWx
- **AI Disclosure:** Built with AI-assisted coding and tooling under **GPL-3.0-or-later**.
