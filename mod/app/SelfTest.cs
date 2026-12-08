// Prints what the settings app computes for profiles: the effective values, notes and fingerprint, for comparing with
// the fingerprint the DLL logs ("profile: '<name>': ... fingerprint xxxxxxxx"). Built from Core.cs alone.
// Usage: sws_settings_test.exe <folder with server.ini, profiles\, limits.ini> <profile> [<profile> ...]
using System;
using System.Collections.Generic;
using System.Linq;

namespace SwsSettings
{
    static class SelfTest
    {
        static int Main(string[] args)
        {
            if (args.Length < 2) { Console.WriteLine("usage: sws_settings_test <dir> <profile> [<profile> ...] | <dir> --words | <dir> --configs | <dir> --tips"); return 2; }
            if (args[1] == "--closed")   // <dir> --closed <the start's launcher output> <the launcher's offer report after> <started, UTC>
            {
                if (args.Length < 5) { Console.WriteLine("usage: sws_settings_test <dir> --closed <launch output file> <offer report file> <started UTC, e.g. 2026-01-11T10:04:50Z>"); return 2; }
                string offer, content;
                if (!EaRefusal.Named(System.IO.File.ReadAllText(args[2]), out offer, out content)) { Console.WriteLine("(no popup: the start names no EA offer)"); return 0; }
                var started = DateTime.Parse(args[4], System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal);
                string msg = EaRefusal.Message(offer, System.IO.File.ReadAllText(args[3]), started);
                Console.WriteLine("named " + offer + ", content " + content);
                Console.WriteLine(msg == null ? "(no popup)" : EaRefusal.Title + "\n" + msg);
                return 0;
            }
            if (args[1] == "--words")   // every field in defaults.ini with its readable name, for review
            {
                var d = Defaults.Load(args[0]);
                foreach (var f in d.Assets.SelectMany(a => a.Value.Keys).Distinct().OrderBy(x => x, StringComparer.Ordinal))
                    Console.WriteLine(f + "\t" + Words.Pretty(f));
                return 0;
            }
            if (args[1] == "--tips")   // every field the app shows (one with a limit), its tip key, display name and tip; exit 1 if any lacks a tip
            {
                var d = Defaults.Load(args[0]); var lim = Limits.Load(args[0]);
                var shown = new SortedDictionary<string, string>(StringComparer.Ordinal);
                foreach (var a in d.Assets)
                    foreach (var f in a.Value.Keys)
                        if (lim.Find(a.Key, f) != null) { string k = Tips.KeyOf(a.Key, f); if (k != null && !shown.ContainsKey(k)) shown[k] = a.Key + "\t" + f; }
                int missing = 0;
                foreach (var kv in shown)
                {
                    string[] af = kv.Value.Split('\t'); string tip = Tips.Text(af[0], af[1]);
                    if (tip == null) missing++;
                    Console.WriteLine(kv.Key + "\t" + Tips.Display(af[0], af[1]) + "\t" + (tip == null ? "(NO TIP)" : tip.Replace("\n", " ")));
                }
                Console.WriteLine(shown.Count + " values shown, " + missing + " without a tip");
                return missing == 0 ? 0 : 1;
            }
            if (args[1] == "--groups")   // every config's ship and group in the tree; exit 1 if a group isn't one the tree shows
            {
                var d = Defaults.Load(args[0]); var lim = Limits.Load(args[0]); int lost = 0;
                foreach (var a in d.Assets.Keys)
                {
                    string sys = Catalog.SystemOf(a, lim); bool shown = Catalog.SystemOrder.Contains(sys);
                    if (!shown) lost++;
                    Console.WriteLine(a + "\t" + Catalog.ShipName(Catalog.ShipOf(a) ?? Catalog.Shared) + "\t" + sys + (shown ? "" : "\t(NO GROUP: the tree would hide it)")
                        + (Catalog.IsBlueprintDefault(a) ? "\t(a blueprint's default weapon: listed with the AI and single-player configs)" : ""));
                }
                Console.WriteLine(d.Assets.Count + " configs, " + lost + " in a group the tree doesn't show");
                return lost == 0 ? 0 : 1;
            }
            if (args[1] == "--configs")   // every config's short and full readable name, for review
            {
                var d = Defaults.Load(args[0]);
                foreach (var a in d.Assets.Keys)
                    Console.WriteLine(a + "\t" + Words.Config(a, true, d.NameOf(a)) + "\t" + Words.Config(a, false, d.NameOf(a)) + "\t" + (d.NameOf(a) ?? "(no name)"));
                return 0;
            }
            var limits = Limits.Load(args[0]);
            Console.WriteLine("limits: " + (limits.Loaded ? limits.ByKey.Count + " fields, " + limits.Primary.Count + " primary weapon configs" : "none"));
            for (int i = 1; i < args.Length; i++)
            {
                var p = Profile.Load(args[0], args[i]);
                var live = LiveBalance.Load(args[0]);
                var e = Effective.Of(p, limits, live);
                Console.WriteLine(args[i] + ": rules pinball=" + (p.NoPinball ? 1 : 0) + " multidrift=" + (p.NoMultidrift ? 1 : 0) + ", " +
                                  p.Values.Count + " value(s), " + e.LiveCount + " live-balance value(s), " + e.Values.Count + " applied, fingerprint " + Effective.Show(e.Fingerprint));
                foreach (var n in e.Notes) Console.WriteLine("   " + n);
            }
            return 0;
        }
    }
}
