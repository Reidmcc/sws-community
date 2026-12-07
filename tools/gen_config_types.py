"""Generate mod/config_types.h: the type table the runtime value engine (issues #3, #6) walks.

From notes/sws_runtime_types.json (the game's runtime type info, decoded from the exe by our own tools) and the exe
copy in work/ (each class's runtime ClassInfo: the one .rdata object whose first qword is the type description).

The engine walks each root config's object graph and gives every number a dotted key, for example
  starshipweaponconfig_las_reb_xwing.weaponfiring.laserregenpips[3].costpershot
It follows only the ship's own sub-objects: classes in FOLLOW (and their subclasses), attribute objects, inline
value types, and lists of the classes in ARR_SUB. Plain Int32 fields are identifiers or selectors and are left out. Shared things (sounds, blueprints, curve assets, UI) are left out. Fields of the config base classes (the
attribute registration lists, identifiers) are not exposed; the engine keeps the lists in step itself.

Field kinds (must match sws_probe.cpp):
  0 F32  1 I32  2 VEC3 (inline x,y,z)  3 ATTR_F  4 ATTR_I  5 ATTR_V3 (pointer to an IncomAttribute*, Value at +32)
  6 SUB (pointer to an object; the engine resolves its actual class)  7 INLINE (value type)  8 ARR_F32
  9 ARR_INLINE (array of value types)  11 BOOL (a byte)  12 ATTR_B (pointer to an IncomAttributeBool, Value byte at +32)
  10 ARR_MOD (array of pointers to attribute modifiers: a component's AttributeModifier list; each modifier is a leaf
  named by its attribute, Value at +0x30; a Vec3 modifier is three leaves .x .y .z)
  16 ARR_MOD_NAMED (the same list anywhere else: a weapon's, a modifier set's. The key keeps the field's own name,
  "weapon.attributemodifier.axisturnratesfactor"; the components' keys are older and stay as they were)
  14 ARR_SUB (array of pointers to objects of one class, each walked as "[i]")
  15 ARR_SUB_UNNAMED (the same for a class that can also be an asset of its own: an entry with an asset name is that
  asset's own config, with its own section, and is passed over here)

Usage: .venv/Scripts/python.exe -I tools/gen_config_types.py
"""
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from pemap import PE  # noqa: E402

PROJECT = os.path.dirname(HERE)
TYPES = os.path.join(PROJECT, "notes", "sws_runtime_types.json")
EXE = os.path.join(PROJECT, "work", "starwarssquadrons.exe")
OUT = os.path.join(PROJECT, "mod", "config_types.h")

ROOTS = ["StarshipMovementConfig", "StarshipShieldData", "StarshipHealthDamageData", "IncomBulletConfig",
         "StarshipWeaponConfig", "StarshipPowerManagement", "IncomMissileConfig", "IncomExplosionData",
         "StarshipEngineCustomConfig", "StarshipHullCustomConfig", "StarshipShieldCustomConfig",
         # capital ships: health, damage sections, subsystems, weak points, shields, engine wash, damage over time
         "CapitalShipHealthSettings", "DamageSectionSettings", "CapitalShipSubsystemSettings",
         "CapitalShipWeakPointsSettings", "CapitalShipWeaponSubsystemSettings", "CapitalShipEngineWashDamageAreaSettings",
         "DamageOverTimeSettings", "ShieldHealthSettings", "CapitalShipResupplySubsystemSettings",
         # turrets: health, aiming, targeting computers, fire patterns. The last two are plain policy assets with no
         # attribute registration lists; their fields are plain floats, which the engine writes without list sync.
         "TurretHealthSettings", "TurretAimingSettings", "TurretTargetComputerSettings", "TurretFirePatternSettings",
         # match rules (Fleet Battles' morale per kill, phase sizes, timers; Dogfight's): values only in registration lists
         "IncomSchematicAttributesConfig",
         # the other half of a weapon (2026-12-07): modifier sets and affector inputs that are assets of their own. A
         # weapon's own (inline) ones are walked under the weapon; these are shared, so each is its own section.
         "StarshipAttributeModifiersConfig", "ApplyAffectorInput"]
# Configs whose values live only in their registration lists (keyed by attribute id, no typed fields): one kind-13 field
# per list (type: 0 float, 1 int, 2 bool), each entry named by mod/schematic_attrs.h (local/tools/gen_schematic_attrs.py)
REGLISTS = {"IncomSchematicAttributesConfig": [("~bool", 0x38, 2), ("~float", 0x40, 0), ("~int", 0x48, 1)]}
# The component configs' parent (StarshipCustomConfig, which holds the AttributeModifier list) is missing from the
# decoded type records; the runtime types give all three the same 120-byte StarshipCustomConfig layout.
SUPER_FIX = {"StarshipEngineCustomConfig": "StarshipCustomConfig", "StarshipHullCustomConfig": "StarshipCustomConfig",
             "StarshipShieldCustomConfig": "StarshipCustomConfig",
             # the sensor scramblers' weapon data: its record has no parent and no fields, and the same 208 bytes as
             # ActivationWeaponData, whose affector lists the game data shows it using
             "ScramblerWeaponData": "ActivationWeaponData"}
# sub-object classes followed (with subclasses). StarshipWeaponData (2026-12-07) is a weapon config's other half, Weapon:
# what applies while it fires (attribute modifiers: the chain guns' and beams' turn-rate penalty), its projectiles, and
# the beam, activation, charge, self-heal and other specialised data.
FOLLOW = ["StarshipWeaponFiringData", "StarshipPowerData", "StarshipWeaponData", "DebuffWeaponEffect"]
# lists of pointers to objects of one class: kind 14, or 15 where the class can also be an asset of its own
ARR_SUB = {"StarshipBeamParameters": 14, "ApplyAffectorInput": 15}
# value types left out whole: where an effect is drawn (offset and rotation of a muzzle or activation effect)
SKIP_TYPES = {"StarshipWeaponEffectData"}
# the modifier classes the engine reads a value from (Float and Int hold a float at +0x30; Vec3 three). Their ClassInfos
# go in the table so the engine can tell them apart; Bool and Vec4 modifiers are not exposed.
MODIFIER_CLASSES = ["IncomAttributeModifierFloat", "IncomAttributeModifierVec3", "IncomAttributeModifierInt"]
STOP_SUPERS = {"DataContainer", "GameDataContainer", "StarshipBaseConfig", "BaseConfig", "DataContainerPolicyAsset", "Asset"}
ATTR = {"IncomAttributeFloat": 3, "IncomAttributeInt": 4, "IncomAttributeVec3": 5}
# Yes/no fields are opt-in, by the class that declares them: many are technical (barrel transforms, feedback, input),
# so each one is chosen (Pseudo, 2026-10-22: passive damage's two switches first).
BOOL_ALLOW = {
    "DamageOverTimeSettings": {"DamageStarshipTargetsInOrderAttribute", "SplitDamageBetweenStarshipsAttribute"},
    # Pseudo, 2026-10-22: the missile, lock, explosion, capital-ship and weapon switches, and the turret ones
    "IncomMissileConfig": {"PassThroughCapitalShipShields", "CanBeEvaded", "LoseTargetAfterNearMiss"},
    "TargetLockWeaponFiringData": {"CanDumbFire", "IsAffectedByCountermeasures", "CanLockOnEnemies", "CanLockOnFriendlies",
                                   "CanLockOnNeutrals", "StartLockAutomatically"},
    "MultiTargetAutoLockWeaponFiringData": {"IsAffectedByCountermeasures", "AutoAcquireTargets"},
    "IncomExplosionData": {"AllowDamageToOwner"},
    "ShieldHealthSettings": {"AllowRegenWhenDestroyed"},
    "CapitalShipWeaponSubsystemSettings": {"DisableFiringAttribute"},
    "TurretHealthSettings": {"HasSubsystemAttribute", "DestroyOnCollisionWithCapitalShip"},
    "StarshipWeaponFiringData": {"HasInfiniteAmmo", "CanResupply"},   # declared on the base: every weapon type
    "TurretTargetComputerSettings": {"CheckTargetVisibility", "CheckWeaponRange", "UseTurretBalance",
                                     "UseTurretTargetCoordination", "UseTurretMissileTokens"},
    "TurretAimingSettings": {"HasAimingConstraintsAttribute"},
    # the weapon half (Pseudo, 2026-12-07: all of it). Not EnableDeployedMissileOutputData: it feeds the HUD's readout
    # of a deployed mine or turret, not the weapon.
    "StarshipWeaponData": {"ApplyAttributeModifiersInPreFire", "ApplyAttributeModifiersInCharge"},
    "ActivationWeaponData": {"RemoveAffectorsOnDeactivate"},
    "SelfHealWeaponData": {"StopHealingAtFullHealth"},
    "ApplyAffectorInput": {"OverrideAffectorDuration"},
    # not: StarshipPowerManagement SupportEmergencyPowerTransfer (Pseudo: it's the core difference between shielded and
    # unshielded ships); StarshipMovementConfig's roll switches (on only for capital ships; on a fighter they change feel)
}


def main():
    recs = json.load(open(TYPES, encoding="utf-8"))
    by = {r["name"]: r for r in recs if isinstance(r, dict) and "name" in r}
    pe = PE(EXE)
    data = bytes(pe.m)

    def class_info(name):
        needle = int(by[name]["va"], 16).to_bytes(8, "little")
        hits, i = [], data.find(needle)
        while i != -1:
            for sname, sva, vsz, rptr, rsz in pe.sections:
                if rptr <= i < rptr + rsz and sname == ".rdata":
                    hits.append(pe.base + sva + i - rptr)
            i = data.find(needle, i + 1)
        if len(hits) != 1:
            raise SystemExit(f"{name}: expected one ClassInfo, found {[hex(h) for h in hits]}")
        return hits[0]

    def supers(name):
        out, n = [], by[name].get("super") or SUPER_FIX.get(name)
        while n and n in by:
            out.append(n)
            n = by[n].get("super")
        return out

    def is_followed(name):
        return name in FOLLOW or any(s in FOLLOW for s in supers(name))

    followed = sorted(n for n, r in by.items() if r.get("kind") == "Class" and is_followed(n))

    def all_fields(name):
        """own fields plus inherited ones, stopping at the config/base classes"""
        chain = [name] + [s for s in supers(name) if s not in STOP_SUPERS]
        cut = next((i for i, s in enumerate([name] + supers(name)) if s in STOP_SUPERS), None)
        if cut is not None:
            chain = ([name] + supers(name))[:cut]
        fl = []
        for c in chain:
            fl.extend(dict(x, _owner=c) for x in (by[c].get("fields") or []))
        return sorted(fl, key=lambda f: f["offset"])

    types, index = [], {}

    def add_type(name):
        if name in index:
            return index[name]
        index[name] = len(types)
        rec = by[name]
        t = {"name": name, "kind": rec.get("kind"), "size": rec.get("size") or 0,
             "ci": class_info(name) if rec.get("kind") == "Class" else 0, "fields": []}
        types.append(t)
        for f in all_fields(name):
            ft = f["type"] or ""
            base = ft[:-6] if ft.endswith("-Array") else ft
            arr = ft.endswith("-Array")
            sub = by.get(base, {})
            nm = f["name"].lower()
            if ft == "Float32":
                t["fields"].append((nm, f["offset"], 0, -1))
            elif ft == "Int32":
                # Plain Int32 fields in these configs are identifiers and selectors (input actions, power-transfer
                # combos, AI weapon type, lock type), not amounts; the integer amounts are IncomAttributeInts.
                # Changing one would break controls or behavior, not rebalance it, so they are not exposed.
                continue
            elif ft == "Vec3":
                t["fields"].append((nm, f["offset"], 2, -1))
            elif ft in ATTR:
                t["fields"].append((nm, f["offset"], ATTR[ft], -1))
            elif ft in ("Boolean", "IncomAttributeBool"):
                if f["name"] in BOOL_ALLOW.get(f.get("_owner", ""), set()):
                    t["fields"].append((nm, f["offset"], 11 if ft == "Boolean" else 12, -1))
            elif ft == "Float32-Array":
                t["fields"].append((nm, f["offset"], 8, -1))
            elif ft == "IncomAttributeModifier-Array":
                for mc in MODIFIER_CLASSES:
                    add_type(mc)
                t["fields"].append((nm, f["offset"], 10 if f.get("_owner") == "StarshipCustomConfig" else 16,
                                    add_type("IncomAttributeModifierFloat")))
            elif arr and base in ARR_SUB and sub.get("kind") == "Class":
                t["fields"].append((nm, f["offset"], ARR_SUB[base], add_type(base)))
            elif sub.get("kind") == "Class" and not arr and is_followed(base):
                t["fields"].append((nm, f["offset"], 6, add_type(base)))
            elif sub.get("kind") == "ValueType" and base not in ("Vec3",) and base not in SKIP_TYPES and sub.get("fields"):
                ti = add_type(base)
                if types[ti]["fields"]:
                    t["fields"].append((nm, f["offset"], 9 if arr else 7, ti))
        for nm, off, kind in REGLISTS.get(name, []):
            t["fields"].append((nm, off, 13, kind))
        return index[name]

    roots = [add_type(r) for r in ROOTS]
    for n in followed:                     # every subclass of a followed class, so the engine can resolve them
        add_type(n)

    L = ["// Generated by tools/gen_config_types.py from the game's runtime type info. Do not edit by hand.",
         "// Field kinds: 0 F32, 1 I32, 2 VEC3, 3 ATTR_F, 4 ATTR_I, 5 ATTR_V3, 6 SUB, 7 INLINE, 8 ARR_F32, 9 ARR_INLINE,",
         "//              10 ARR_MOD (type = IncomAttributeModifierFloat, for its ClassInfo), 11 BOOL, 12 ATTR_B,",
         "//              13 REGLIST (a list-only config's registration list; type: 0 float, 1 int, 2 bool),",
         "//              14 ARR_SUB (pointers to objects of the type), 15 ARR_SUB_UNNAMED (the same, entries with an",
         "//              asset name passed over), 16 ARR_MOD_NAMED (a modifier list whose key keeps the field's name)",
         "#pragma once",
         "struct VeType { const char* name; uint64_t classInfo; uint32_t size; int firstField; int fieldCount; int followRoot; };",
         "struct VeField { const char* name; uint32_t offset; int kind; int type; };",
         "static const VeField kVeFields[] = {"]
    first = []
    for t in types:
        first.append(sum(len(x["fields"]) for x in types[:types.index(t)]))
        for nm, off, kind, ti in t["fields"]:
            L.append(f'    {{"{nm}", 0x{off:x}, {kind}, {ti}}},   // {t["name"]}')
    L.append("};")
    # followRoot: for followed classes, the index of the FOLLOW base they descend from (for subclass resolution)
    L.append("static const VeType kVeTypes[] = {")
    for i, t in enumerate(types):
        fr = -1
        if t["kind"] == "Class" and t["name"] not in ROOTS and is_followed(t["name"]):
            base = t["name"] if t["name"] in FOLLOW else next(s for s in supers(t["name"]) if s in FOLLOW)
            fr = index[base]
        L.append(f'    {{"{t["name"]}", 0x{t["ci"]:x}ull, {t["size"]}, {first[i]}, {len(t["fields"])}, {fr}}},   // {i}')
    L.append("};")
    L.append("static const int kVeRoots[] = { " + ", ".join(str(r) for r in roots) + " };")
    open(OUT, "w", encoding="utf-8", newline="\n").write("\n".join(L) + "\n")
    print(f"{len(types)} types ({len(roots)} roots, {len(followed)} followed classes), "
          f"{sum(len(t['fields']) for t in types)} fields -> {OUT}")


if __name__ == "__main__":
    main()
