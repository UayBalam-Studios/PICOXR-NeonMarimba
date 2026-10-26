"""Neon Marimba art build (PRD 5.7). Run from the repo root:

    "<BLENDER>" --background --factory-startup --python ArtSource/Blender/build_all.py -- [--only <Asset>] [--force] [--render]

Builds every kit/<Area>/<Asset>.py whose inputs changed since the last build (the SHA-256 of the script, the area's
shared helpers kit/<Area>/_*.py, the shared lib and this file, recorded in export_manifest.json) or whose exports are
missing, and records what it exported. Unchanged assets aren't rebuilt, so a second run changes nothing.

A script or an area helper can declare more inputs as top-level string lists, read without running it:
- DEPENDS: other areas' helpers it imports, relative to kit/ (e.g. "Marimba/_brocade.py"); their folders join sys.path.
- INPUTS: data files it reads, relative to the repo root (e.g. "ArtSource/selva_layout.json")."""

import ast
import hashlib
import importlib.util
import json
import os
import sys
import time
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


def declared(path, name):
    """A top-level list of strings (DEPENDS, INPUTS) in a script, read from its syntax tree without running it."""
    with open(path, encoding="utf-8") as f:
        tree = ast.parse(f.read(), path)
    for node in tree.body:
        if isinstance(node, ast.Assign) and any(isinstance(t, ast.Name) and t.id == name for t in node.targets):
            return [str(v) for v in ast.literal_eval(node.value)]
    return []


def dependencies(path, helpers):
    """The other areas' helpers and the data files the script and its area's helpers declare, in a stable order."""
    depends, inputs = [], []
    for source in [path] + helpers:
        depends += [os.path.join(KIT, *d.split("/")) for d in declared(source, "DEPENDS")]
        inputs += [os.path.join(nm.REPO_ROOT, *i.split("/")) for i in declared(source, "INPUTS")]
    for missing in [p for p in depends + inputs if not os.path.exists(p)]:
        raise FileNotFoundError(f"{os.path.relpath(path, HERE)} declares {missing}, which doesn't exist")
    return sorted(set(depends)), sorted(set(inputs))


def load(path, name, depends=()):
    for folder in [os.path.dirname(path)] + [os.path.dirname(d) for d in depends]:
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
        helpers = area_helpers(area)
        depends, inputs = dependencies(path, helpers)
        inputs_hash = sha256([path] + helpers + depends + inputs + shared)
        entry = manifest["assets"].get(key)
        exports_present = entry is not None and all(os.path.exists(os.path.join(nm.REPO_ROOT, p)) for p in entry["outputs"])
        if not options["force"] and not options["render"] and exports_present and entry["inputs"] == inputs_hash:
            skipped.append(key)
            continue

        print(f"[build_all] Building {key}")
        try:
            module = load(path, asset, depends)
            ctx = nm.BuildContext(area, asset, getattr(module, "SEED", 0), render=options["render"])
            module.build(ctx)
        except Exception:
            traceback.print_exc()
            failed.append(key)
            continue

        manifest["assets"][key] = {"inputs": inputs_hash, "outputs": sorted(ctx.outputs)}
        built.append(key)

    manifest["assets"] = dict(sorted(manifest["assets"].items()))
    text = json.dumps(manifest, indent=2) + "\n"
    for attempt in range(6):
        # Truncating the manifest in place can fail on Windows (EINVAL) while another process (a scanner, the Editor's
        # file watcher) holds it: write a new file and swap it in, retrying.
        try:
            with open(MANIFEST + ".tmp", "w", encoding="utf-8", newline="\n") as f:
                f.write(text)
            os.replace(MANIFEST + ".tmp", MANIFEST)
            break
        except OSError:
            if attempt == 5:
                raise
            time.sleep(0.5 * (attempt + 1))

    print(f"[build_all] Built {len(built)}, unchanged {len(skipped)}, failed {len(failed)}: {', '.join(built + failed)}")
    if failed:
        sys.exit(1)


main()
