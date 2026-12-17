// The settings app's model (issues #4, #5): profiles, limits, defaults and server.ini, read and written exactly as the
// DLL reads them (mod/sws_probe.cpp: load_profile, load_limits, find_limit, clamp_overrides, profile_fingerprint).
// The same Win32 ini functions are used for the files the DLL reads with them, so the app and the game can't disagree
// on what a file says, and the fingerprint shown here is the one the game will use.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace SwsSettings
{
    static class Ini
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        static extern uint GetPrivateProfileSectionW(string section, char[] buf, uint size, string file);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        static extern uint GetPrivateProfileStringW(string section, string key, string def, StringBuilder buf, uint size, string file);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        static extern bool WritePrivateProfileStringW(string section, string key, string value, string file);

        // the section's lines, as GetPrivateProfileSectionW gives them to the DLL
        public static List<string> Section(string file, string section)
        {
            var buf = new char[1 << 20];
            uint n = GetPrivateProfileSectionW(section, buf, (uint)buf.Length, file);
            var lines = new List<string>();
            int start = 0;
            for (int i = 0; i < n; i++)
                if (buf[i] == '\0') { if (i > start) lines.Add(new string(buf, start, i - start)); start = i + 1; }
            return lines;
        }
        public static string Get(string file, string section, string key, string def = "")
        {
            var sb = new StringBuilder(1024);
            GetPrivateProfileStringW(section, key, def, sb, (uint)sb.Capacity, file);
            return sb.ToString();
        }
        public static int GetInt(string file, string section, string key, int def)
        {
            int v; return int.TryParse(Get(file, section, key, def.ToString()).Trim(), out v) ? v : def;
        }
        // writes one key, keeping the rest of the file (comments included) as it is
        public static void Set(string file, string section, string key, string value) { WritePrivateProfileStringW(section, key, value, file); }
    }

    static class Num
    {
        // C's "%.9g", which the DLL uses for the fingerprint text
        public static string G9(double v) { return v.ToString("G9", CultureInfo.InvariantCulture).ToLowerInvariant(); }
        public static string Show(double v) { return v.ToString("G7", CultureInfo.InvariantCulture).ToLowerInvariant(); }
        public static bool TryParse(string s, out double v)
        {
            return double.TryParse((s ?? "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v) && !double.IsNaN(v) && !double.IsInfinity(v);
        }
        public static long LlRound(double v) { return (long)Math.Round(v, MidpointRounding.AwayFromZero); }
    }

    class Limit { public string Key; public double Lo, Hi; public bool IsInt, Neg1, Locked; public string Source = ""; }

    // limits.ini (tools/gen_limits.py): <category>.<field path without indices> = min,max,flags   ; source
    class Limits
    {
        public bool Loaded;
        public readonly Dictionary<string, Limit> ByKey = new Dictionary<string, Limit>(StringComparer.Ordinal);
        public readonly HashSet<string> Primary = new HashSet<string>(StringComparer.Ordinal);
        public readonly HashSet<string> Capital = new HashSet<string>(StringComparer.Ordinal);   // [capital]: <type>_capital
        public static readonly string[] Types = { "starshipmovementconfig", "starshipshielddata", "starshiphealthdamagedata",
            "starshippowermanagement", "starshipweaponconfig", "bulletconfig", "missileconfig", "explosionconfig",
            "enginecustom", "hullcustom", "shieldcustom",
            "capitalshiphealthsettings", "damagesectionsettings", "capitalshipsubsystemsettings",
            "capitalshipweakpointssettings", "capitalshipweaponsubsystemsettings", "capitalshipenginewashdamageareasettings",
            "damageovertimesettings", "shieldhealthsettings", "capitalshipresupplysubsystemsettings",
            "turrethealthsettings", "turretaimingsettings", "turrettargetcomputersettings",
            "turretfirepatternsettingsasset",   // capital ships and turrets (tools/gen_limits.py CAPITAL)
            "materialgrid",   // laser and ion damage against capital ships
            "shipscale",   // a starfighter's size (one per ship: shipscale_<ship>.scale)
            "incomschematicattributesconfig" };   // match rules: Fleet Battles' morale per kill, phase sizes, timers; Dogfight's

        public static Limits Load(string dir)
        {
            var L = new Limits(); string file = Path.Combine(dir, "limits.ini");
            if (!File.Exists(file)) return L;
            L.Loaded = true;
            foreach (var line in Ini.Section(file, "limits"))
            {
                int eq = line.IndexOf('='); if (eq <= 0 || line[0] == ';') continue;
                string key = new string(line.Substring(0, eq).Where(c => !char.IsWhiteSpace(c)).ToArray()).ToLowerInvariant();
                var m = Regex.Match(line.Substring(eq + 1), @"^\s*([-+0-9.eE]+)\s*,\s*([-+0-9.eE]+)\s*,([inx]*)");
                double lo, hi;
                if (!m.Success || key.Length == 0 || !Num.TryParse(m.Groups[1].Value, out lo) || !Num.TryParse(m.Groups[2].Value, out hi)) continue;
                string flags = m.Groups[3].Value; int semi = line.IndexOf(';', eq);
                L.ByKey[key] = new Limit { Key = key, Lo = lo, Hi = hi, IsInt = flags.Contains('i'), Neg1 = flags.Contains('n'),
                    Locked = flags.Contains('x'), Source = semi > 0 ? line.Substring(semi + 1).Trim() : "" };
            }
            foreach (var section in new[] { "primary", "capital" })
                foreach (var line in Ini.Section(file, section))
                {
                    if (line.Length == 0 || line[0] == ';') continue;
                    int eq = line.IndexOf('='); string name = eq >= 0 ? line.Substring(0, eq) : line;
                    name = new string(name.Where(c => !char.IsWhiteSpace(c)).ToArray()).ToLowerInvariant();
                    if (name.Length > 0) (section == "primary" ? L.Primary : L.Capital).Add(name);
                }
            return L;
        }
        // the DLL's find_limit: <type of the asset>.<field without [n]>
        public Limit Find(string asset, string field)
        {
            if (!Loaded) return null;
            string type = Types.FirstOrDefault(t => asset.StartsWith(t, StringComparison.Ordinal));
            if (type == null) return null;
            if (type == "enginecustom" || type == "hullcustom" || type == "shieldcustom") type = "starshipcustomconfig";
            else if (Capital.Contains(asset)) type += "_capital";
            else if (type == "starshipweaponconfig") type += Primary.Contains(asset) ? "_primary" : "_aux";
            string key = type + "." + Regex.Replace(field, @"\[[^\]]*\]", "");
            Limit l; return ByKey.TryGetValue(key, out l) ? l : null;
        }
        public static double Clamp(Limit l, double v)
        {
            if (l == null) return v;
            if (l.Neg1 && v == -1.0) return v;
            if (l.IsInt) v = Num.LlRound(v);
            return v < l.Lo ? l.Lo : v > l.Hi ? l.Hi : v;
        }
    }

    // defaults.ini (written by the DLL): [asset] field=stock value, for every config the mod has seen
    class Defaults
    {
        public readonly SortedDictionary<string, SortedDictionary<string, double>> Assets =
            new SortedDictionary<string, SortedDictionary<string, double>>(StringComparer.Ordinal);
        // each config's name as the game spells it ("; name=HullCustom_Chameleon_Xwing", written by the DLL)
        public readonly Dictionary<string, string> Names = new Dictionary<string, string>(StringComparer.Ordinal);
        public string NameOf(string asset) { string n; return Names.TryGetValue(asset, out n) ? n : null; }
        // each starfighter's size, a pseudo-config the DLL applies as the ship's blueprint loads (stock 1); listed whether
        // or not the game has loaded that ship yet, so every ship can be sized
        void AddShipScales()
        {
            foreach (var s in Catalog.Ships)
            {
                var f = new SortedDictionary<string, double>(new FieldOrder()); f["scale"] = 1.0;
                Assets["shipscale_" + s] = f;
                Names["shipscale_" + s] = "ShipScale";
            }
        }
        public static Defaults Load(string dir)
        {
            var d = new Defaults(); string file = Path.Combine(dir, "defaults.ini");
            if (!File.Exists(file)) { d.AddShipScales(); return d; }
            SortedDictionary<string, double> cur = null; string section = null;
            foreach (var raw in File.ReadAllLines(file))
            {
                string line = raw.Trim();
                if (section != null && line.StartsWith("; name=")) { d.Names[section] = line.Substring(7).Trim(); continue; }
                if (line.Length == 0 || line[0] == ';') continue;
                if (line[0] == '[' && line.EndsWith("]")) { string n = section = line.Substring(1, line.Length - 2); if (!d.Assets.TryGetValue(n, out cur)) d.Assets[n] = cur = new SortedDictionary<string, double>(new FieldOrder()); continue; }
                int eq = line.IndexOf('='); double v;
                if (cur != null && eq > 0 && Num.TryParse(line.Substring(eq + 1), out v)) cur[line.Substring(0, eq)] = v;
            }
            d.AddShipScales();
            return d;
        }
        // fields in a readable order: alphabetical, with array indices in numeric order
        class FieldOrder : IComparer<string>
        {
            public int Compare(string a, string b)
            {
                string pa = Regex.Replace(a, @"\[(\d+)\]", m => "[" + m.Groups[1].Value.PadLeft(4, '0') + "]");
                string pb = Regex.Replace(b, @"\[(\d+)\]", m => "[" + m.Groups[1].Value.PadLeft(4, '0') + "]");
                return string.CompareOrdinal(pa, pb);
            }
        }
    }

    // The countermeasures and auxiliaries a ship's hangar can offer from other ships ([extra_items]; the DLL's
    // extra_items_partition). Items by the game's internal names (each slot config's TelemetryName), from the game data:
    // every ship's default and unlockable weapon-slot configs whose slot type is 1 (countermeasure) or 2 (auxiliary).
    // Names are the game's own, as the hangar shows them (2026-10-30: the text is in the game's English text database,
    // Game/Localization/WSLocalization_English, but nothing in an item's data names its entry, so each item was matched
    // from the game's descriptions and Pseudo's eye). The New Republic calls the anti-fighter missile Quick-Lock; the grid
    // uses the Empire's name, as the community does (Pseudo, 2026-10-30).
    // Rows: primary weapons, then countermeasures, then auxiliaries, each sorted by name.
    // Primary weapons (Pseudo, 2026-12-02): a row is one ship's own weapon, "<ship>.<item>" in the profile file, because a
    // name is a different weapon on each ship. The rules are the DLL's (extra_prim): the same faction only; only the
    // primaries not every ship has; not to a ship with its own weapon of that name, except from the B-wing; one weapon of a
    // name per ship from the others, plus the B-wing's. Their names here are the app's own, not yet the hangar's.
    static class ExtraItems
    {
        public static readonly string[] Ships = { "xwing", "ywing", "awing", "uwing", "bwing", "tiefighter", "tiebomber", "tieinterceptor", "tiereaper", "tiedefender" };
        public static readonly string[] ShipNames = { "X-wing", "Y-wing", "A-wing", "U-wing", "B-wing", "TIE Fighter", "TIE Bomber", "TIE Interceptor", "TIE Reaper", "TIE Defender" };
        static readonly bool[] NoShields = { false, false, false, false, false, true, true, true, false, false };   // the 2-system TIEs
        public class Item { public string Id, Name; public bool Countermeasure, Primary; public string[] Stock; public int Kind { get { return Primary ? 0 : Countermeasure ? 1 : 2; } } }
        static Item I(string id, string name, bool cm, params string[] stock) { return new Item { Id = id, Name = name, Countermeasure = cm, Stock = stock }; }
        // the primaries a ship's kit holds that others of its faction may be given: the DLL's kExtraPrims
        static readonly string[][] Prims = {
            new[] { "burst", "auto_cannon_burst", "charge_cannon" },   // xwing
            new[] { "chain_gun", "auto_cannon_chain_gun" },            // ywing
            new[] { "charge_cannon", "smg" },                          // awing
            new[] { "auto_cannon_standard" },                          // uwing
            new[] { "factory_standard_prim_weap", "auto_cannon_standard", "chain_gun", "auto_cannon_chain_gun" },   // bwing
            new[] { "burst", "auto_cannon_burst", "charge_cannon" },   // tiefighter
            new[] { "chain_gun", "auto_cannon_chain_gun" },            // tiebomber
            new[] { "charge_cannon", "smg" },                          // tieinterceptor
            new[] { "auto_cannon_standard" },                          // tiereaper
            new[] { "burst", "charge_cannon" },                        // tiedefender
        };
        static string PrimName(string item)
        {
            switch (item)
            {
                case "burst": return "Burst Cannon";
                case "auto_cannon_burst": return "Burst Auto Cannon";
                case "charge_cannon": return "Charge Cannon";
                case "chain_gun": return "Chaingun";
                case "auto_cannon_chain_gun": return "Chaingun Auto-Aim";
                case "smg": return "SMG";
                case "auto_cannon_standard": return "Laser Auto Cannon";
                default: return "Laser";
            }
        }
        static IEnumerable<Item> PrimItems()
        {
            for (int s = 0; s < Prims.Length; s++)
                foreach (var item in Prims[s])
                    yield return new Item { Id = Ships[s] + "." + item, Name = ShipNames[s] + " " + PrimName(item), Primary = true, Stock = new[] { Ships[s] } };
        }
        // "<source>.<item>" for a ship: may that ship be given it (the DLL's extra_prim)
        public static bool PrimOk(int ship, string id)
        {
            int dot = id.IndexOf('.'); if (dot <= 0 || id[0] == '-') return false;
            int src = Array.IndexOf(Ships, id.Substring(0, dot)); string item = id.Substring(dot + 1);
            if (src < 0 || src == ship || (src < 5) != (ship < 5) || !Prims[src].Contains(item)) return false;
            bool own = item == "factory_standard_prim_weap" || Prims[ship].Contains(item);
            return src == 4 || !own;
        }
        public static readonly Item[] All = PrimItems().Concat(new[] {
            I("chaff_particles", "Chaff Particles", true, "awing", "bwing", "tiebomber", "tiedefender", "tiefighter", "tieinterceptor", "tiereaper", "uwing", "xwing", "ywing"),
            I("flare_warheads", "Seeker Warheads", true, "awing", "bwing", "tiebomber", "tiedefender", "tiefighter", "tieinterceptor", "tiereaper", "uwing", "xwing", "ywing"),
            I("missile_corrupter", "Sensor Inverter", true, "awing", "tiedefender", "tieinterceptor"),
            I("scramble_sensor", "Sensor Jammer", true, "awing", "bwing", "tiebomber", "tiedefender", "tiefighter", "tieinterceptor", "tiereaper", "uwing", "xwing", "ywing"),
            I("assault_shield", "Assault Shield", false, "bwing", "tiebomber", "tiefighter", "xwing", "ywing"),
            I("aux_advancedpowersystem", "APS", false, "tiedefender"),
            I("aux_bwing_rotation", "Gyro/Aux Control Module", false, "bwing"),
            I("beam", "Beam Cannon", false, "bwing", "tiebomber", "ywing"),
            I("bomb_ion", "Ion Bomb", false, "bwing", "tiebomber", "ywing"),
            I("bomb_standard", "Proton Bomb", false, "bwing", "tiebomber", "ywing"),
            I("droid_heal_standard", "Repair Droid", false, "xwing"),
            I("homing_missile_standard", "Concussion Missile", false, "tiedefender", "tiefighter", "xwing"),
            I("laser_turret", "Automatic Ion Cannon", false, "ywing"),
            I("mine_laser_mine", "Turret Mine", false, "tiereaper", "uwing"),
            I("mine_magnetic", "Seeker Mine", false, "awing", "bwing", "tiebomber", "tiedefender", "tieinterceptor", "tiereaper", "uwing", "ywing"),
            I("missile_anti_fighter", "Anti-Starfighter Missile", false, "awing", "tiedefender", "tieinterceptor"),
            I("missile_big_bang", "Goliath Missile", false, "tiebomber", "ywing"),
            I("missile_ion_(homing)", "Ion Missile", false, "tiedefender", "tiefighter", "tiereaper", "uwing", "xwing"),
            I("missile_ion_torpedo", "Ion Torpedo", false, "bwing", "tiefighter", "tiereaper", "uwing", "xwing"),
            I("missile_multi_lock", "Multi-Lock Missile", false, "tiebomber", "ywing"),
            I("missile_rocket", "Rockets", false, "awing", "bwing", "tiedefender", "tiefighter", "tieinterceptor", "xwing"),
            I("missile_swarm", "Cluster Missile", false, "awing", "tiedefender", "tieinterceptor"),
            I("missile_torpedo", "Proton Torpedo", false, "bwing", "tiebomber", "tiefighter", "xwing", "ywing"),
            I("radar_jamming", "Squadron Mask", false, "tiereaper", "uwing"),
            I("repair_kit_standard", "Repair Kit", false, "awing", "tiefighter", "tieinterceptor"),
            I("resupply", "Supply Droid", false, "tiereaper", "uwing"),
            I("sec_ionbeam", "Ion Beam", false, "bwing"),
            I("sensory_array", "Targeting Beacons", false, "tiereaper", "uwing"),
            I("shield_buff", "Tactical Shield", false, "tiereaper", "uwing"),
            I("stealth", "Targeting Jammer", false, "awing", "tieinterceptor"),
            I("tractor_beam", "Tractor Beam", false, "tiereaper", "uwing"),
        }).OrderBy(it => it.Kind).ThenBy(it => it.Primary ? Array.IndexOf(Ships, it.Stock[0]) : 0).ThenBy(it => it.Name, StringComparer.OrdinalIgnoreCase).ToArray();
        // an item the ship can't take: the B-wing's wing rotation, and the two beams, anywhere but their own ships (the beams
        // are drawn from their ship's laser mounts), and the Defender's power system without shields
        public static bool Impossible(int ship, string id)
        {
            if (id.IndexOf('.') >= 0) return !PrimOk(ship, id);   // a primary
            return id == "aux_bwing_rotation" || id == "sec_ionbeam" || id == "beam" || id == "laser_turret" || (id == "aux_advancedpowersystem" && NoShields[ship]);
        }
        public static bool IsStock(int ship, Item it) { return it.Stock.Contains(Ships[ship]); }
        // the DLL's extra_normalize: lowercase, [a-z0-9_().] only plus a leading '-' (a stock item taken away), duplicates and
        // impossible additions dropped, sorted by byte; then, of the primaries, one weapon of a name from the ships other than
        // the B-wing (the first in that order)
        public static string Normalize(int ship, string raw)
        {
            var items = new List<string>();
            // ASCII only, as the DLL does it: A-Z lowered by hand, and the DLL's separators (comma, space, tab, line breaks)
            foreach (var part in (raw ?? "").Split(new[] { ',', ' ', '\t', '\n', '\v', '\f', '\r' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var sb = new StringBuilder();
                foreach (char c0 in part)
                {
                    char c = c0 >= 'A' && c0 <= 'Z' ? (char)(c0 + 32) : c0;
                    if (sb.Length >= 47) break;
                    if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || c == '(' || c == ')' || c == '.' || (c == '-' && sb.Length == 0)) sb.Append(c);
                }
                string id = sb.ToString();
                if (id.Length == 0 || id == "-" || (id[0] != '-' && Impossible(ship, id)) || (id[0] == '-' && id.IndexOf('.') >= 0) || items.Contains(id)) continue;
                if (items.Count < 64) items.Add(id);
            }
            items.Sort(StringComparer.Ordinal);
            var kept = new List<string>();
            foreach (var id in items)
            {
                int dot = id.IndexOf('.');
                if (dot > 0 && !id.StartsWith("bwing.", StringComparison.Ordinal) &&
                    kept.Any(k => k.IndexOf('.') > 0 && !k.StartsWith("bwing.", StringComparison.Ordinal) && k.Substring(k.IndexOf('.') + 1) == id.Substring(dot + 1))) continue;
                kept.Add(id);
            }
            return string.Join(",", kept);
        }
        // the stock items of one kind (countermeasures or auxiliaries) a ship keeps; it must keep MinStock of them, so the
        // game can always fill its countermeasure slot and both aux slots
        public static int MinStock(bool countermeasure) { return countermeasure ? 1 : 2; }
        public static int StockLeft(int ship, string list, bool countermeasure)
        {
            return All.Count(it => !it.Primary && it.Countermeasure == countermeasure && IsStock(ship, it) && !Has(list, "-" + it.Id));
        }
        public static bool Has(string list, string id) { return !string.IsNullOrEmpty(list) && list.Split(',').Contains(id); }
        public static string Toggle(int ship, string list, string id, bool on)
        {
            var items = string.IsNullOrEmpty(list) ? new List<string>() : list.Split(',').ToList();
            items.Remove(id);
            int dot = id.IndexOf('.');
            if (on && dot > 0 && !id.StartsWith("bwing.", StringComparison.Ordinal))   // a primary replaces another ship's weapon of the same name
                items.RemoveAll(k => k.IndexOf('.') > 0 && !k.StartsWith("bwing.", StringComparison.Ordinal) && k.Substring(k.IndexOf('.') + 1) == id.Substring(dot + 1));
            if (on) items.Add(id);
            return Normalize(ship, string.Join(",", items));
        }
    }

    class Profile
    {
        public string Name;                 // "Default" is built in
        public bool NoPinball, NoMultidrift;
        public bool FixZavianCreep;         // in the fingerprint only when on, so profiles without it keep theirs
        public int PlayerCapHull = 100;     // [rules] player_capital_hull_damage: percent of players' (and bots') damage to capital hulls, 0..100
        public bool PlayerCapShields = true;   // [rules] player_capital_shields: players' (and bots') hits damage capital shields
        // [extra_items] <ship>=<item>,<item>: countermeasures and auxiliaries from other ships this ship's hangar also offers,
        // one normalized list per ship in ExtraItems.Ships order ("" = none); normalized as the DLL's extra_normalize does
        public string[] ExtraItems = new string[SwsSettings.ExtraItems.Ships.Length];
        // [creep] <faction>_pack<1-3>: each creep pack's ship, an index into CreepShips; 0 = the stock ship (the DLL's creep_scan)
        public static readonly string[][] CreepShips = { new[] { "xwing", "ywing", "awing", "uwing" }, new[] { "tiefighter", "tiebomber", "tieinterceptor", "tiereaper" } };
        // Creep hull and shields by ship type (the DLL's kCreepDurability): profile values on the configs that ship's creep
        // use. Stock X-wing and TIE fighter packs fly their creep configs (*_ai); a changed pack flies the single-player AI
        // configs (*_ai_sp), which the DLL gives the stock creep's share of the player ship's unless the profile sets them.
        // Index matches CreepShips; shield key null = the ship has no shields. Defaults as the game or the DLL sets them.
        public static readonly string[][] CreepHullKeys = {
            new[] { "starshiphealthdamagedata_xwing_ai.maxhullhealth", "starshiphealthdamagedata_ywing_ai_sp.maxhullhealth",
                    "starshiphealthdamagedata_awing_ai_sp.maxhullhealth", "starshiphealthdamagedata_uwing_ai_sp.maxhullhealth" },
            new[] { "starshiphealthdamagedata_tiefighter_ai.maxhullhealth", "starshiphealthdamagedata_tiebomber_ai_sp.maxhullhealth",
                    "starshiphealthdamagedata_tieinterceptor_ai_sp.maxhullhealth", "starshiphealthdamagedata_tiereaper_ai_sp.maxhullhealth" } };
        public static readonly string[][] CreepShieldKeys = {
            new[] { "starshipshielddata_xwing_ai.maxshieldhealth", "starshipshielddata_ywing_ai_sp.maxshieldhealth",
                    "starshipshielddata_awing_ai_sp.maxshieldhealth", "starshipshielddata_uwing_ai_sp.maxshieldhealth" },
            new string[] { null, null, null, "starshipshielddata_tiereaper_ai_sp.maxshieldhealth" } };
        public static readonly double[][] CreepHullDefaults = { new double[] { 300, 300, 125, 250 }, new double[] { 500, 710, 250, 323 } };
        public static readonly double[][] CreepShieldDefaults = { new double[] { 400, 600, 250, 500 }, new double[] { 0, 0, 0, 500 } };
        public static readonly string[] CreepFaction = { "rebel", "imperial" };
        public readonly int[,] Creep = new int[2, 3];
        // [creep] aggressive: creep engage like the vs-AI bots, with targets by phase; missiles: creep fire missiles and
        // torpedoes (the DLL's creep_ai_partition and creep_behaviour_scan); each in the fingerprint only when on
        public bool CreepAggressive, CreepMissiles, CreepTorpedoes, CreepWingmen, CreepBotHandling;
        public int CreepRadius = 2000;   // [creep] radius, metres, 500..3000 as the DLL clamps it
        public int CreepTorpMinLock = 500;   // [creep] torpedo_lock_min, metres, 0..1000 as the DLL clamps it (500 = stock)
        public int CreepCapDamage = 30;   // [creep] capital_damage, percent of creep hits' damage to capital ships, 0..100 as the DLL clamps it (30 by default; 0 = stock, none)
        public bool CreepBomberCapOnly;   // [creep] bomber_capital_only: bombers attack capital ships only (else capital ships first)
        public readonly SortedDictionary<string, double> Values = new SortedDictionary<string, double>(StringComparer.Ordinal);
        public bool BuiltIn { get { return Name == "Default"; } }

        public static bool NameOk(string n)
        {
            if (string.IsNullOrEmpty(n) || n.Contains("..") || n.Length > 60) return false;
            return n.All(c => char.IsLetterOrDigit(c) || c == ' ' || c == '_' || c == '-' || c == '.');
        }
        public static string PathOf(string dir, string name) { return Path.Combine(dir, "profiles", name + ".ini"); }

        // the DLL's load_profile, for one profile file
        public static Profile Load(string dir, string name)
        {
            var p = new Profile { Name = name };
            if (name == "Default") return p;
            string file = PathOf(dir, name);
            if (!File.Exists(file)) return p;
            p.NoPinball = Ini.GetInt(file, "rules", "no_zero_throttle_pinball", 0) != 0;
            p.NoMultidrift = Ini.GetInt(file, "rules", "no_multidrift", 0) != 0;
            p.FixZavianCreep = Ini.GetInt(file, "rules", "fix_zavian_creep_pack", 0) != 0;
            p.PlayerCapHull = Math.Max(0, Math.Min(100, Ini.GetInt(file, "rules", "player_capital_hull_damage", 100)));
            p.PlayerCapShields = Ini.GetInt(file, "rules", "player_capital_shields", 1) != 0;
            for (int s = 0; s < SwsSettings.ExtraItems.Ships.Length; s++) p.ExtraItems[s] = SwsSettings.ExtraItems.Normalize(s, Ini.Get(file, "extra_items", SwsSettings.ExtraItems.Ships[s], ""));
            for (int f = 0; f < 2; f++)
                for (int k = 0; k < 3; k++)
                {
                    string v = new string(Ini.Get(file, "creep", CreepFaction[f] + "_pack" + (k + 1), "").Where(ch => !char.IsWhiteSpace(ch) && ch != '-' && ch != '_').ToArray()).ToLowerInvariant();
                    int t = Array.IndexOf(CreepShips[f], v);
                    if (t > 0) p.Creep[f, k] = t;
                }
            p.CreepAggressive = Ini.GetInt(file, "creep", "aggressive", 0) != 0;
            p.CreepMissiles = Ini.GetInt(file, "creep", "missiles", 0) != 0;
            p.CreepTorpedoes = Ini.GetInt(file, "creep", "torpedoes", 0) != 0;
            p.CreepWingmen = Ini.GetInt(file, "creep", "wingmen", 0) != 0;
            p.CreepBotHandling = Ini.GetInt(file, "creep", "bot_handling", 0) != 0;
            p.CreepRadius = Math.Max(500, Math.Min(3000, Ini.GetInt(file, "creep", "radius", 2000)));
            p.CreepCapDamage = Math.Max(0, Math.Min(100, Ini.GetInt(file, "creep", "capital_damage", 30)));
            p.CreepTorpMinLock = Math.Max(0, Math.Min(1000, Ini.GetInt(file, "creep", "torpedo_lock_min", 500)));
            p.CreepBomberCapOnly = Ini.GetInt(file, "creep", "bomber_capital_only", 0) != 0;
            foreach (var e in Ini.Section(file, "values"))
            {
                int eq = e.IndexOf('=');
                if (eq < 0 || e[0] == ';' || e[0] == '#') continue;
                string key = new string(e.Substring(0, eq).Where(c => !char.IsWhiteSpace(c)).ToArray()).ToLowerInvariant();
                if (key.Length > 127) key = key.Substring(0, 127);
                double v;
                if (key.Length == 0 || !Num.TryParse(e.Substring(eq + 1), out v)) continue;
                p.Values[key] = v;
            }
            return p;
        }
        public void Save(string dir)
        {
            if (BuiltIn) return;
            Directory.CreateDirectory(Path.Combine(dir, "profiles"));
            var sb = new StringBuilder();
            sb.Append("; Profile '" + Name + "', saved by the settings app (sws_settings.exe). Hand edits are fine too.\r\n");
            sb.Append("[rules]\r\n");
            sb.Append("no_zero_throttle_pinball=" + (NoPinball ? 1 : 0) + "\r\n");
            sb.Append("no_multidrift=" + (NoMultidrift ? 1 : 0) + "\r\n");
            sb.Append("fix_zavian_creep_pack=" + (FixZavianCreep ? 1 : 0) + "\r\n");
            if (PlayerCapHull != 100) sb.Append("player_capital_hull_damage=" + PlayerCapHull + "\r\n");
            if (!PlayerCapShields) sb.Append("player_capital_shields=0\r\n");
            if (ExtraItems.Any(x => !string.IsNullOrEmpty(x)))
            {
                sb.Append("\r\n[extra_items]\r\n");
                for (int s = 0; s < ExtraItems.Length; s++) if (!string.IsNullOrEmpty(ExtraItems[s])) sb.Append(SwsSettings.ExtraItems.Ships[s] + "=" + ExtraItems[s] + "\r\n");
            }
            sb.Append("\r\n[creep]\r\n");
            for (int f = 0; f < 2; f++)
                for (int k = 0; k < 3; k++)
                    sb.Append(CreepFaction[f] + "_pack" + (k + 1) + "=" + CreepShips[f][Creep[f, k]] + "\r\n");
            sb.Append("aggressive=" + (CreepAggressive ? 1 : 0) + "\r\nmissiles=" + (CreepMissiles ? 1 : 0) + "\r\ntorpedoes=" + (CreepTorpedoes ? 1 : 0) + "\r\nwingmen=" + (CreepWingmen ? 1 : 0) + "\r\nbot_handling=" + (CreepBotHandling ? 1 : 0) + "\r\n");
            if (CreepRadius != 2000) sb.Append("radius=" + CreepRadius + "\r\n");
            if (CreepCapDamage != 30) sb.Append("capital_damage=" + CreepCapDamage + "\r\n");
            if (CreepTorpMinLock != 500) sb.Append("torpedo_lock_min=" + CreepTorpMinLock + "\r\n");
            if (CreepBomberCapOnly) sb.Append("bomber_capital_only=1\r\n");
            sb.Append("\r\n[values]\r\n");
            foreach (var kv in Values) sb.Append(kv.Key + "=" + Num.G9(kv.Value) + "\r\n");
            File.WriteAllText(PathOf(dir, Name), sb.ToString(), new UTF8Encoding(false));
        }
        public static List<string> List(string dir)
        {
            var names = new List<string> { "Default" };
            string pd = Path.Combine(dir, "profiles");
            if (Directory.Exists(pd))
                names.AddRange(Directory.GetFiles(pd, "*.ini").Select(Path.GetFileNameWithoutExtension)
                    .Where(n => NameOk(n) && !string.Equals(n, "Default", StringComparison.OrdinalIgnoreCase)).OrderBy(n => n, StringComparer.OrdinalIgnoreCase));
            return names;
        }
    }

    // what the game will actually use: values clamped to their limits; locked and unknown fields dropped
    class Effective
    {
        public readonly SortedDictionary<string, double> Values = new SortedDictionary<string, double>(StringComparer.Ordinal);
        public readonly List<string> Notes = new List<string>();
        public uint Fingerprint;

        public static Effective Of(Profile p, Limits limits)
        {
            var e = new Effective();
            foreach (var kv in p.Values)
            {
                int dot = kv.Key.IndexOf('.');
                string asset = dot > 0 ? kv.Key.Substring(0, Math.Min(dot, 95)) : "";
                if (limits.Loaded)
                {
                    Limit l = dot > 0 ? limits.Find(asset, kv.Key.Substring(dot + 1)) : null;
                    if (l == null) { e.Notes.Add(kv.Key + ": no limit (unknown field); not applied"); continue; }
                    if (l.Locked) { e.Notes.Add(kv.Key + ": locked; not applied"); continue; }
                    double c = Limits.Clamp(l, kv.Value);
                    if (c != kv.Value) e.Notes.Add(kv.Key + " = " + Num.Show(kv.Value) + " is outside " + Num.Show(l.Lo) + ".." + Num.Show(l.Hi) + "; the game uses " + Num.Show(c));
                    e.Values[kv.Key] = c;
                }
                else e.Values[kv.Key] = kv.Value;
            }
            e.Fingerprint = Hash(p.NoPinball, p.NoMultidrift, p.FixZavianCreep, e.Values, p.Creep, p.CreepAggressive, p.CreepMissiles, p.CreepRadius, p.CreepTorpedoes, p.CreepBotHandling, p.CreepWingmen, p.CreepCapDamage, p.CreepTorpMinLock, p.CreepBomberCapOnly, p.PlayerCapHull, p.PlayerCapShields, p.ExtraItems);
            return e;
        }
        // the DLL's profile_fingerprint: FNV-1a over the rules and the sorted values; 0 = the stock protocol
        static uint Fnv(uint h, string t) { foreach (byte b in Encoding.ASCII.GetBytes(t)) { h ^= b; h *= 16777619u; } return h; }
        public static uint Hash(bool pinball, bool multidrift, bool zavianCreep, SortedDictionary<string, double> values, int[,] creep = null,
                                bool creepAggressive = false, bool creepMissiles = false, int creepRadius = 2000, bool creepTorpedoes = false, bool creepBotHandling = false, bool creepWingmen = false, int creepCapDamage = 30, int creepTorpMinLock = 500, bool creepBomberCapOnly = false,
                                int playerCapHull = 100, bool playerCapShields = true, string[] extraItems = null)
        {
            bool anyExtra = extraItems != null && extraItems.Any(x => !string.IsNullOrEmpty(x));
            bool anyCreep = creepAggressive || creepMissiles || creepTorpedoes || creepWingmen || creepBotHandling;
            if (creep != null) foreach (int t in creep) if (t != 0) anyCreep = true;
            if (!pinball && !multidrift && !zavianCreep && playerCapHull == 100 && playerCapShields && !anyExtra && values.Count == 0 && !anyCreep) return 0;
            uint h = 2166136261u;
            h = Fnv(h, "pinball=" + (pinball ? 1 : 0) + ";multidrift=" + (multidrift ? 1 : 0) + ";");
            if (zavianCreep) h = Fnv(h, "zaviancreep=1;");
            if (playerCapHull != 100) h = Fnv(h, "players.capital_hull_damage=" + playerCapHull + ";");
            if (!playerCapShields) h = Fnv(h, "players.capital_shields=0;");
            for (int s = 0; anyExtra && s < extraItems.Length; s++)
                if (!string.IsNullOrEmpty(extraItems[s])) h = Fnv(h, "items." + ExtraItems.Ships[s] + "=" + extraItems[s] + ";");
            for (int f = 0; f < 2 && creep != null; f++)   // creep packs: only the ones changed from the stock ship
                for (int k = 0; k < 3; k++)
                    if (creep[f, k] != 0) h = Fnv(h, "creep." + Profile.CreepFaction[f] + "_pack" + (k + 1) + "=" + Profile.CreepShips[f][creep[f, k]] + ";");
            if (creepAggressive) h = Fnv(h, "creep.aggressive=1;");
            if (creepAggressive && creepRadius != 2000) h = Fnv(h, "creep.radius=" + creepRadius + ";");
            if (creepAggressive && creepCapDamage != 30) h = Fnv(h, "creep.capital_damage=" + creepCapDamage + ";");
            if (creepAggressive && creepBomberCapOnly) h = Fnv(h, "creep.bomber_capital_only=1;");
            if (creepMissiles) h = Fnv(h, "creep.missiles=1;");
            if (creepTorpedoes) h = Fnv(h, "creep.torpedo_runs=1;");
            if (creepTorpedoes && creepTorpMinLock != 500) h = Fnv(h, "creep.torpedo_lock_min=" + creepTorpMinLock + ";");
            if (creepWingmen) h = Fnv(h, "creep.wingmen=1;");
            if (creepBotHandling) h = Fnv(h, "creep.bothandling=1;");
            foreach (var kv in values) h = Fnv(h, kv.Key + "=" + Num.G9(kv.Value) + ";");
            return h == 0 ? 1 : h;
        }
        public static string Show(uint fp) { return fp == 0 ? "00000000 (stock)" : fp.ToString("x8"); }
    }

    // the ships and systems the values are grouped by
    static class Catalog
    {
        public static readonly string[] Ships = { "xwing", "ywing", "awing", "uwing", "bwing", "tiefighter", "tiebomber",
            "tieinterceptor", "tiereaper", "tiedefender" };
        static readonly Dictionary<string, string> ShipNames = new Dictionary<string, string> {
            { "xwing", "X-wing" }, { "ywing", "Y-wing" }, { "awing", "A-wing" }, { "uwing", "U-wing" }, { "bwing", "B-wing" },
            { "tiefighter", "TIE Fighter" }, { "tiebomber", "TIE Bomber" }, { "tieinterceptor", "TIE Interceptor" },
            { "tiereaper", "TIE Reaper" }, { "tiedefender", "TIE Defender" } };
        // capital ships, by the name part their configs use (Fleet Battles: MC75, CR90 corvettes and Nebulon-B frigates;
        // Star Destroyer, Raider corvettes and Arquitens light cruisers; the rest appear in other modes)
        public static readonly string[] CapitalShips = { "stardestroyer", "mc75", "corvette", "frigate", "raider",
            "lightcruiser", "starhawk", "quasar", "gozanti", "gr75", "igv55", "zeta", "bff" };
        static readonly Dictionary<string, string> CapitalNames = new Dictionary<string, string> {
            { "stardestroyer", "Star Destroyer" }, { "mc75", "MC75" }, { "corvette", "Corvette (CR90)" },
            { "frigate", "Frigate (Nebulon-B)" }, { "raider", "Raider" }, { "lightcruiser", "Light cruiser (Arquitens)" },
            { "starhawk", "Starhawk" }, { "quasar", "Quasar Fire" }, { "gozanti", "Gozanti" }, { "gr75", "GR-75" },
            { "igv55", "IGV-55" }, { "zeta", "Zeta" }, { "bff", "BFF" } };
        public const string Turrets = "~turrets", Shared = "~shared", Match = "~match";
        public static readonly string[] Groups = new[] { Match }.Concat(Ships).Concat(CapitalShips).Concat(new[] { Turrets, Shared }).ToArray();
        public static string ShipName(string s)
        {
            string n;
            if (s != null && (ShipNames.TryGetValue(s, out n) || CapitalNames.TryGetValue(s, out n))) return n;
            return s == Turrets ? "Turrets (shared)" : s == Match ? "Match rules" : "Shared";
        }
        public static string CapitalName(string s) { string n; return CapitalNames.TryGetValue(s, out n) ? n : null; }

        static string[] Parts(string asset) { return asset.Split('_'); }
        public static string ShipOf(string asset)
        {
            if (asset.StartsWith("incomschematicattributesconfig", StringComparison.Ordinal)) return Match;
            var parts = Parts(asset);
            foreach (var s in Ships) if (parts.Contains(s)) return s;
            foreach (var s in Ships) if (parts.Any(p => p == s + "ai")) return s;
            foreach (var s in CapitalShips) if (parts.Any(p => p.StartsWith(s, StringComparison.Ordinal))) return s;   // frigatemedium
            if (parts.Any(p => p.StartsWith("turret", StringComparison.Ordinal))) return Turrets;
            return null;
        }
        // AI, bot and single-player variants
        public static bool IsVariant(string asset)
        {
            var parts = Parts(asset);
            return parts.Any(p => p == "ai" || p == "bot" || p == "pvb" || p == "sp" || p == "instalock" || Ships.Any(s => p == s + "ai"));
        }
        public static string SystemOf(string asset, Limits limits)
        {
            if (asset.StartsWith("starshipmovementconfig")) return "Movement";
            if (asset.StartsWith("starshippowermanagement")) return "Power";
            if (asset.StartsWith("starshipshielddata")) return "Shields";
            if (asset.StartsWith("starshiphealthdamagedata")) return "Hull";
            if (asset.StartsWith("starshipweaponconfig") && Parts(asset).Contains("turret")) return "Turret weapons";
            if (asset.StartsWith("starshipweaponconfig")) return limits.Primary.Contains(asset) ? "Primary weapons" : "Aux and countermeasures";
            if (asset.StartsWith("bulletconfig")) return "Laser projectiles";
            if (asset.StartsWith("missileconfig") || asset.StartsWith("explosionconfig")) return "Missiles and explosions";
            if (asset.StartsWith("enginecustom")) return "Engine components";
            if (asset.StartsWith("hullcustom")) return "Hull components";
            if (asset.StartsWith("shieldcustom")) return "Shield components";
            if (asset.StartsWith("capitalshiphealthsettings")) return "Hull";
            if (asset.StartsWith("shieldhealthsettings")) return "Shields";
            if (asset.StartsWith("damagesectionsettings")) return "Damage sections";
            if (asset.StartsWith("capitalshipsubsystemsettings") || asset.StartsWith("capitalshipweaponsubsystemsettings")
                || asset.StartsWith("capitalshipresupplysubsystemsettings")) return "Subsystems";
            if (asset.StartsWith("capitalshipweakpointssettings")) return "Weak points";
            if (asset.StartsWith("turret")) return "Turrets";
            if (asset.StartsWith("capitalshipenginewashdamageareasettings")) return "Engine wash";
            if (asset.StartsWith("damageovertimesettings")) return "Damage over time";
            if (asset == "materialgrid") return "Damage to capital ships";
            if (asset.StartsWith("shipscale_")) return "Size";
            if (asset == "incomschematicattributesconfig_fleetbattle") return "Fleet Battles";
            if (asset == "incomschematicattributesconfig_dogfight") return "Dogfight";
            return "Other";
        }
        public static readonly string[] SystemOrder = { "Fleet Battles", "Dogfight", "Size", "Movement", "Power", "Shields", "Hull", "Primary weapons",
            "Aux and countermeasures", "Turret weapons", "Laser projectiles", "Missiles and explosions", "Engine components",
            "Hull components", "Shield components", "Damage sections", "Subsystems", "Weak points", "Turrets", "Engine wash",
            "Damage over time", "Damage to capital ships", "Other" };
    }

    // server.ini beside the launcher (mod/release/server.ini): the active profile and host/join settings
    class ServerConfig
    {
        public readonly string File;
        public ServerConfig(string dir) { File = Path.Combine(dir, "server.ini"); }
        public bool Exists { get { return System.IO.File.Exists(File); } }
        public string Profile { get { return Ini.Get(File, "server", "profile", "").Trim(); } set { Ini.Set(File, "server", "profile", value); } }
        public string Join { get { return Ini.Get(File, "server", "join", "").Trim(); } set { Ini.Set(File, "server", "join", value); } }
        public string MatchMode { get { return Ini.Get(File, "server", "match_mode", "").Trim(); } set { Ini.Set(File, "server", "match_mode", value); } }
        public int Listen { get { return Ini.GetInt(File, "server", "listen", 0); } }
        // record=1: the DLL writes the flight record and runs the observation sampler (testing only)
        public bool Record { get { return Ini.GetInt(File, "server", "record", 0) != 0; } set { Ini.Set(File, "server", "record", value ? "1" : "0"); } }
        // the game goes straight into the match's lobby once the main menu is ready, unless autostart=0 (set by hand; the app
        // has no switch for it); autostart_map: the host's map
        public bool Autostart { get { return Ini.GetInt(File, "server", "autostart", 1) != 0; } }
        public string AutostartMap { get { return Ini.Get(File, "server", "autostart_map", "random").Trim(); } set { Ini.Set(File, "server", "autostart_map", value); } }
    }

    // The game closed right after the mod started the EA app's copy, and the EA app's log shows why: it found no
    // entitlement for the offer id ("licence") the launcher named. Seen 2026-12-06 with a copy bought in the Epic Games
    // Store, which the account holds under another offer than the one the launcher named then; the game shows no
    // window and no message when this happens. It is what a changed account looks like too. The launcher passes a
    // refused offer over on the next start (mod/ea_offer.h); this is the word to the player in between.
    // The app asks the launcher after the game has gone (sws_launch.exe --show-ea-offer --content <id>, which starts
    // nothing) and reads its "ea-offer:" line.
    static class EaRefusal
    {
        public const string Title = "The game closed right after starting";
        public const int Height = 330;
        public const double WithinSeconds = 120;   // a game that ran longer than this didn't fail to start

        // from the launcher's output for the start: "EA app copy: content <id>, offer <offer> (<why>), ..."
        public static bool Named(string launchOutput, out string offer, out string content)
        {
            var m = Regex.Match(launchOutput ?? "", @"EA app copy: content (\d+), offer ([A-Za-z0-9.:_-]+) \(");
            offer = m.Success ? m.Groups[2].Value : null; content = m.Success ? m.Groups[1].Value : null;
            return m.Success;
        }
        // The popup's text, or null where the EA app didn't refuse the offer this start named. `report` is the
        // launcher's --show-ea-offer output afterwards; `startedUtc` when the start was asked for.
        public static string Message(string named, string report, DateTime startedUtc)
        {
            var line = (report ?? "").Replace("\r", "").Split('\n').FirstOrDefault(x => x.StartsWith("ea-offer:"));
            if (line == null || string.IsNullOrEmpty(named)) return null;
            var f = Regex.Matches(line, @"(\w+)=(\S+)").Cast<Match>().ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value);
            string refused, chosen, why, when;
            if (!f.TryGetValue("refused", out refused) || refused != named) return null;
            f.TryGetValue("chosen", out chosen); f.TryGetValue("why", out why); f.TryGetValue("refused_when", out when);
            // a refusal from before this start is an old one (launch.ini can keep naming a refused offer): not this start's.
            // One whose time can't be read isn't known to be this start's either, so it gets no popup.
            DateTime at;
            if (!DateTime.TryParse(when, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out at) ||
                at < startedUtc.AddSeconds(-5)) return null;
            string normal = "start the game once the normal way (from the EA app, or from the Epic Games launcher if you bought it there), quit it, ";
            string s = "The EA app told the game that this account doesn't hold Squadrons under the licence the mod named (" + named + "), so the game closed.\n\n" +
                       "That happens when the EA app is signed in to a different account than the last time the game ran, or when the game is now " +
                       "owned another way: an EA Play subscription that ended, or a copy bought in the Epic Games Store.\n\n";
            if (why == "1")
                s += "launch.ini beside this app names that licence (its ea_offer line). Delete that line, then press Launch again.\n\nIf it closes again, " + normal + "and press Launch again.";
            else if (!string.IsNullOrEmpty(chosen) && chosen != named)
                s += "Press Launch again: the mod will name another licence this time (" + chosen + ").\n\nIf it closes again, " + normal + "and press Launch again.";
            else
                s += "To fix it, " + normal + "then press Launch again.";
            return s + " sws_check.exe's report shows what the EA app answered.";
        }
    }
}
