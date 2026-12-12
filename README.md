# Winged Flail

A **Battle Brothers** mod that adds a new weapon: the **Winged Flail**, a one-handed war flail: a worn wooden haft,
a plain iron chain and a single winged iron head. Famed versions of it can turn up as well.

## The weapon

| | Winged Flail | Three-Headed Flail | Flail |
|---|---|---|---|
| Damage | 30-75 | 30-75 | 25-55 |
| Armor damage | 100% | 100% | 100% |
| Ignores armor | 30% | 30% | 30% |
| Durability | 60 | 60 | 72 |
| Weight | 10 | 10 | 8 |
| Value | 1500 | 1500 | 1300 |
| Skills | **Flail**, **Lash** | Cascade, Hail | Flail, Lash |

It hits as hard as the Three-Headed Flail, but with one head: each attack is a single strike, like the plain Flail.
It ignores Shieldwall, can be gripped with both hands for more damage, and counts as a flail for Flail Mastery.
With Reforged it has the Reach of a one-handed flail (4).

## The famed Winged Flail

A named version with a famed name ("Death Knell", "Vespers", "Ser Konrad's Raven", ...), worth 3400 crowns. Like every
famed weapon it rolls better numbers than the plain one: more damage, more armor damage, more durability, less
weight and so on. It comes in three looks: **gilded** (blued haft, golden wings), **crimson** (red leather grip,
silver wings) and **blackened** (gunmetal steel with brass fittings, the flanges pierced, the chain with riveted
leather links).

## Where to find it

It is a northern weapon: only northern weaponsmiths sell it, never marketplaces or southern shops.

- **Weaponsmiths** in the north sell the Winged Flail wherever they sell the Three-Headed Flail, just as often and at the
  same price.
- **Bandits and undead** that fight with a Winged Mace sometimes carry a Winged Flail instead: bandit leaders and
  Fallen Heroes, and with Reforged also Robber Barons.
- **The famed version** turns up wherever famed weapons do: carried by champions, in the loot of locations, as a
  reward, and now and then at a northern weaponsmith. Southern weaponsmiths and gladiators never have one.

## Requirements

- Modern Hooks

Works with or without MSU, Modular Vanilla and Reforged. With Reforged, champions roll the famed version from
Reforged's own famed weapon table too.

## Installation

Put the zip (unextracted) into the game's `data` folder. **Safe to add to an existing savegame.** Not safe to remove
from a campaign once a Winged Flail exists in it (in a shop, the stash or someone's hands): that save would no longer
load.

## Development

- In-hand sprites: `unpacked_brushes/winged_flail` (packed with the mod kit's
  `bbrusher pack brushes/winged_flail.brush unpacked_brushes/winged_flail`). The game stores sprite sheets upside down;
  bbrusher handles that, so the source PNGs are the right way up.
- All art is drawn by `tools/WingedFlailArt.cs` (C#, System.Drawing): load it with PowerShell's
  `Add-Type -ReferencedAssemblies System.Drawing -Path tools/WingedFlailArt.cs`, then
  `[WingedFlailArt]::RenderAll('<folder>')`. The looks are the `Plain`, `Gilded`, `Crimson` and `Blackened` styles in that file.

## Changelog

**0.1.5**
- The plain Winged Flail's chain and head are lit like the vanilla Flail's: dark iron with bright highlights where the
  light catches them. In hand, the links are chunkier and the head is a little bigger, so they read at a glance

**0.1.4**
- The plain Winged Flail's chain and head are a lighter iron, so they stand out on the battlefield instead of
  blending into grass and mud

**0.1.3**
- The plain Winged Flail's wooden haft gets an iron hand guard a third of the way up, as on the Flail, so the hand
  cannot slide up towards the chain

**0.1.2**
- A northern weapon now: sold only by northern weaponsmiths (no marketplaces, no southern shops); southern
  weaponsmiths and gladiators never have the famed one
- Carried by every bandit and undead that can carry a Winged Mace: bandit leaders and Fallen Heroes, and with
  Reforged also Robber Barons
- The plain Winged Flail's inventory icon gets the same soft black outline as vanilla weapons

**0.1.1**
- The plain Winged Flail is now a soldier's weapon: worn wooden haft, plain iron chain, plain iron head
- New famed look: **blackened** (gunmetal steel, brass fittings, pierced flanges, leather-linked chain)

**0.1.0**
- First version: the Winged Flail and its famed version; sold by weaponsmiths and armories, carried by bandit leaders,
  famed version in the named weapon lists (and Reforged's champion table)
