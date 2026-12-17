STAR WARS: Squadrons community server mod
=========================================

Play Squadrons with other people without EA's servers: one player hosts a match on their own PC, the others join it.
Project page, source and issues: https://github.com/Reidmcc/sws-community

This is early and experimental. Two-player Fleet Battles and co-op vs AI have been played; expect rough edges.


Before you start (please read)
------------------------------
- You need your own copy of the game, from Steam or the EA app. Bought it from the Epic Games Store? The EA app
  installs it, and here it counts as the EA app's copy. Start it once the normal way (from the Epic Games launcher)
  before using the mod: your account holds it under its own licence id, which the mod reads from the EA app's log.
  If the game closes a few seconds after the mod starts it, or the launcher says it doesn't know your copy, run
  sws_check.exe and attach its report to a new issue on the project page. It changes nothing: it reads the game's exe,
  and for the EA app's copy the EA app's log, from which it takes only this game's licence ids, times and error texts.
  Read the report before you post it.
- Let Steam or the EA app update the game first. On December 17, 2026 both updated it, and the update changed the game's
  own network version number: an updated player and one who hasn't updated can't join each other, with or without the
  mod. This release of the mod is for the updated game (it still knows the one from before);
  v0.8.1 and older run only on the game from before the update.
  Everyone in a match needs the updated game and the same release of the mod.
- The EA app's copy has been supported since v0.5.0, when it was tested in a custom match vs AI with the mod's
  unlocks, loadouts and creep settings working. What has been added since is built for it too, but has mostly been
  flown on Steam's copy only. Please tell us how it goes.
- Known limitation on a new account: the loadout screens don't show the list of a loadout's components under it. Seen
  on a new EA account, where the game does the same without the mod; we think a new Steam account is the same. It
  seems to wait until the account has earned some customization. We
  think levelling the account up fixes it (single player counts): a high-level account shows the list, though we
  haven't watched one account cross over. The loadouts themselves work, all five slots included; a loadout's edit
  screen shows its parts.
- The game runs without EasyAntiCheat (started directly, not through EA's launcher). The launcher refuses to start if
  EasyAntiCheat is running.
- The mod keeps the game off EA's game servers. The menus still show EA's online play, but joining an EA game, invites,
  matchmaking (quick play) and custom matches on EA's servers are blocked before anything is sent, and any other request
  to create or join an EA game is refused. A custom match created as Dogfight, Fleet Battles or PvB Co-op starts as the
  mod's own local match instead, so forgetting to pick "Solo vs AI" still works. After pressing quick play,
  Multiplayer & Training stays closed until you restart the game.
- The game still signs in to EA's account services. Loading a mod into it carries some risk to your EA account. We think
  it is low (anti-cheat isn't running, and the mod keeps the game off matchmaking and EA's game servers), but nobody can
  promise it is zero. It's your call.
- Nothing in your game folder is changed. A Steam copy needs a steam_appid.txt you add yourself (below), which you can
  delete any time; the EA app's copy needs nothing there.
- To remove the mod: delete this folder (and, for a Steam copy, steam_appid.txt from the game folder).
- Antivirus: Windows Defender may flag the mod as Trojan:Win32/Wacatac.H!ml and remove sws_server.dll. It's a false
  positive (a machine-learning guess at what the launcher does: start your game and load the mod's DLL into it), and
  it's being reported to Microsoft. The source is public, and the release page lists each file's SHA-256 hash. If
  Defender removes the files, you can choose to allow just this folder (Windows Security > Virus & threat protection >
  Manage settings > Exclusions). Please don't turn your antivirus off.


One-time setup
--------------
1. Steam copy only: in your game folder (right-click Squadrons > Manage > Browse local files), create a text file
   named steam_appid.txt containing just:  1222730
   Have both a Steam copy and an EA app copy? Choose one under Game copy in sws_settings.exe's Play page. Starting
   sws_launch.exe by itself uses Steam's; to make it use the other, create launch.ini beside it with these two lines
   (your path may differ):
       [launch]
       game=C:\Program Files\EA Games\STAR WARS Squadrons\starwarssquadrons.exe
   EA app copy only: if you have just installed or reinstalled the game, start it once from the EA app and quit,
   before using the mod. Until then EA shows an "Activate your game" window and the game doesn't start.
2. Put this folder anywhere outside the game folder, for example on your Desktop.
3. A network path between the players. The tested way is Tailscale (tailscale.com, free): everyone installs it, and the
   host shares their PC with the others in Tailscale's admin page. The host's address is their Tailscale IP (100.x.y.z).
   docs/networking.md on the project page explains what sharing gives the others, and has a Tailscale access rule
   that lets them reach only the game on your PC.


Settings: sws_settings.exe
--------------------------
Double-click sws_settings.exe for everything below without editing files:
- Play: host (pick the match type) or join (type the host's address, keep favorites), then Launch. With both a Steam
  and an EA app copy installed, Game copy chooses which one starts.
- Rules and fixes: turn the profile's exploit rules (zero-throttle pinballing, multidrifting) and map fixes (Zavian
  Abyss's middle X-wing creep pack spawning 3 ships instead of 5) on or off. Each is off unless you turn it on.
  Players against capital ships: how much players' hits hurt capital ship hulls, and whether they hurt their shields.
  Extra countermeasures and auxiliaries: let a ship carry another ship's, like a tractor beam on the TIE Defender.
  Creep packs: what each Fleet Battles creep pack flies, and whether creep engage aggressively (following the
  phases), fire missiles, carry torpedoes on the bombers and fly with the vs-AI bots' handling; and creep hull and
  shields by ship type. docs/creep.md on the project page explains each.
- Profile and values: pick, make, copy, rename, import or delete profiles; and change
  any of the game's values (speeds, shields, hull, weapons, components...) for every ship, each with its default and the
  range it's allowed. Under each weapon, the Weapon group has what it does besides shooting, such as the rotary
  cannons' and beams' turn-rate penalty (docs/weapon-effects.md on the project page). Hover over a value to see what it does. Reset one value or all of them to default. The
  fingerprint at the top must match everyone else's.
  Each ship's Size makes it smaller or bigger, model and hitbox together (0.5 to 1.5). docs/ship-size.md on the
  project page lists the sizes closest to canon.
The values list fills in as you play: the mod records each part of the game the first time it loads it.

Or by hand (server.ini, open it in Notepad):
- HOST: leave "join=" empty, and pick the mode on the "match_mode=" line: fleet (Fleet Battles), coop (co-op vs AI),
  solo, or dogfight.
- JOIN: put the host's address after "join=", for example  join=100.101.102.103
- PROFILE: "profile=" picks the rules, fixes and values. Everyone in a match must use the same profile, or the host's game refuses
  the connection on purpose.
    Default        the game as it is played today: no rules or fixes, and the live game's balance (see below)
    Version 4.2 Base
                   the same, with the balance in the game's files in place of the live one
    NoMultidrift   pinballing allowed, multidrifting removed
    AsIntended     both exploits removed
    Bomber Escort Fleet Battle
                   a Fleet Battles mode where only the AI bomber creep can sink capital ships: players' hits do
                   nothing to them, and the players fight to escort their own bombers and stop the enemy's. A
                   starting point to tune (creep damage, the bombers' hull, the packs).
  Profiles are files in the profiles folder; you can copy one and edit it, or use sws_settings.exe.
- THE LIVE BALANCE: the game's last balance changes never reached its files. live_balance.ini holds them (45 values),
  and the mod applies them under every profile: a value your profile sets wins. The settings app shows them as the
  game's own values, with the files' value beside each. Don't edit the file: everyone in a match needs the same
  one, so a player on v0.8.1 or earlier can't join a match on this version, or the other way round. Update together.
  More: docs/live-balance.md on the project page.


Playing
-------
1. Steam running (for the EA app's copy: the EA app running and signed in), Squadrons closed.
2. Click Launch in sws_settings.exe and confirm in the window it opens. The game starts.
   (Or double-click sws_launch.exe, read what it says, type YES and press Enter.)
3. The game goes straight into the match's lobby after its loading screens, usually without showing the main menu:
   the host's own match (per match_mode, on the map chosen in sws_settings.exe), and for a joiner the host's.
   Joiners: launch once the host's lobby is up; a joiner whose host isn't up yet tries twice more.
   If you do land on the main menu, leave it alone for half a minute. If the match still doesn't start, or you've
   turned this off (autostart=0 in server.ini): in the game, start a SOLO CUSTOM MATCH VS AI, on the host and on
   every joiner. It works the same way.
4. Every ship component and cosmetic is unlocked, and EA's error 327 shouldn't appear.
5. Loadouts you save, in the hangar or in a match's briefing room, are kept in loadouts.txt beside this file and
   aren't sent to EA. When you update the mod, keep loadouts.txt along with server.ini and your profiles.


If something goes wrong
-----------------------
The logs folder beside this file has a server_<date>_<time>.status.txt for each launch. It records what the mod and the
game's connection did (addresses, packet counts, timings), nothing else from your PC. Attach the newest one to an issue
on the project page, with what you saw on screen.

EA app copy (a copy bought in the Epic Games Store too): if the game closes right after starting, the EA app most
likely doesn't hold the game under the licence id the mod named. That happens when the EA app's account has changed,
or the game is now owned another way. The settings app says "The game closed. Checking why..." and, a few seconds
later, shows a window that says so and what to do. In short: wait for that window, then press Launch once more, since
the mod passes over an id the EA app has just refused (the EA app takes a couple of seconds to record it). If it still
closes, start the game once the normal way (from the EA app, or from the Epic Games launcher if you bought it there),
quit, and launch through the mod again. If launch.ini has an ea_offer line, remove it. sws_check.exe's report says
which id the mod takes and what the EA app answered.


License: CC BY-NC-SA 4.0 (non-commercial). Not affiliated with or endorsed by Electronic Arts, Motive Studio or Lucasfilm.
