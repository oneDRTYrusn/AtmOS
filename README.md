# AtmOS

Airlocks, oxygen, and breach sealing for Space Engineers. One programmable block, no mods required.

**[Subscribe on the Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3839240337)**

**[Read the full guide on Steam](https://steamcommunity.com/sharedfiles/filedetails/?id=3839240337)**

AtmOS runs the air on your ship or station. Tag your blocks in their Custom Data and it handles the rest. No timers, no groups, no event controllers wired into a rat's nest.

## What it does

- **Airlocks** that seal, pump, and open in the right order, from buttons, sensors, or commands.
- **Airlock tanks** kept separate from your main oxygen, fed from it automatically when they run low, and purged when they get too full.
- **Rooms** that seal themselves when the hull is breached, with alarm lights and sounds.
- **Lockdowns** by room, by zone, or for the whole ship.
- **Doors** that close behind you.
- **Screens** that show each airlock, room, and door, plus an overview of the whole ship.
- **Hangars** with doorway sensors, purge hatches, and chase lights.
- **Remote commands** from other ships, protected by keys.

## What you need

- One programmable block.
- In-game scripts enabled (Experimental mode).
- No mods or DLC required. Modded and DLC blocks work too.

## Install

1. Open [`AtmOS.cs`](AtmOS.cs) and copy everything in it.
2. In game, open a programmable block, press **Edit**, delete what's there, and paste.
3. Press **Check code**, then **Remember & Exit**.

AtmOS fills the programmable block's Custom Data with every setting at its default. Setup problems show up on the block's info panel, each with a code explained in the guide.

`AtmOS.cs` is the packed build that fits under the game's 100,000-character limit. [`AtmOS_source.cs`](AtmOS_source.cs) is the same script with full names and comments, for reading or modifying. It's too long to paste into the game as is.

## Your first airlock

Put each tag on its own line in the block's **Custom Data**, not its name.

| Block | Custom Data |
|---|---|
| Chamber vent | `Airlock: Starboard` |
| Airlock tank | `Airlock: Starboard` |
| Door to the ship | `Airlock Int: Starboard` |
| Door to space | `Airlock Ext: Starboard` |

Then wire a button on each side to run the programmable block with `Starboard int` or `Starboard ext`.

**The one rule:** the airlock tank and chamber vent sit on their own conveyor line, **not** joined to your main oxygen. AtmOS feeds that line from your main supply on its own when it runs low. Warning code A10 tells you if they're linked.

Everything else, from refill valves, purging, rooms, and zones to hangars, planets, and remote commands, is in the [Steam guide](https://steamcommunity.com/sharedfiles/filedetails/?id=3839240337), along with a full reference for every tag, command, setting, and warning code.

## Status

**0.12.0** is the first public release, a beta. It's been tested on a bench in space and on planets, but not on every build out there. Version 1.0 comes after the beta.

## Reporting a problem

Open an issue here, or leave a comment on the Steam guide. Set `debug=true` under `[System]` in the programmable block's Custom Data, and include:

- What the info panel says for the airlock or room involved.
- The script's version, from the top of the info panel.
- What you expected to happen, and what happened instead.

## License

MIT. See [LICENSE](LICENSE).

---

AtmOS by oneDRTYrusn.
