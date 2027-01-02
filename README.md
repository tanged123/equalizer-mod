# equalizer-mod
Equalize modded aircraft with vanilla in the inventory
<img width="1237" height="667" alt="Photoroom-20260512_183024371" src="https://github.com/user-attachments/assets/cb578635-ebed-4f4f-8e31-8d1a989d20e6" />

## AI aircraft and vehicle mix (2.5 and later)

Ordinary AI factions now fly a mix of the installed aircraft without getting more aircraft than the mission gives them.

- **How a launch works.** One of the mission's stocked aircraft is picked, then a modded aircraft with the same job (fighter, bomber, attack helicopter and so on) may fly in its place. The launch uses up the stocked airframe; the modded stock players draw on is untouched. The airframe comes back if the stand-in lands.
- **Common, Rare, AceOnly.** Every modded aircraft has an "AI Use" setting. Rare ones are chosen less often and come as a squadron of up to four of a type. All Rare types together stay within a quarter of the faction's AI aircraft limit, with room for at least one squadron. AceOnly ones (superplanes, flying lasers) are never launched by an ordinary faction; players and ace mods still can. Unknown aircraft are judged by price: 150 and up is Rare, 400 and up is AceOnly.
- **Mega weapons.** Modded nuclear, very expensive or very large weapons are kept off ordinary AI aircraft, which then fly another preset or a loadout built from their pylons. The game's own weapons still follow the mission's rules, and so does the game's own drone with a mod's weapons, such as the C-75 Mothership's.
- **Loadouts.** With a version of Modpack Balance that has ready-made loadouts, modded AI aircraft fly those, and so do the game's own when no preset of theirs is allowed. The one that shows the aircraft's strength comes up most, then those that suit the job of the aircraft it replaces. Anti-ship, submarine and anti-radar loadouts wait until the faction knows of such a target. A submarine counts for ten minutes after it was last heard, and makes its hunters (SH-52, MR-7) four times as likely. Weapons that the mission bans are left off, and a loadout that loses more than half of its weapons is not used. Transports and utility helicopters keep their own presets.
- **Ramp-up.** Stand-ins start at rank 2 and may be one rank higher for every ten minutes of the mission ("Start Rank", "Minutes Per Rank"). One may always match the rank of the aircraft it replaces.
- **Vehicles.** A depot sends out a modded vehicle in place of a vanilla one that does the same work 40% of the time ("Ground Mix", "Modded Share"). A vehicle fresh from a factory has the same chance, and its stand-in leaves the depot at once, because most missions hold back the first five or six of each type. The pairs are in `UnitTables.cs`. The Tank Pack's older tanks come more often early in a match, and its BrahMos launcher only once the side knows of an enemy ship. Nuclear and hypersonic launchers, and launchers that need their own battery, are left out. A mod whose commanders order exact vehicles can turn the swap off for its missions (`GroundMix.DepotsSwap`) and ask `GroundMix.ShareOf` which vehicles a side may order.
- **Ships.** The game never buys ships, so nothing changes in ordinary missions. For mods whose AI commanders buy them, `FleetMix` says which side sails what, which ships are rare, which hunt submarines and which are superweapons.
- **Faction arsenals.** Each side keeps to its own: western units for Boscali, eastern ones for Primeva, and some for both (`UnitTables.Arsenal`). The other side's aircraft are gone from the hangar, the AI launches one of its own with the same job for each stocked aircraft of the other side, and depots send out the side's own vehicle of that kind. On in every mission except the game's free flights and those that put the player into an aircraft of the other side (Furball, Dustbowl and two tutorials). The mission tag "Mixed Arsenals" turns it off, "Faction Arsenals" on. Units placed in the mission stay, and missions that already pick each side's aircraft and the test range are left alone. A menu can ask `FactionArsenals.Fits` whether to offer it and use `IsOn` and `Turn`, and a mod whose commanders buy units can ask `FactionArsenals.Allows`.
- **Mission bans.** A modded aircraft that a mission bans by name stays banned for that side.
- **Stock of top ranks.** Modded aircraft follow the vanilla aircraft of their own rank. The Alkyon AB-4 leads ranks 6 and up even if another mod changes its rank, so rank 7 aircraft follow it too. In the same way the VL-49 Tarantula stays with rank 2.
- **Settings.** Sections "AI Aircraft Mix" and "Aircraft AI Use" in `BepInEx/config/com.equalizer.unified.cfg`. "Leave These Missions Alone" switches the aircraft changes off for named missions, and "Log Launches" writes each AI launch to `LogOutput.log`.

## Nuclear Option 0.35 update (fork)

Version 2.4.0 updates the mod for Nuclear Option 0.35 (Unity 6):

- **Factory production hook.** 0.35 removed `Factory.ProduceUnit`, so Harmony's `PatchAll` threw on load and none of the mod's patches applied. Ground production now hooks the new private `Factory.Produce` and reacts only when it actually adds a unit.
- **Vehicle depot faction.** `VehicleDepot.NetworkHQ` is gone; the depot's `HQ` property (falling back to its attached unit's HQ) is used instead.
- **Anti-cheat.** Instead of scanning the stack trace for words like "return" or "refund", aircraft equalization now counts only real production: factory output and convoy deliveries. Airframes handed back by AI aircraft or players no longer print modded airframes. Turning off "Anti-Cheat Enabled" restores the old behaviour of counting every positive supply change.
- **New vanilla units.** Aircraft `vtoltrainer1`, `ucav1`, `cargojet1` and vehicles `hlt-e`, `hlt-mart`, `hlt-tbm`, `hlt-tbm-n`, `truck2-mlrs`, `landingcraft1`, `pilotdismounted` are recognised as vanilla, so they are no longer treated as modded. A new `Extra Vanilla Keys` setting lets you add keys from future updates without a rebuild.

### Building

The project compiles against the game's own assemblies. It defaults to the standard Steam install path; override it if yours differs:

```
dotnet build -c Release "-p:GameDir=D:/Games/Nuclear Option"
```

Copy `bin/Release/netstandard2.1/EqualizerMod.dll` into `BepInEx/plugins/`.
