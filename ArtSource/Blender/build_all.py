"""Neon Marimba art build (PRD 5.7). Run from the repo root:

    "<BLENDER>" --background --factory-startup --python ArtSource/Blender/build_all.py -- [--only <Asset>] [--force] [--render]

Builds every kit/<Area>/<Asset>.py whose inputs changed since the last build (the SHA-256 of the script, the area's
shared helpers kit/<Area>/_*.py, the shared lib and this file, recorded in export_manifest.json) or whose exports are
missing, and records what it exported. Unchanged assets aren't rebuilt, so a second run changes nothing."""

import hashlib
import importlib.util
import json
import os
import sys
import traceback

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "lib"))

import nm_blender as nm  # noqa: E402

KIT = os.path.join(HERE, "kit")
MANIFEST = os.path.join(HERE, "export_manifest.json")
MANIFEST_VERSION = 1


def parse_args(argv):
    args = argv[argv.index("--") + 1:] if "--" in argv else []
    options = {"only": None, "force": False, "render": False}
    i = 0
    while i < len(args):
        if args[i] == "--only":
            options["only"] = args[i + 1]
            i += 1
        elif args[i] == "--force":
            options["force"] = True
        elif args[i] == "--render":
            options["render"] = True
        else:
            raise SystemExit(f"Unknown option {args[i]}")
        i += 1
    return options


def sha256(paths):
    digest = hashlib.sha256()
    for path in paths:
        with open(path, "rb") as f:
            # Line endings don't change an asset: hash the text as LF.
            digest.update(f.read().replace(b"\r\n", b"\n"))
    return digest.hexdigest()


def kit_scripts():
    for area in sorted(os.listdir(KIT)):
        folder = os.path.join(KIT, area)
        if not os.path.isdir(folder):
            continue
        for name in sorted(os.listdir(folder)):
            if name.endswith(".py") and not name.startswith("_"):
                yield area, name[:-3], os.path.join(folder, name)


def area_helpers(area):
    """The area's shared helper modules (kit/<Area>/_*.py): importable by its scripts and part of their hash."""
    folder = os.path.join(KIT, area)
    return [os.path.join(folder, n) for n in sorted(os.listdir(folder)) if n.startswith("_") and n.endswith(".py")]


def load(path, name):
    folder = os.path.dirname(path)
    if folder not in sys.path:
        sys.path.insert(0, folder)
    spec = importlib.util.spec_from_file_location(f"kit_{name}", path)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def main():
    options = parse_args(sys.argv)
    manifest = {"version": MANIFEST_VERSION, "assets": {}}
    if os.path.exists(MANIFEST):
        with open(MANIFEST, encoding="utf-8") as f:
            manifest = json.load(f)

    shared = [os.path.join(HERE, "lib", "nm_blender.py"), os.path.abspath(__file__)]
    built, skipped, failed = [], [], []
    for area, asset, path in kit_scripts():
        if options["only"] and options["only"] != asset:
            continue
        key = f"{area}/{asset}"
        inputs_hash = sha256([path] + area_helpers(area) + shared)
        entry = manifest["assets"].get(key)
        exports_present = entry is not None and all(os.path.exists(os.path.join(nm.REPO_ROOT, p)) for p in entry["outputs"])
        if not options["force"] and not options["render"] and exports_present and entry["inputs"] == inputs_hash:
            skipped.append(key)
            continue

        print(f"[build_all] Building {key}")
        try:
            module = load(path, asset)
            ctx = nm.BuildContext(area, asset, getattr(module, "SEED", 0), render=options["render"])
            module.build(ctx)
        except Exception:
            traceback.print_exc()
            failed.append(key)
            continue

        manifest["assets"][key] = {"inputs": inputs_hash, "outputs": sorted(ctx.outputs)}
        built.append(key)

    manifest["assets"] = dict(sorted(manifest["assets"].items()))
    with open(MANIFEST, "w", encoding="utf-8", newline="\n") as f:
        json.dump(manifest, f, indent=2)
        f.write("\n")

    print(f"[build_all] Built {len(built)}, unchanged {len(skipped)}, failed {len(failed)}: {', '.join(built + failed)}")
    if failed:
        sys.exit(1)


main()
