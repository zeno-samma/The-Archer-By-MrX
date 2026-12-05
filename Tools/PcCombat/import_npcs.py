"""Extract supported NPC rows and curves from the supplied PC settings without running Lua."""

import argparse
import ast
import csv
import json
import math
import operator
import re
from pathlib import Path


PROPERTY_FIELDS = {
    "life": "Life",
    "lifeReplenish": "LifeReplenish",
    "accuracy": "AR",
    "defense": "Defense",
    "minDamage": "MinDamage",
    "maxDamage": "MaxDamage",
}
CHANNEL_FIELDS = {
    "resistance": ("PhysicsResist", "PoisonResist", "ColdResist", "FireResist", "LightResist"),
    "damageBase": ("PhysicalDamageBase", "PoisonDamageBase", "ColdDamageBase", "FireDamageBase", "LightingDamageBase"),
    "magicBase": ("PhysicalMagicBase", "PoisonMagicBase", "ColdMagicBase", "FireMagicBase", "LightingMagicBase"),
}
OPERATIONS = {ast.Add: operator.add, ast.Sub: operator.sub, ast.Mult: operator.mul, ast.Div: operator.truediv}
CURVE_MODES = {"Line": 0, "Conic": 1, "Extrac": 2}
LUA_TOKEN = re.compile(r"--\[(=*)\[.*?\]\1\]|--[^\r\n]*|'(?:\\.|[^'\\])*'|\"(?:\\.|[^\"\\])*\"", re.S)


def split_members(source):
    """Split a brace table or argument list on its own commas only."""
    depth = 0
    first = 0
    quote = None
    escaped = False
    for index, char in enumerate(source):
        if quote is not None:
            if char == quote and not escaped:
                quote = None
            escaped = char == "\\" and not escaped
        elif char in "'\"":
            quote = char
        elif char in "{([":
            depth += 1
        elif char in "})]":
            depth -= 1
        elif char == "," and depth == 0:
            yield source[first:index].strip()
            first = index + 1
    if depth != 0 or quote is not None:
        raise ValueError("Unbalanced Lua table member")
    if source[first:].strip():
        yield source[first:].strip()


def unbrace(value):
    if not value.startswith("{") or not value.endswith("}"):
        raise ValueError(f"Expected a Lua table, got {value[:90]}")
    return list(split_members(value[1:-1]))


def named_fields(value):
    result = {}
    for member in unbrace(value):
        key, expression = member.split("=", 1)
        result[key.strip().strip("[]").strip("'\"")] = expression.strip()
    return result


def get_table(lua, identifier):
    start = re.search(rf"(?m)^\s*{re.escape(identifier)}\s*=\s*\{{", lua)
    if not start:
        raise ValueError(f"Missing table {identifier}")
    begin = start.end() - 1
    depth = 0
    quote = None
    escaped = False
    for end in range(begin, len(lua)):
        char = lua[end]
        if quote is not None:
            if char == quote and not escaped:
                quote = None
            escaped = char == "\\" and not escaped
        elif char in "'\"":
            quote = char
        elif char == "{":
            depth += 1
        elif char == "}":
            depth -= 1
            if depth == 0:
                return lua[begin:end + 1]
    raise ValueError(f"Unclosed table {identifier}")


def number(expression):
    def numeric_value(node):
        if isinstance(node, ast.Constant) and type(node.value) in (int, float):
            return node.value
        if isinstance(node, ast.UnaryOp) and isinstance(node.op, (ast.UAdd, ast.USub)):
            operand = numeric_value(node.operand)
            return -operand if isinstance(node.op, ast.USub) else operand
        if isinstance(node, ast.BinOp) and type(node.op) in OPERATIONS:
            return OPERATIONS[type(node.op)](numeric_value(node.left), numeric_value(node.right))
        raise ValueError(f"Unsupported Lua numeric expression: {expression}")

    result = numeric_value(ast.parse(expression, mode="eval").body)
    if not math.isfinite(result):
        raise ValueError(f"Non-finite value in {expression}")
    return result


def curve(expression):
    if not expression.startswith("{"):
        return {"constant": number(expression)}

    points = []
    for member in unbrace(expression):
        fields = unbrace(member)
        if len(fields) not in (2, 3):
            raise ValueError(f"Invalid curve point: {member}")
        level, value = int(fields[0]), number(fields[1])
        mode = CURVE_MODES[fields[2].strip("'\"")] if len(fields) == 3 else 0
        if points and level < points[-1]["level"]:
            raise ValueError("Curve points must be sorted by level")
        points.append({"level": level, "value": value, "mode": mode})
    if len(points) < 2:
        raise ValueError("A non-scalar curve needs at least two points")
    return {"points": points}


def rank_rows(lua, name, upper_rank):
    rows = [{"values": [int(value) for value in unbrace(row)]} for row in unbrace(get_table(lua, name))]
    if len(rows) != 6 or any(len(row["values"]) != 5 for row in rows):
        raise ValueError(f"Invalid resistance/attack rank dimensions in {name}")
    if any(not 0 <= value <= upper_rank for row in rows for value in row["values"]):
        raise ValueError(f"Invalid rank in {name}")
    return rows


def table_entry(lua, table, key):
    # Reassignment or inherited class code needs an explicit translation to be accurate.
    if re.search(rf"\b{re.escape(table)}\.{re.escape(key)}(?:\.\w+)?\s*=(?!=)", lua):
        raise ValueError(f"Lua overrides on {table}.{key} require a separate translation")
    return named_fields(named_fields(get_table(lua, table))[key])


def import_rows(npc_path, ids):
    selected = {}
    with npc_path.open(encoding="utf-8-sig", newline="") as source:
        for row in csv.DictReader(source, delimiter="\t", quoting=csv.QUOTE_NONE):
            identifier = (row.get("Id") or "").strip()
            if not identifier.isdigit() or int(identifier) not in ids:
                continue
            npc_id = int(identifier)
            if npc_id in selected:
                raise ValueError(f"NPC ID {npc_id} is ambiguous")
            if row["ClassName"] or not row["PropParam"] or not row["SkillParam"]:
                raise ValueError(f"NPC {npc_id} uses a class override or has missing combat profiles")
            selected[npc_id] = {
                "id": npc_id,
                "name": row["Name"],
                "kind": int(row["Kind"]),
                "aiProfile": row["AIParam"],
                "propertyProfile": row["PropParam"],
                "skillProfile": row["SkillParam"],
                "scriptProfile": row["ScriptParam"],
                "walkSpeed": int(row["WalkSpeed"]),
                "runSpeed": int(row["RunSpeed"]),
                "visionRadius": int(row["VisionRadius"]),
                "activeRadius": int(row["ActiveRadius"]),
                "attackFrames": int(row["AttackFrame"]),
            }
    missing = ids - selected.keys()
    if missing:
        raise ValueError(f"NPC IDs absent from npc.txt: {sorted(missing)}")
    return [selected[npc_id] for npc_id in sorted(selected)]


def import_tables(npc_path, basesetting_path, ids, profile_keys=()):
    lua = LUA_TOKEN.sub(lambda match: "" if match[0].startswith("--") else match[0], basesetting_path.read_text(encoding="utf-8-sig"))
    rows = import_rows(npc_path, ids) if ids else []
    series_order = ("NONE", "METAL", "WOOD", "WATER", "FIRE", "EARTH")
    series_map = named_fields(get_table(lua, "Npc.tbSeriesIndex"))
    if any(int(series_map[f"Env.SERIES_{name}"]) != index for index, name in enumerate(series_order, 1)):
        raise ValueError("NPC series order differs from the Unity data contract")
    rank_sets = {}
    resistance_fields = named_fields(get_table(lua, "Npc.tbResist"))
    attack_fields = named_fields(get_table(lua, "Npc.tbDamage"))

    def channel(expression, expected_function, index):
        call = re.fullmatch(r"(GetResist|GetAtack)\((.*)\)", expression)
        if not call:
            return {"direct": curve(expression)}
        function, raw_args = call.groups()
        args = list(split_members(raw_args))
        if function != expected_function or len(args) not in (2, 3) or int(args[1]) != index:
            raise ValueError(f"Unexpected channel in {expression}")
        table, key = args[0].removeprefix("Npc.").split(".", 1)
        if function == "GetResist" and (table != "tbResist" or len(args) != 2):
            raise ValueError(f"Unexpected resistance table in {expression}")
        if function == "GetAtack" and table != "tbDamage":
            raise ValueError(f"Unexpected damage table in {expression}")
        normalized_key = f"{table}.{key}"
        if normalized_key not in rank_sets:
            rank_definitions = resistance_fields if table == "tbResist" else attack_fields
            source_curves = named_fields(rank_definitions[key])
            rank_count = 3 if table == "tbResist" else 2
            rank_sets[normalized_key] = {
                "key": normalized_key,
                "curves": [curve(source_curves[str(rank)]) for rank in range(1, rank_count + 1)],
            }
        multiplier = number(args[2]) if len(args) == 3 else 1
        return {"rankCurveSet": normalized_key, "rankMultiplier": multiplier}

    profiles = []
    property_keys = {row["propertyProfile"] for row in rows}.union(profile_keys)
    for key in sorted(property_keys):
        source = table_entry(lua, "Npc.tbPropBase", key)
        profile = {"key": key}
        profile.update({name: curve(source[field]) for name, field in PROPERTY_FIELDS.items()})
        for name, elements in CHANNEL_FIELDS.items():
            function = "GetResist" if name == "resistance" else "GetAtack"
            profile[name] = [channel(source[field], function, index) for index, field in enumerate(elements, 1)]
        profiles.append(profile)

    skill_profiles = []
    skill_keys = {row["skillProfile"] for row in rows}
    if skill_keys:
        skill_ids = named_fields(get_table(lua, "Npc.tbSkillId"))
        common_skill_level = curve(get_table(lua, "Npc.tbSkillLv"))
    for key in sorted(skill_keys):
        source = table_entry(lua, "Npc.tbSkillBase", key)
        entries = []
        for slot in range(1, 5):
            expression = source[f"Skill{slot}"]
            level = source[f"Level{slot}"]
            id_call = re.fullmatch(r'GetSkillId\("([\w]+)"\)', expression)
            entry = {"slot": slot, "level": common_skill_level if level == "Npc.tbSkillLv" else curve(level)}
            if id_call:
                entry["idsBySeries"] = [int(value) for value in unbrace(skill_ids[id_call[1]])]
                if len(entry["idsBySeries"]) != 6:
                    raise ValueError(f"Some series use unresolved skill IDs for {key}:{slot}")
            else:
                entry["fixedId"] = int(expression)
            entries.append(entry)
        skill_profiles.append({"key": key, "entries": entries})

    return {
        "npcs": rows,
        "profiles": profiles,
        "skillProfiles": skill_profiles,
        "resistanceRanks": rank_rows(lua, "Npc.tbXiangKe", 3),
        "attackRanks": rank_rows(lua, "Npc.tbSeriesAtk", 2),
        "rankCurveSets": list(rank_sets.values()),
    }


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("gameserver", type=Path, help="PC source folder that contains setting/ and script/")
    parser.add_argument("--npc-id", type=int, action="append", default=[], help="NPC row to include. Repeat for multiple IDs.")
    parser.add_argument("--profile", action="append", default=[], help="Property profile from Npc.tbPropBase. Repeat for multiple profiles.")
    parser.add_argument("--output", type=Path, required=True, help="Destination JSON file")
    args = parser.parse_args()
    if not args.npc_id and not args.profile:
        parser.error("provide at least one --npc-id or --profile")
    try:
        data = import_tables(
            args.gameserver / "setting/npc/npc.txt",
            args.gameserver / "script/npc/basesetting.lua",
            set(args.npc_id),
            args.profile,
        )
        args.output.write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    except (OSError, ValueError, KeyError, SyntaxError, ArithmeticError) as error:
        parser.exit(1, f"NPC import failed: {error}\n")


if __name__ == "__main__":
    main()
