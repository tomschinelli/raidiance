"""Exports every template in this folder to what the game uses, and reports which ones Tom has changed.

    python art/export.py                                    export everything
    python art/export.py --record raider/raider.aseprite    for agents only: first store this template as untouched

Needs Aseprite, and Godot on the PATH. What is fixed in each template is listed in templates.json.
"""

import argparse
import hashlib
import json
import os
import re
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

ART = Path(__file__).resolve().parent
PROJECT = ART.parent
LIST = ART / "templates.json"
JOIN_WALLS = ART / "join_walls.lua"

# Drawn in greys and exported on its own, so that the game can tint it.
COLOUR_LAYER = "colour"
# The wall's front, exported once more on its own, so that the game can keep Light from behind off it.
FRONT_LAYER = "front"
# Durations in a SpriteFrames resource are relative to this speed.
FRAMES_PER_SECOND = 10


class Problem(Exception):
    """Something that whoever runs the export has to put right."""


def find_aseprite():
    chosen = os.environ.get("ASEPRITE")
    if chosen:
        if Path(chosen).is_file():
            return chosen
        raise Problem(f"ASEPRITE is set to {chosen}, but there is no such file")
    found = shutil.which("aseprite") or next(filter(Path.is_file, steam_installs()), None)
    if not found:
        raise Problem("Aseprite is missing: it is neither on the PATH nor in a Steam library. Install it through "
                      "Steam, or set the environment variable ASEPRITE to the full path of its program")
    return str(found)


def steam_installs():
    if sys.platform != "win32":
        return
    import winreg
    try:
        with winreg.OpenKey(winreg.HKEY_CURRENT_USER, r"Software\Valve\Steam") as key:
            steam = Path(winreg.QueryValueEx(key, "SteamPath")[0])
        libraries = (steam / "steamapps/libraryfolders.vdf").read_text(encoding="utf-8")
    except OSError:
        return
    for library in re.findall(r'"path"\s+"(.*?)"', libraries):
        yield Path(library.replace(r"\\", "\\")) / "steamapps/common/Aseprite/Aseprite.exe"


def run(program, *arguments):
    result = subprocess.run([program, *map(str, arguments)], capture_output=True, text=True,
                            encoding="utf-8", errors="replace")
    output = result.stdout + result.stderr
    if result.returncode != 0 or re.search(r"^\s*(SCRIPT )?ERROR", output, re.MULTILINE):
        raise Problem(f"{Path(program).name} failed:\n{output.strip()}")


def read_sheet(aseprite, template):
    """What Aseprite says of the template once its frames lie side by side."""
    with tempfile.TemporaryDirectory() as folder:
        data = Path(folder) / "sheet.json"
        run(aseprite, "--batch", "--list-tags", "--list-layers", template,
            "--sheet-type", "horizontal", "--format", "json-array", "--data", data)
        return json.loads(data.read_text(encoding="utf-8"))


def check_fixed_parts(name, rules, sheet):
    size = sheet["frames"][0]["sourceSize"]
    if [size["w"], size["h"]] != rules["size"]:
        raise Problem(f"{name}: the canvas is {size['w']}×{size['h']}, but has to stay "
                      f"{rules['size'][0]}×{rules['size'][1]}")
    for kind, key in (("animations", "frameTags"), ("layers", "layers")):
        names = [entry["name"] for entry in sheet["meta"][key]]
        for wanted in rules.get(kind, []):
            if names.count(wanted) != 1:
                raise Problem(f"{name}: needs exactly one of its {kind} to be named \"{wanted}\", "
                              f"but has {names.count(wanted)}")


def export(aseprite, name, rules):
    template = ART / name
    picture = template.with_suffix(".png")
    sheet = read_sheet(aseprite, template)
    check_fixed_parts(name, rules, sheet)

    if rules["exports"] == "wall tiles":
        parts = ["--batch", "--script-param", f"parts={template}"]
        # The front goes only into a picture of its own, so that no Light from behind can reach it.
        run(aseprite, *parts, "--script-param", f"tiles={picture}", "--script-param", f"without={FRONT_LAYER}",
            "--script", JOIN_WALLS)
        front = beside(template, FRONT_LAYER)
        run(aseprite, *parts, "--script-param", f"tiles={front}", "--script-param", f"only={FRONT_LAYER}",
            "--script", JOIN_WALLS)
    elif rules["exports"] == "picture":
        run(aseprite, "--batch", template, "--save-as", picture)
    elif rules["exports"] == "animations":
        run(aseprite, "--batch", "--ignore-layer", COLOUR_LAYER, template,
            "--sheet-type", "horizontal", "--sheet", picture)
        write_animations(picture, sheet)
        if COLOUR_LAYER in rules.get("layers", []):
            colour = beside(template, COLOUR_LAYER)
            run(aseprite, "--batch", "--layer", COLOUR_LAYER, template, "--sheet-type", "horizontal", "--sheet", colour)
            write_animations(colour, sheet)
    elif rules["exports"] != "nothing":
        raise Problem(f"{name}: {LIST.name} says it exports \"{rules['exports']}\", which the export does not know")


def beside(template, layer):
    return template.with_name(f"{template.stem}_{layer}.png")


def write_animations(picture, sheet):
    """A SpriteFrames resource beside the picture, with one animation per tag."""
    regions = []
    for index, frame in enumerate(sheet["frames"]):
        area = frame["frame"]
        regions += [f'[sub_resource type="AtlasTexture" id="frame_{index}"]', 'atlas = ExtResource("sheet")',
                    f'region = Rect2({area["x"]}, {area["y"]}, {area["w"]}, {area["h"]})', ""]

    animations = []
    for tag in sorted(sheet["meta"]["frameTags"], key=lambda tag: tag["name"]):
        frames = ", ".join(
            f'{{\n"duration": {sheet["frames"][index]["duration"] * FRAMES_PER_SECOND / 1000},\n'
            f'"texture": SubResource("frame_{index}")\n}}' for index in playing_order(tag))
        # A tag plays on and on unless it has a number of repeats, which the game takes as once.
        loop = 0 if "repeat" in tag else 1
        animations.append(f'{{\n"frames": [{frames}],\n"loop": {loop},\n"name": &"{tag["name"]}",\n'
                          f'"speed": {float(FRAMES_PER_SECOND)}\n}}')

    path = picture.relative_to(PROJECT).as_posix()
    lines = ['[gd_resource type="SpriteFrames" format=3]', "",
             f'[ext_resource type="Texture2D" path="res://{path}" id="sheet"]', "",
             *regions, "[resource]", f'animations = [{", ".join(animations)}]', ""]
    picture.with_suffix(".tres").write_text("\n".join(lines), encoding="utf-8", newline="\n")


def playing_order(tag):
    forward = list(range(tag["from"], tag["to"] + 1))
    backward = forward[::-1]
    return {
        "forward": forward,
        "reverse": backward,
        "pingpong": forward + backward[1:-1],
        "pingpong_reverse": backward + forward[1:-1],
    }[tag["direction"]]


def fingerprint(name):
    return hashlib.sha256((ART / name).read_bytes()).hexdigest()


def import_into_godot():
    godot = shutil.which("godot")
    if not godot:
        raise Problem("Exported, but the game does not have it yet: Godot is not on the PATH as \"godot\"")
    run(godot, "--headless", "--path", PROJECT, "--import")


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--record", metavar="TEMPLATE", nargs="+", default=[])
    record = parser.parse_args().record

    templates = json.loads(LIST.read_text(encoding="utf-8"))
    on_disk = {path.relative_to(ART).as_posix() for path in ART.rglob("*.aseprite")}
    for name in templates.keys() - on_disk:
        raise Problem(f"{name} is listed in {LIST.name} but does not exist")
    for name in record:
        if name not in templates:
            raise Problem(f"{name} is not listed in {LIST.name}")

    aseprite = find_aseprite()
    for name, rules in templates.items():
        export(aseprite, name, rules)
    import_into_godot()

    if record:
        for name in record:
            templates[name]["fingerprint"] = fingerprint(name)
        LIST.write_text(json.dumps(templates, indent=2) + "\n", encoding="utf-8", newline="\n")

    for name, rules in templates.items():
        owner = "untouched" if fingerprint(name) == rules.get("fingerprint") else "Tom's"
        print(f"{owner:9}  {name}")
    for name in sorted(on_disk - templates.keys()):
        print(f"skipped    {name}, which is not listed in {LIST.name}")


if __name__ == "__main__":
    try:
        main()
    except Problem as problem:
        sys.exit(f"FAILED: {problem}")
