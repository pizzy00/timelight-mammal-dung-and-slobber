TimeLight Mammal Dung and Slobber [MeitouClient Only]
===================================================

MeitouClient Only (Requires MeitouClient >=0.26.0, verified on official stable 0.52.0; open-ended gameVersion to survive future updates; does not run in stock Kenshi or RE_Kenshi).
Stock Kenshi does not support C# code mods or custom Vulkan PostPass shaders.

What It Does
------------
Adds low-compute GPU shader saliva, wet mouth sheen, muscle body sweat,
species-shaped dung piles with Kenshi diet-driven colors and flies, and
live 3D procedural audio to all Kenshi mammals:
- Supported Mammals: Bonedogs & Wolves, Bulls (Wild / Pack / Domestic), Garrus,
  Goats, Gorillos, and Landbats (plus individual on/off toggles per animal).
- Mouth Slobber & Drool Ropes: Wet lip/tongue/chin glisten, stretching jaw
  bridges, swaying gravity-draped drool ropes, and falling droplets scaled to each animal.
- Muscle & Body Sweat: Patchy hide/fur darkening, sculpted shoulder/neck/flank
  glisten, and trickling sweat beads (automatically avoids pack tops).
- Species-Shaped Dung Piles & Buzzing Flies:
  - Garru: stacked horse-style boluses extruded from the hollow tail-tip cloaca
  - Bull: broad concentric layered cow patty rings with splash clods
  - Bonedog & Landbat: coiled/crossed firm carnivore logs
  - Goat: scattered cluster of discrete oval goat pellets
  - Gorillo: broad conical omnivore mound
- Diet-Based Multi-Color Poop (100% Real In-Game Kenshi Foods):
  Reads carried and recently eaten food in animal inventories with species diet
  and biome fallbacks:
  - Wheatstraw / Flour -> classic straw brown
  - Cactus / Greenfruit / Hemp / Riceweed / Chewsticks / Cooked Vegetables -> olive green
  - Raw Meat / Dried Meat / Meatwrap / Severed Limbs -> crimson with bone flecks
  - Foul Raw Meat / Swamp critters -> chartreuse bile green with tinted steam
  - Dustwich / Bread / Dried Fish -> warm desert ochre
  - Bloodrum / Grog / Sake / Hashish -> deep burgundy-plum
  - Ashlands grit -> smoky soot charcoal
  - Gohan / Foodcube / Ration Pack -> golden-ochre
- Live 3D Audio: Species pitch-scaled mouth slobber and recorded buzzing
  desert flies via MeitouClient Streams API 4. Poop drop sound effects are
  OFF by default so visuals persist quietly while playing; optional
  species-matched CC0 manure drop recordings (real cow dung recording for
  bulls, organic bolus plops for garrus and gorillos, compact drops for
  bonedogs and landbats, and sand pellet patter for goats) can be enabled in
  Settings -> Mods or via `animal dumpsfx on` (zero synthetic FM poop tones).
- Healthy Animal Filter: Dead, knocked-out, unconscious, coma, playing-dead,
  or ragdolled animals never poop, drool, or sweat.

In-Game Controls
----------------
- Settings -> Mods -> TimeLight Mammal Dung and Slobber
- Console command: animal [status|on|off|sweat [on|off]|dump [all|diet|on|off|clear]|diet [auto|straw|green|meat|foul|ochre|bloodrum|ash|gohan]|species <name> <on|off>|sfx [on|off]|dumpsfx [on|off]|preset <natural|subtle|heavy|cinematic>|set <key> <val>|reset|save|reload|help]

Notice
------
Active work in progress / beta. Built with AI-assisted coding and tooling, with open
GPL-3.0 source. Please report bugs and issues on the MeitouClient Modding Discord:
https://discord.gg/uz6HxCxSWx
