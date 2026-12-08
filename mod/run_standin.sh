#!/bin/sh
# The stand-in test: runs the server DLL's test build in test_server_target.exe, a stand-in for the game that plants the
# game's code bytes and data at the addresses the DLL hooks, through the real launcher. It needs no game. Build first
# (build_server.bat and build_app.bat), then run this from Git Bash (or `bash mod/run_standin.sh`; CI runs it too).
#
# For the test it copies the stand-in's server.ini, limits.ini, profile and a made-up unlock list into build\. Your own
# files there are saved first and put back when it ends, however it ends. Its logs are moved to build\standin_logs\.
# It passes when the stand-in prints ALL PASS and the settings app computes the same profile fingerprint as the DLL.
set -u
HERE=$(cd "$(dirname "$0")" && pwd)
B="$HERE/build"
T="$HERE/test_profiles"
OUT="$B/standin_logs"

if tasklist //FI "IMAGENAME eq starwarssquadrons.exe" 2>/dev/null | grep -qi starwarssquadrons; then
    echo "REFUSING: the game is running (the stand-in test swaps files in build\\ that the game reads)"; exit 1
fi
for f in sws_launch.exe sws_server_test.dll test_server_target.exe sws_settings_test.exe; do
    [ -f "$B/$f" ] || { echo "build\\$f is missing: run build_server.bat and build_app.bat first"; exit 1; }
done
mkdir -p "$OUT" "$B/profiles"
SAVE="$OUT/saved"; mkdir -p "$SAVE"
FILES="server.ini limits.ini defaults.ini unlock_ids.txt loadouts.txt live_balance.ini"
for f in $FILES; do [ -f "$B/$f" ] && cp "$B/$f" "$SAVE/$f"; done
rm -f "$B/loadouts.txt"   # the test starts with no saved loadouts
restore() {
    for f in $FILES; do
        if [ -f "$SAVE/$f" ]; then mv -f "$SAVE/$f" "$B/$f"; else rm -f "$B/$f"; fi
    done
}
trap restore EXIT

cp "$T/server_standin.ini" "$B/server.ini"
cp "$T/limits_standin.ini" "$B/limits.ini"
cp "$T/live_standin.ini" "$B/live_balance.ini"
cp "$T/unlock_ids_standin.txt" "$B/unlock_ids.txt"
cp "$T/StandIn.ini" "$B/profiles/StandIn.ini"
START="$OUT/.start"; touch "$START"; sleep 1

# The launcher starts the stand-in and returns; the stand-in inherits its output (redirected to a file here) and keeps
# writing until it exits, so wait for it.
RESULT="$OUT/standin_output.txt"
( cd "$B" && ./sws_launch.exe --target "$(cygpath -w "$B/test_server_target.exe")" --dll sws_server_test.dll --yes ) > "$RESULT" 2>&1
sleep 2
i=0
while tasklist //FI "IMAGENAME eq test_server_target.exe" 2>/dev/null | grep -qi test_server_target; do
    i=$((i + 1)); [ $i -gt 240 ] && { echo "the stand-in is still running after 2 minutes; stopping it"; taskkill //F //IM test_server_target.exe >/dev/null 2>&1; break; }
    sleep 0.5
done
cat "$RESULT"

# The DLL's log: the development PC's logs folder or the one beside the DLL. Only the stand-in's (dedicated mode) move.
LOG=""
for d in "/e/sws_community/probe_logs" "$B/logs"; do
    [ -d "$d" ] || continue
    for f in $(find "$d" -maxdepth 1 -type f -newer "$START" 2>/dev/null); do
        if [ "${f##*.}" = "txt" ] && grep -q "server: dedicated=1" "$f" 2>/dev/null; then LOG="$OUT/$(basename "$f")"; mv -f "$f" "$OUT/"
        elif [ "${f##*.}" = "bin" ]; then mv -f "$f" "$OUT/"; fi
    done
done

STATUS=0
grep -q "^ALL PASS" "$RESULT" || { echo "STAND-IN FAILED"; STATUS=1; }
# The settings app must compute the profile's fingerprint exactly as the DLL does (the network version depends on it).
DLLFP=$( [ -n "$LOG" ] && grep -oE "profile: 'StandIn'.*fingerprint [0-9a-f]{8}" "$LOG" | grep -oE "[0-9a-f]{8}$" | head -1 )
APPFP=$( cd "$B" && ./sws_settings_test.exe "$(cygpath -w "$B")" StandIn | grep -oE "fingerprint [0-9a-f]{8}" | grep -oE "[0-9a-f]{8}$" | head -1 )
if [ -n "$DLLFP" ] && [ "$DLLFP" = "$APPFP" ]; then echo "PASS  the settings app and the DLL agree on the StandIn fingerprint ($APPFP)"
else echo "FAIL  fingerprints differ: DLL '${DLLFP:-none}', settings app '${APPFP:-none}'"; STATUS=1; fi
# override_log: the game's attribute-modifier override table, written out when its contents change. The stand-in's has two
# ids (the second reached through a left child) and three float pairs; the client's slot is empty.
if [ -n "$LOG" ] && grep -q "overrides: the server override table ([0-9a-f]*) is in use; 4 id(s), 8 attribute list(s)" "$LOG" \
   && grep -q "overrides:   server id 00000b0b float attribute a77a0002 modifier 7c4a0003 = 0.25" "$LOG" \
   && grep -q "overrides:   server id 00c0ffee float attribute a77a0001 modifier 7c4a0001 = -0.400000006" "$LOG" \
   && grep -q "overrides:   server id 00c0ffee float attribute a77a0001 modifier 7c4a0002 = 1.5" "$LOG" \
   && grep -q "overrides: the game has no client override table" "$LOG"; then
    echo "PASS  override_log wrote the game's override table: both ids, each pair, and the empty client table"
else echo "FAIL  override_log's lines missing or wrong"; grep "overrides:" "$LOG" 2>/dev/null | head -8; STATUS=1; fi
# The live balance: live_standin.ini's values under the profile's, and the game's table brought to the config data. The
# table's entries for the two configs the stand-in has (ten values: plain float, int and Vec3, a Float and a Vec3
# modifier) each held a number the data doesn't; the two ids with no config are left as they are (the lines above).
LB=0
live() { if [ -n "$LOG" ] && grep -qF -- "$1" "$LOG"; then :; else echo "      missing: $1"; LB=1; fi; }
live "live balance: 3 value(s) from"
live "live balance: starshipmovementconfig_xwingai_bot.afterburnermaxspeed is left to the profile"
live "value starshipmovementconfig_xwing.afterburneraxisturnrate.x = 12 (the live game's value, live_balance.ini)"
live "live balance: starshipmovementconfig_xwing.afterburnermaxspeed: the game's server table had 210; set to the config's 250"
live "live balance: starshipmovementconfig_xwing.afterburneraxisturnrate.x: the game's server table had 1; set to the config's 12"
live "live balance: starshipmovementconfig_xwing.afterburneraxisturnrate.y: the game's server table had 2; set to the config's 7"
live "live balance: starshipmovementconfig_xwing.afterburneraxisturnrate.z: the game's server table had 3; set to the config's 90"
live "live balance: starshipweaponconfig_las_reb_xwing.weaponfiring.timebetweenautomaticshotsattribute: the game's server table had 0.200000003; set to the config's 0.100000001"
live "live balance: starshipweaponconfig_las_reb_xwing.weaponfiring.burstfirenumshotsattribute: the game's server table had 4; set to the config's 5"
live "live balance: starshipweaponconfig_las_reb_xwing.weapon.attributemodifier.axisturnratesfactor: the game's server table had -0.899999976; set to the config's -0.400000006"
live "live balance: starshipweaponconfig_las_reb_xwing.weapon.attributemodifier.driftaxisturnrate.x: the game's server table had -0.899999976; set to the config's -0.600000024"
live "live balance: starshipweaponconfig_las_reb_xwing.weapon.attributemodifier.driftaxisturnrate.y: the game's server table had -0.899999976; set to the config's -0.400000006"
live "live balance: starshipweaponconfig_las_reb_xwing.weapon.attributemodifier.driftaxisturnrate.z: the game's server table had -0.899999976; set to the config's -0.300000012"
live "live balance: the game's server table: 4 config(s), 2 not loaded now; 10 value(s) set to the config data's, 0 already equal"
if [ -n "$LOG" ] && grep -q "WRITE FAILED" "$LOG"; then echo "      a write failed"; LB=1; fi
if [ $LB = 0 ]; then echo "PASS  live balance: the file's values under the profile's, and the game's table set to the config data (ten values of five kinds; two ids with no config left alone)"
else echo "FAIL  live balance: lines missing or wrong"; grep "live balance:" "$LOG" 2>/dev/null | head -20; STATUS=1; fi
# ... and how the table is filled: the table's own number, the resend it owes, the client's number, and the server's
# source buffer (size and first bytes), reached the way the game's own getter reaches it. No such line for the client.
if [ -n "$LOG" ] && grep -q "overrides: filling: the server table's state 0, its number 5a5a0001; a resend to the client is owed, the client's number 5a5a0002; its source data is 7 bytes, starting 10203040506070$" "$LOG" \
   && ! grep -q "overrides: filling: the client" "$LOG"; then
    echo "PASS  override_log wrote how the server's table is filled: its numbers and its source data"
else echo "FAIL  override_log's filling line missing or wrong"; grep "overrides: filling" "$LOG" 2>/dev/null | head -4; STATUS=1; fi
# Every config the mod recorded must be in a group the settings app's tree shows. A group missing from the tree's order
# hides its configs without a word: the modifier sets and effect inputs were hidden that way on 2026-12-07.
GRP=$( cd "$B" && ./sws_settings_test.exe "$(cygpath -w "$B")" --groups 2>&1 ); GRC=$?
if [ $GRC -eq 0 ] && echo "$GRP" | grep -q "applyaffectorinput_sensorscramble.*Effect inputs" \
    && echo "$GRP" | grep -q "assaultshield_maneuverability.*Modifier sets"; then
    echo "PASS  every recorded config is in a group the settings app shows (the modifier set and the effect input among them)"
else echo "FAIL  a recorded config is in a group the settings app doesn't show"; echo "$GRP" | grep "NO GROUP" | head -5; echo "$GRP" | tail -1; STATUS=1; fi
# local_loadouts (on by default): the stand-in's save wrote loadouts.txt with the three good records and not the bad one
L="$B/loadouts.txt"
if [ -f "$L" ] && grep -q "^ship Rebel_Flex_Loadout 00050000 00050001" "$L" && grep -q "^pilot Rebel_pilot_loadout 00070000" "$L" \
    && grep -q "^profile PlayerProfile_1 00030000" "$L" && ! grep -q "Rebel_Siege_Loadout" "$L" \
    && [ -n "$LOG" ] && grep -q "loadouts: the save's send to EA dropped" "$LOG" \
    && grep -q "your saved loadouts laid over 3 of them" "$LOG"; then
    echo "PASS  local loadouts: loadouts.txt holds the saved records, and the log shows the send dropped and the records laid over EA's"
else echo "FAIL  local loadouts: loadouts.txt or its log lines missing or wrong"; STATUS=1; fi
# loadout_log=1 (server_standin.ini): the stand-in's loadout save, the setter it calls, and the two pilot loadouts
if [ -n "$LOG" ] && grep -q "loadouts: SAVE from .* (connection 2)" "$LOG" \
    && grep -q "loadouts: set by .*, state 1, status 0, connection 2: pilot 2, ship 0, profile 1" "$LOG" \
    && grep -q 'loadouts:   pilot\[0\] +20="Rebel" +28=00000000,00000000 +30=00001234' "$LOG" \
    && grep -q "loadouts:   pilot\[1\] .* +30=00005678" "$LOG" && grep -q "loadouts:   profile\[0\] .* +28=00009abc" "$LOG"; then
    echo "PASS  loadout_log logged the save, the presets it set, and each loadout"
else echo "FAIL  loadout_log lines missing or wrong in the log"; STATUS=1; fi
# spawn_log=1 (server_standin.ini): the stand-in's two starship spawns, one that made a ship and one that didn't
if [ -n "$LOG" ] && grep -q "spawn: entity .* -> ship 5a5a0001" "$LOG" && grep -q "spawn: entity .* -> NOTHING SPAWNED" "$LOG"; then
    echo "PASS  spawn_log logged both starship spawns and their outcome"
else echo "FAIL  spawn_log lines missing from the log"; STATUS=1; fi
# hit_log=1 (server_standin.ini): two hits on the stand-in's U-wing, logged in the ship's own frame
if [ -n "$LOG" ] && grep -q "hit: starshiphealthdamagedata_uwing: transform found in the physics component+0x80; the impact point is info+0x30" "$LOG"    && grep -q "hit: starshiphealthdamagedata_uwing part 2 kind 0 material 3 damage 27.0 at (1.00, 2.00, 3.00) velocity ?[[:space:]]*$" "$LOG"    && grep -q "hit: starshiphealthdamagedata_uwing part 2 kind 0 material 3 damage 27.0 at (-4.00, 0.50, 10.00) velocity (-[2-5][0-9]\.[0-9], 0\.0, 0\.0)" "$LOG"; then
    echo "PASS  hit_log found the ship's frame and logged both hits in it"
else echo "FAIL  hit_log lines missing or wrong"; STATUS=1; fi
# capital_damage_log: the light cruiser's hull (ignores AI damage) takes a blast and a hit from a starship without the player
# mark; the drop rule's verdict, the 5 s summary and the shield bubble's first hit are logged
if [ -n "$LOG" ] && grep -q "capdmg: first hit on CapitalShipHealthSettings_LightCruiser (hull, which ignores AI damage)" "$LOG" \
   && grep -q "capdmg: CapitalShipHealthSettings_LightCruiser hull: blast of 4000 from starships without the player mark (mark 0) -> 2000 taken (creep: the ignore-AI rule set aside); health 46000" "$LOG" \
   && grep -q "capdmg: CapitalShipHealthSettings_LightCruiser hull, 5\.[0-9] s; starships without the player mark 1 hits, 4000 asked, 2000 taken; no starship 1 hits, 1000 asked, 0 taken (some dropped); health 46000" "$LOG" \
   && grep -q "creep: capital ships take creep damage, hull and shield (the PvP levels' ignore-AI-damage rule set aside for creep)" "$LOG" \
   && grep -q "capdmg: first hit on ShieldHealthSettings_Raider (shield bubble)" "$LOG"; then
    echo "PASS  capital_damage_log named the ships, judged the drop rule, summed the hits by attacker, at the profile's capital_damage 50%"
else echo "FAIL  capital_damage_log lines missing or wrong"; STATUS=1; fi
# extra items ([extra_items] in StandIn.ini): the TIE fighter's power system and laser turret are left out as the profile is
# read; the U-wing's power system comes from the Defender, which carries it stock, not from the A-wing, which gets it
# first in the same pass; the item
# no ship has is named
if [ -n "$LOG" ] && grep -q "\[extra_items\] tiefighter: 2 item(s) left out" "$LOG" \
   && grep -q "extra items: uwing's hangar also offers aux_advancedpowersystem (tiedefender's, auxiliary)" "$LOG" \
   && grep -q "extra items: no ship carries an item named nonexistent_item" "$LOG" \
   && grep -q "extra items: tiedefender's hangar also offers" "$LOG" \
   && grep -q "extra items: uwing's hangar no longer offers mine_laser_mine (its default auxiliary now tractor_beam), radar_jamming" "$LOG" \
   && grep -q "extra items: tieinterceptor keeps all its stock auxiliaries" "$LOG" \
   && grep -q "loadouts: a uwing loadout holds an item uwing doesn't offer" "$LOG"; then
    echo "PASS  extra items: the impossible items left out, the unknown one named, sources from stock lists, the Defender's additions, the U-wing's removals, the Interceptor's minimum and the resolver's default logged"
else echo "FAIL  the extra items log lines are missing"; STATUS=1; fi
# players against capital ships ([rules] in StandIn.ini): the profile summary names both settings
if [ -n "$LOG" ] && grep -q "players: their hits (and the vs-AI bots') do 40% damage to capital ship hulls" "$LOG" \
   && grep -q "players: their hits (and the vs-AI bots') do no damage to capital ship shields" "$LOG"; then
    echo "PASS  the profile summary names players' damage to capital hulls (40%) and shields (off)"
else echo "FAIL  the players-against-capital-ships summary lines are missing"; STATUS=1; fi
# online guard (on by default): it says so at startup, and each block is logged, the backstops included
if [ -n "$LOG" ] && grep -q "server: online_guard=1: joining or creating a game on EA's servers is blocked" "$LOG" \
   && grep -q "guard: a custom match set to Fleet Battles would be created on EA's servers; it starts as the local Solo vs AI match" "$LOG" \
   && grep -q "guard: BLOCKED matchmaking (quick play, or a party.s) on EA's servers; the menu was told it failed (reason 6, Matchmaking_QueryError; sent)" "$LOG" \
   && grep -q "guard: BLOCKED joining game abcdef on EA's servers" "$LOG" \
   && grep -q "guard: BLOCKED joining a player's game on EA's servers" "$LOG" \
   && grep -q "guard: BLOCKED an EA game-server request (GameManager joinGame, 0x09)" "$LOG" \
   && grep -q "guard: EA GameManager request createGameTemplate (0x0a)" "$LOG" \
   && grep -q "guard: BLOCKED a join to an EA game server that got past the other guards" "$LOG" \
   && grep -q "guard: BLOCKED a connect to '203.0.113.5:25200' (not this PC, not the join address)" "$LOG" \
   && grep -q "guard: EA GameManager request joinGame (0x09), the party group's own" "$LOG" \
   && grep -q "no other guard caught; caller 0x[0-9a-f]" "$LOG" \
   && ! grep -q "guard: BLOCKED a connect to '127.0.0.1" "$LOG"; then
    echo "PASS  online guard: every block logged with the tripwire's callers, the party's own join let through, a local connect left alone"
else echo "FAIL  online guard log lines missing"; STATUS=1; fi
# auto-start: announced at startup, one start on Sissubo after the main menu, the lobby noticed, and no second start
if [ -n "$LOG" ] && grep -q "server: auto-start: once the main menu is ready, the game goes straight into the local custom match (Sissubo)" "$LOG" \
   && grep -q "autostart: starting the local custom match (start 1; Sissubo; [0-9.]* s after the main menu was up, EA's loadouts in)" "$LOG" \
   && grep -q "autostart: in the custom match's lobby" "$LOG" \
   && ! grep -q "autostart: starting the local custom match (start 2" "$LOG"; then
    echo "PASS  auto-start: one start, logged with its map, and the lobby noticed"
else echo "FAIL  auto-start log lines missing or wrong"; STATUS=1; fi
# fire_log: the bomber's node on the capital ship was read back twice, valid both times
if [ -n "$LOG" ] && grep -q "fire: bomber [0-9a-f]* on [0-9a-f]* (tags 2): 2 checks, 2 valid; failed tags 0, range 0" "$LOG"; then
    echo "PASS  fire_log read the AI fire check's map back and tallied the bomber's checks"
else echo "FAIL  fire_log line missing or wrong"; STATUS=1; fi
# lock-ons on a resized ship (#50): the two weapons and the radar target were corrected and the weapon with a bad child
# was left whole; lock_log tallied the cone tests of the weapon without a transform slot and of the one with its own,
# with the forward axis's length and the dot it gives; the auto-lock search's two runs with the radar target's axes; and
# the resized ship's component tree, written out once
if [ -n "$LOG" ] && grep -q "ship scale: ywing_ai: 3 weapon and radar target components keep unit axes, so lock-on cones work on the resized ship; some transforms didn't look right" "$LOG" \
   && grep -q "lock: auto-lock weapon [0-9a-f]* (+1a0 0): its search ran 2 times; the radar target's axes are 0.000 0.000 0.500 long (right, up, forward; path bytes 0 0, axis 0)" "$LOG" \
   && grep -q "lock: weapon [0-9a-f]* (+1a0 0, component vtable 0): 1 cone tests, 1 passed; forward axis length 0.500; last: cone 10.0 to 10.0 deg, target 100 m off, dot 0.500" "$LOG" \
   && grep -q "lock: tree [0-9a-f]*: 3 entries (capacity 3), 3 transform slots; the weapon is entry 1; entity axes 1.000 1.000 1.000 long" "$LOG" \
   && grep -q "lock: tree [0-9a-f]*: 2: parent 1, subtree 0, slot 2, vtable 0, type 0; no data; first 0.00 0.00 -6.00, axes 1.000 1.000 1.000; world 0.00 0.00 -3.00, forward 0.500" "$LOG" \
   && [ "$(grep -c 'lock: tree [0-9a-f]*: 3 entries' "$LOG")" = "1" ] \
   && grep -q "lock: weapon [0-9a-f]* (+1a0 0, component vtable 0): 2 cone tests, 2 passed; forward axis length 0.500; last: cone 8.0 to 8.0 deg, target 100 m off, dot 0.500; capital-ship shortcut off" "$LOG"; then
    echo "PASS  ship scale logged the lock components it fixed, and lock_log what the cone test and the auto-lock search read"
else echo "FAIL  ship-scale lock components or lock_log line missing or wrong"; STATUS=1; fi
# creep hull by ship type: the profile's Y-wing value wins over the creep default; the A-wing pack keeps the default
if [ -n "$LOG" ] && grep -q "creep: ywing creep: hull 900 (the profile's), shields 600 (the creep default)" "$LOG" && grep -q "creep: awing creep: hull 125 (the creep default)" "$LOG"; then
    echo "PASS  creep hull and shields: a profile value wins over the creep default, by ship type"
else echo "FAIL  creep durability lines missing or wrong"; STATUS=1; fi
# sws_check's EA app licence lines (2026-12-05), from a made-up log in the real line format (tools/gen_ealog_fixture.py).
# No line is copied as written: each is rebuilt from its time, level, function name and the values of a few allowed
# keys. The words in capitals in the log stand for what must not reach the report; several cases are the second
# reader's (PR 57): a user folder and arguments in the launch line, a web address in a licence line, another game's
# warning and an account-naming error inside the twenty seconds, times that don't parse or go backwards, an id inside
# another word, a list of content ids, user and persona ids and a split-up token in a line of ours.
if [ -f "$B/sws_check.exe" ]; then
    # the section only, from its first line to the empty line after it (the tool's last line holds the project's address)
    EA=$("$B/sws_check.exe" --no-pause --ea-log "$T/eadesktop_sample.log" 2>&1 | sed -n "/^EA app's log/,/^\$/p")
    has() { printf '%s\n' "$EA" | grep -qF -- "$1"; }
    EAOK=1
    for want in \
        "EA app's log: eadesktop_sample.log" \
        "The EA app started the game as offer Origin.OFR.50.0003112: 2 times, last at 2026-01-10T23:30:00.000Z" \
        "The game asked for its licence as offer Origin.OFR.50.0003112: 1 time" \
        "The game asked for its licence as offer Origin.OFR.50.0004097: 1 time" \
        "through its Epic Games Store helper (EAEgsProxy.exe), last at 2026-01-10T20:00:00.200Z" \
        "ClientLauncher::requestLicenseAndLaunch: offer[Origin.OFR.50.0003112] content[16124549]" \
        "2026-01-10T20:00:20.000Z INFO  ContentHandlers::requestLicense: offer[Origin.OFR.50.0003112] contentId[16124549]" \
        "handleGameConnectionChange: sdkName[OriginSDK] connected[true] id[Origin.OFR.50.0003112]" \
        "requestSource[Origin SDK] slug[star-wars-squadrons] contentId[16124549]" \
        "contentId[16124549] error[Entitlement not found]" \
        "2026-01-10T21:00:08.000Z ERROR services::LicenseManager::onResponse:  \"License denied by the server\"" \
        "2026-01-10T21:00:10.000Z ERROR services::entitlement::refresh:  (its text is withheld: it may name an account)" \
        "2026-01-10T21:00:15.000Z FATAL services::LicenseManager::fail:  \"License subsystem failed with code <number>\"" \
        "offer[Origin.OFR.50.0003112]  \"License request denied for offer []\"" \
        "2026-01-10T22:00:00.000Z INFO  services::LicenseManager::requestLicense: slug[star-wars-squadrons] contentId[16124549]" \
        "The EA app found no entitlement for offer Origin.OFR.50.0004097: 2 times, last at 2026-01-10T23:00:00.060Z" \
        "2026-01-10T23:00:00.060Z INFO  domain::model::content::entitlementHelpers::findByContentId: contentId[Origin.OFR.50.0004097]" \
        "The mod's launcher would name offer Origin.OFR.50.0003112: from the EA app's log: the EA app last started the game under it, 2026-01-10T23:30:00.000Z." \
        "2026-01-10T22:00:09.000Z WARN  services::LicenseManager::check: contentId[16124549]  \"License warning for contentId[] content[]\"" \
        "services::entitlement::cache: offer[Origin.OFR.50.0005555] contentId[16124549]" \
        "The last 20 such lines:"; do
        has "$want" || { echo "      (sws_check: missing: $want)"; EAOK=0; }
    done
    for never in SOMEUSER EPICNAME SHORTPW gameArgs workingDirectory SECRETLAUNCHARGUMENT lic.example URLUSER 0009999 1999999 \
        TELEMETRYUSER PRESENCEUSER OTHERGAMEERROR KIND3USER 1000123456789 signin.example URLSTATEVALUE setUrl Reconcile 12345678 \
        MUCHLATER SPACESTAMP BACKWARDS example.com PERSONA77 1000999888777 eyJ SIGPART ABCDEFGHIJ LOOSEID 1888888 1777777 \
        NOTABSLINE "as offer :" "offer[]  " "http" "Note:" JANEQPUBLIC "as offer Origin.OFR.50.0005555"; do
        has "$never" && { echo "      (sws_check: copied, and must not be: $never)"; EAOK=0; }
    done
    # the second sample: the account changed. The offer the game last got its licence under has been refused since,
    # so the launcher would pass it over for a known one, and says what to do if that fails too
    EA=$("$B/sws_check.exe" --no-pause --ea-log "$T/eadesktop_sample2.log" 2>&1 | sed -n "/^EA app's log/,/^\$/p")
    for want in \
        "The mod's launcher would name offer Origin.OFR.50.0003112: a known offer: the EA app's log shows none that still works for this game (it found no entitlement for Origin.OFR.50.0004097 at 2026-01-11T10:05:00.060Z)." \
        "Note: the EA app's log shows no licence that still works for this game; if the game closes, start it once the normal way." \
        "The EA app found no entitlement for offer Origin.OFR.50.0004097: 2 times"; do
        has "$want" || { echo "      (sws_check, second sample: missing: $want)"; EAOK=0; }
    done
    if [ "$EAOK" = 1 ]; then echo "PASS  sws_check rebuilds only this game's licence lines from an EA app log, from allowed values, and names the offer the launcher takes"
    else echo "FAIL  sws_check's EA app licence lines"; STATUS=1; fi

    # The launcher itself (sws_launch.exe --show-ea-offer: the offer it would name and why; it starts nothing and needs
    # no game). LOCALAPPDATA points at a folder under standin_logs holding a made-up EA app log; launch.ini cases run
    # from a copy of the launcher in its own folder. The second reader of PR 58 asked for the launcher to be run.
    EAL="$OUT/ealauncher"; rm -rf "$EAL"; LOGS="Electronic Arts/EA Desktop/Logs"
    for d in one two none bak three four five; do mkdir -p "$EAL/$d/$LOGS"; done
    for k in 3:three 4:four 5:five; do cp "$T/eadesktop_sample${k%%:*}.log" "$EAL/${k##*:}/$LOGS/EADesktop.log"; done
    cp "$T/eadesktop_sample.log" "$EAL/one/$LOGS/EADesktop.log"; cp "$T/eadesktop_sample2.log" "$EAL/two/$LOGS/EADesktop.log"
    cp "$T/eadesktop_sample.log" "$EAL/bak/$LOGS/EADesktop.bak"; printf 'nothing about an offer here\r\n' > "$EAL/bak/$LOGS/EADesktop.log"
    for d in ini inibad iniold; do mkdir -p "$EAL/$d"; cp "$B/sws_launch.exe" "$EAL/$d/"; done
    printf '[launch]\r\nea_offer=Origin.OFR.50.0007777\r\n' > "$EAL/ini/launch.ini"
    printf '[launch]\r\nea_offer=Origin.OFR.50.0007777 ; my copy\r\n' > "$EAL/inibad/launch.ini"
    printf '[launch]\r\nea_offer=Origin.OFR.50.0004097\r\n' > "$EAL/iniold/launch.ini"
    win() { if command -v cygpath >/dev/null 2>&1; then cygpath -w "$1"; else printf '%s' "$1"; fi; }
    offer() { LOCALAPPDATA="$(win "$EAL/$1")" "$2" --show-ea-offer ${3:-} < /dev/null 2>&1; }   # log folder, launcher, extra arguments
    LOK=1
    expect() { case "$2" in *"$3"*) ;; *) echo "      (launcher, $1: missing: $3)"; echo "$2" | sed 's/^/        got: /'; LOK=0;; esac; }
    R=$(offer one "$B/sws_launch.exe");  expect "the log's last line of this game" "$R" "EA app copy: content 16124549, offer Origin.OFR.50.0003112 (from the EA app's log: the EA app last started the game under it, 2026-01-10T23:30:00.000Z), today's launch code -."
    case "$R" in *"Note:"*) echo "      (launcher: a note where the log's offer still works)"; LOK=0;; esac
    R=$(offer one "$B/sws_launch.exe" "--content 1999999"); expect "another content id" "$R" "content 1999999, offer Origin.OFR.50.0009999 (from the EA app's log: the game last got its licence under it, 2026-01-10T23:40:00.000Z),"
    R=$(offer two "$B/sws_launch.exe");  expect "an offer refused since it last worked" "$R" "offer Origin.OFR.50.0003112 (a known offer: the EA app's log shows none that still works for this game (it found no entitlement for Origin.OFR.50.0004097 at 2026-01-11T10:05:00.060Z)),"
    expect "the note with it" "$R" "Note: the EA app's log shows no licence that still works for this game; if the game closes, start it once the normal way."
    R=$(offer none "$B/sws_launch.exe"); expect "no log" "$R" "offer Origin.OFR.50.0004097 (the mod's default: the EA app's log names no offer for this game),"
    expect "the note with no log" "$R" "Note: the EA app's log shows no licence that still works for this game; if the game closes, start it once the normal way."
    printf '%s\n' "$R" > "$EAL/start_real_4097.txt"   # the launcher's own line for a start naming that offer, for the popup check below
    R=$(offer bak "$B/sws_launch.exe");  expect "the rotated log" "$R" "offer Origin.OFR.50.0003112 (from the EA app's log: the EA app last started the game under it, 2026-01-10T23:30:00.000Z),"
    R=$(offer one "$EAL/ini/sws_launch.exe"); expect "launch.ini's offer" "$R" "offer Origin.OFR.50.0007777 (launch.ini's ea_offer),"
    R=$(offer one "$EAL/inibad/sws_launch.exe"); expect "a launch.ini value that isn't an offer id" "$R" "offer Origin.OFR.50.0003112 (from the EA app's log"
    expect "and its note" "$R" "Note: launch.ini's ea_offer isn't an offer id, so it was passed over."
    R=$(offer two "$EAL/iniold/sws_launch.exe"); expect "launch.ini's offer, refused since" "$R" "offer Origin.OFR.50.0004097 (launch.ini's ea_offer),"
    expect "and its note" "$R" "Note: the EA app has refused launch.ini's ea_offer since it last worked; if the game closes, delete that line."
    # the second review of PR 58, each shown failing by a run before the fix:
    # other games' refusals after this game's: this game's refused offer is still the one named, and theirs never appear
    R=$(offer three "$B/sws_launch.exe"); expect "other games' refusals" "$R" "ea-offer: chosen=Origin.OFR.50.0004097 why=4 refused=Origin.OFR.50.0003112 refused_when=2026-01-12T11:00:00.000Z"
    case "$R" in *0009999*|*JANEQOFFER*) echo "      (launcher: another game's refused offer is named)"; LOK=0;; esac
    C=$("$B/sws_check.exe" --no-pause --ea-log "$T/eadesktop_sample3.log" 2>&1 | sed -n "/^EA app's log/,/^\$/p")
    expect "sws_check on the same log" "$C" "it found no entitlement for Origin.OFR.50.0003112 at 2026-01-12T11:00:00.000Z"
    case "$C" in *0009999*|*JANEQOFFER*) echo "      (sws_check: another game's refused offer is printed)"; LOK=0;; esac
    # the account changed and changed back: the offer refused longest ago is next, not the default for good
    R=$(offer four "$B/sws_launch.exe"); expect "two account changes" "$R" "ea-offer: chosen=Origin.OFR.50.0003112 why=5 refused=Origin.OFR.50.0004097 refused_when=2026-01-13T13:00:00.000Z"
    expect "its reason" "$R" "the one refused longest ago"
    # twenty other games' refusals first: this game's lines are still recorded
    R=$(offer five "$B/sws_launch.exe"); expect "a log full of other games' refusals" "$R" "ea-offer: chosen=Origin.OFR.50.0004097 why=4 refused=Origin.OFR.50.0003112 refused_when=2026-01-14T11:00:00.000Z"
    if [ "$LOK" = 1 ]; then echo "PASS  the launcher names the offer the EA app's log shows still works; launch.ini's wins; a refused or missing one gets a known offer and a note"
    else echo "FAIL  the launcher's choice of offer id"; STATUS=1; fi

    # The settings app's popup after an EA app copy closes right after starting (EaRefusal in Core.cs, through the test
    # tool): its text comes from the launcher's report afterwards. A start that named the offer the EA app then refused
    # gets it, worded for what the next start will do; a refusal older than the start, a start that named another
    # offer, and a Steam start get none.
    LOK=1
    R=$(offer two "$B/sws_launch.exe"); expect "the report line for a program" "$R" "ea-offer: chosen=Origin.OFR.50.0003112 why=4 refused=Origin.OFR.50.0004097 refused_when=2026-01-11T10:05:00.060Z"
    printf '%s\n' "$R" > "$EAL/report_two.txt"; cp "$B/sws_launch.exe" "$EAL/iniold/"; offer two "$EAL/iniold/sws_launch.exe" > "$EAL/report_iniold.txt"
    printf "EA app copy: content 16124549, offer Origin.OFR.50.0004097 (test), today's launch code 1.\r\nStarted pid 1 with sws_server.dll queued to load at startup.\r\n" > "$EAL/start_4097.txt"
    printf "EA app copy: content 16124549, offer Origin.OFR.50.0003112 (test), today's launch code 1.\r\nStarted pid 1 with sws_server.dll queued to load at startup.\r\n" > "$EAL/start_3112.txt"
    printf "Started pid 1 with sws_server.dll queued to load at startup.\r\n" > "$EAL/start_steam.txt"
    closed() { "$B/sws_settings_test.exe" "$(win "$B")" --closed "$(win "$EAL/$1")" "$(win "$EAL/$2")" "$3" 2>&1; }   # the start's output, the report after, the start's time
    R=$(closed start_real_4097.txt report_two.txt 2026-01-11T10:04:50Z)
    expect "the offer read from the launcher's own line" "$R" "named Origin.OFR.50.0004097, content 16124549"
    expect "the popup from the launcher's own line" "$R" "Press Launch again: the mod will name another licence this time (Origin.OFR.50.0003112)."
    printf 'ea-offer: chosen=Origin.OFR.50.0003112 why=4 refused=Origin.OFR.50.0004097 refused_when=-\n' > "$EAL/report_notime.txt"
    R=$(closed start_4097.txt report_notime.txt 2026-01-11T10:04:50Z); expect "no popup for a refusal with no readable time" "$R" "(no popup)"
    R=$(closed start_4097.txt report_two.txt 2026-01-11T10:04:50Z)
    expect "the popup's reason" "$R" "doesn't hold Squadrons under the licence the mod named (Origin.OFR.50.0004097)"
    expect "the popup's next step" "$R" "Press Launch again: the mod will name another licence this time (Origin.OFR.50.0003112)."
    R=$(closed start_4097.txt report_iniold.txt 2026-01-11T10:04:50Z); expect "the popup where launch.ini names the offer" "$R" "Delete that line, then press Launch again."
    R=$(closed start_4097.txt report_two.txt 2026-01-11T10:06:00Z); expect "no popup for a refusal older than the start" "$R" "(no popup)"
    R=$(closed start_3112.txt report_two.txt 2026-01-11T10:04:50Z); expect "no popup where the start named another offer" "$R" "(no popup)"
    R=$(closed start_steam.txt report_two.txt 2026-01-11T10:04:50Z); expect "no popup for a Steam start" "$R" "(no popup: the start names no EA offer)"
    if [ "$LOK" = 1 ]; then echo "PASS  the settings app's popup for a start the EA app refused: its reason and next step, and none where it doesn't apply"
    else echo "FAIL  the settings app's popup text for a refused start"; STATUS=1; fi
else echo "FAIL  build\\sws_check.exe is missing"; STATUS=1; fi
[ -n "$LOG" ] && echo "log: $LOG"
exit $STATUS
