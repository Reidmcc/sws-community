# The live game's balance

The mod plays with the balance Star Wars: Squadrons has today, not the one in its files. This page says what that
means, how to get the files' values back, and what has and hasn't been checked.

## Why there are two balances

The game's last balance passes never reached its files. Version 4.2 was the last update that changed them. After
that, changes were delivered as data the game downloads when it signs in: 45 values on 27 configs. They include:

- afterburner costs on every ship;
- B-wing and A-wing shields;
- the TIE Defender's shield regeneration, afterburner and missile counts;
- cooldowns on the jammer, the sensor array and the Defender's power system;
- the B-wing's turn-rate penalty while firing (-0.4 for the rotary cannons and -0.3 for the lasers, where the files
  say -0.6 and -0.45).

On EA's own servers every player gets those values. In a match the game hosts on your PC, which is how the mod's
matches and the game's own solo matches run, only the server half of the game applies them. The other half keeps the
files' values. A B-wing then has the new shields and the old boost speed, and a Defender launches with six missiles
where the server's own maximum says four. The unmodded game's solo matches do the same.

## What the mod does

`live_balance.ini`, beside the mod, holds the 45 values as they were read from a running game on 2026-12-07.

- **They are the default.** The mod applies them to the game's data under your profile. A value your profile sets
  wins; every other one in the file is used. With `profile=Default` you get all 45.
- **Both halves of the game get the same numbers.** The mod also overwrites the game's downloaded copy with whatever
  the data now says, so the server half can't undo a value your profile changed.
- **The settings app shows them as the game's own values,** with the files' value beside each: `4  (files: 6)`.
  Resetting a row goes back to the live value.
- **They don't need EA's servers.** The values come from the file, so they stay if the download ever stops.

A value from the file goes to the config it names and to no other. Your own change to a player ship's value still
goes on to that ship's vs-AI bot, as before.

## The files' values: Version 4.2 Base

The release ships a profile, **Version 4.2 Base**, that sets each of the 45 values back to the one in the game's
files. Pick it, or duplicate it, to play or tune from the balance as it shipped.

## Everyone needs the same values

The live values are part of the [fingerprint](profiles.md), like a profile's own. So:

- Everyone in a match needs the same `live_balance.ini`. A release ships one; don't edit it. To change a value, set
  it in a profile.
- **A player on v0.8.2 or earlier can't join a match hosted with this version, and the other way round, on any
  profile.** Their games would use different numbers, and the mod refuses the connection on purpose. Update
  together.
- Without the file, the mod uses the files' values and says so in its log.

## What has been checked

- The 45 values were read from the game's memory in one launch and decoded against the game's data. Each one's name
  was matched to a value the mod already recorded, at the files' number.
- The stand-in test covers the rules: the file's values under the profile's, none passed to a vs-AI bot, and the
  game's downloaded copy brought to the data for each kind of value.
- Read from the game's code: where the game applies its downloaded values, and the layout the mod writes them in.

Flown (2026-12-17, on the updated game, Steam, hosting, the Default profile): a Defender launched with 4 missiles, where
the game without this gives 6, and the mod's log showed EA's downloaded copy and the config data agreeing on all 45
values. Not yet flown: a profile that changes one of the 45 (a B-wing's shields and boost speed are the ones to try),
Version 4.2 Base, a joiner's side, and the EA app's copy.
Which half of the game decides each of the 45 values is known for three of them only, which is why the mod gives
both halves the same number.

The research is in `notes/override-table.md`.
