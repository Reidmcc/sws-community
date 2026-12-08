# Profiles and the fingerprint

Everyone in a match must use the same profile.

A fingerprint of the profile, made from the rules plus every value (normalized), is part of the network version. So players on different profiles are refused at connect. The log's `profile:` line shows it, and the settings app shows it in its header, computed the same way.

`profile=Default` is built in: no rules and no changes of your own. It plays with [the live game's balance](live-balance.md), 45 values from `live_balance.ini` that are part of the fingerprint, so it no longer has the game's own network version and doesn't connect to v0.8.1 or earlier.

With no `profile=` line, the older `rules.ini` is read instead. Missing rules count as on.

The release ships these profiles in its `profiles` folder:
- **AsIntended:** both exploits removed.
- **NoMultidrift:** pinballing allowed, multidrifting removed.
- **Version 4.2 Base:** the balance in the game's files, in place of the live one that every other profile plays with ([live-balance.md](live-balance.md)).
- **Bomber Escort Fleet Battle:** a ready-to-play mode where only the bomber creep sink capital ships ([players-vs-capital-ships.md](players-vs-capital-ships.md)).
