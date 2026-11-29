"""Stage Cobertura reports for ReportGenerator and restore paths for Codacy."""

import argparse
from collections import defaultdict
from hashlib import sha256
import json
import os
from pathlib import Path
from defusedxml import ElementTree


def source_path(filename, roots):
    path = Path(filename)
    if path.is_absolute():
        return Path(os.path.normpath(path))

    candidates = list(dict.fromkeys(Path(os.path.abspath(root / path)) for root in roots))
    existing = [candidate for candidate in candidates if candidate.is_file()]
    if len(existing) == 1:
        return existing[0]
    if len(candidates) == 1:
        return candidates[0]
    raise ValueError(f"Cannot determine the source path for {filename!r}")


def prepare(raw, staging):
    reports = sorted(raw.glob("*/coverage.cobertura.xml"))
    if not reports:
        raise ValueError(f"No Cobertura inputs in {raw}")

    paths_by_name = defaultdict(set)
    documents = []
    for report in reports:
        document = ElementTree.parse(report)
        roots = [Path(node.text) for node in document.findall("./sources/source") if node.text]
        classes = [(node, source_path(node.attrib["filename"], roots)) for node in document.iter("class")]
        documents.append((report, document, classes))
        for _, path in classes:
            paths_by_name[path.name.lower()].add(path)

    staging = staging.absolute()
    alias_root = staging / "sources"
    alias_by_path = {}
    for paths in paths_by_name.values():
        if len(paths) < 2:
            continue
        # ReportGenerator 5.6.1 compares file basenames when merging a class.
        for path in sorted(paths):
            digest = sha256(str(path).encode()).hexdigest()
            alias = alias_root / path.relative_to(path.anchor).parent / f"{digest}{path.suffix}"
            alias.parent.mkdir(parents=True, exist_ok=True)
            alias.symlink_to(path)
            alias_by_path[path] = alias

    for report, document, classes in documents:
        for node, path in classes:
            if path in alias_by_path:
                node.set("filename", str(alias_by_path[path]))
        output = staging / report.relative_to(raw)
        output.parent.mkdir(parents=True, exist_ok=True)
        document.write(output, encoding="utf-8", xml_declaration=True)

    with (staging / "paths.json").open("w", encoding="utf-8") as mapping:
        json.dump({str(alias): str(path) for path, alias in alias_by_path.items()}, mapping, sort_keys=True)


def restore(staging, report):
    alias_root = staging.absolute() / "sources"
    with (staging / "paths.json").open(encoding="utf-8") as mapping:
        original_by_alias = json.load(mapping)

    document = ElementTree.parse(report)
    for node in document.iter("class"):
        filename = node.attrib["filename"]
        if Path(filename).is_relative_to(alias_root):
            if filename not in original_by_alias:
                raise ValueError(f"Unknown coverage alias: {filename}")
            node.set("filename", original_by_alias[filename])

    sources = document.find("./sources")
    if sources is not None:
        known_roots = set()
        for node in list(sources):
            if node.tag != "source" or not node.text:
                continue
            root = Path(node.text)
            if root.is_relative_to(alias_root):
                node.text = str(Path("/") / root.relative_to(alias_root))
            if node.text in known_roots:
                sources.remove(node)
            known_roots.add(node.text)

    output = report.with_suffix(".restored.xml")
    document.write(output, encoding="utf-8", xml_declaration=True)
    output.replace(report)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("mode", choices=("prepare", "restore"))
    parser.add_argument("first", type=Path, metavar="INPUT")
    parser.add_argument("second", type=Path, metavar="OUTPUT")
    args = parser.parse_args()
    if args.mode == "prepare":
        prepare(args.first, args.second)
    else:
        restore(args.first, args.second)


if __name__ == "__main__":
    main()
