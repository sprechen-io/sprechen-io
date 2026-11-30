"""Create and verify the coverage merge regression fixture used by CI."""

import argparse
from hashlib import sha256
from html import escape
import json
from pathlib import Path
import shutil

from defusedxml import ElementTree

from coverage_paths import prepare, restore


def write_report(path, root, entries):
    packages = []
    for package_name, filename, branches in entries:
        conditions = "".join(
            f'<condition number="{index}" type="jump" coverage="{100 * covered}%" />'
            for index, covered in enumerate(branches)
        )
        packages.append(f"""
          <package name="{escape(package_name)}"><classes>
            <class name="Fixture.Bar" filename="{escape(str(filename.relative_to(root)))}">
              <lines><line number="10" hits="{int(any(branches))}" branch="true"
                    condition-coverage="{sum(branches) * 50}% ({sum(branches)}/2)">
                <conditions>{conditions}</conditions>
              </line></lines>
            </class>
          </classes></package>
        """)
    path.parent.mkdir(parents=True)
    path.write_text(f"""<coverage><sources><source>{escape(str(root))}</source></sources>
      <packages>{''.join(packages)}</packages></coverage>""", encoding="utf-8")


def raw_digests(root):
    return {str(path.relative_to(root)): sha256(path.read_bytes()).hexdigest()
            for path in sorted((root / "raw").glob("*/coverage.cobertura.xml"))}


def create_fixture(root):
    left, right, generated, doubles = [root / name / "Bar.cs" for name in ("left & origin", "right", "obj", "doubles")]
    for source in (left, right, generated, doubles):
        source.parent.mkdir()
        source.write_text("\n" * 12, encoding="utf-8")
    raw, staged = root / "raw", root / "staged"
    a, b, duplicate = [raw / name / "coverage.cobertura.xml" for name in ("a", "b", "copy")]
    write_report(a, root, [("Fixture", left, (True, False)), ("Fixture", right, (False, False)),
                           ("Fixture", generated, (True, True)), ("Fixture.TestDoubles", doubles, (True, True))])
    write_report(b, root, [("Fixture", left, (True, True)), ("Fixture", right, (False, True))])
    duplicate.parent.mkdir()
    shutil.copyfile(a, duplicate)
    (root / "raw-digests.json").write_text(json.dumps(raw_digests(root)), encoding="utf-8")
    prepare(raw, staged)


def check_report(report, root, expected, expected_totals):
    staged = root / "staged"
    restore(staged, report)
    if str(staged) in report.read_text(encoding="utf-8"):
        raise AssertionError(f"Staged paths remain in {report}")
    coverage = ElementTree.parse(report).getroot()
    classes = list(coverage.iter("class"))
    filenames = sorted(cls.attrib["filename"] for cls in classes)
    if filenames != sorted(expected):
        raise AssertionError(f"Wrong class filenames in {report}: {filenames!r} != {sorted(expected)!r}")

    for cls in classes:
        filename = cls.attrib["filename"]
        covered, branches = expected[filename]
        lines = cls.findall("./lines/line")
        numbers = [line.get("number") for line in lines]
        if numbers != ["10"]:
            raise AssertionError(f"Wrong lines for {filename} in {report}: {numbers!r}, expected only line 10")

        line = lines[0]
        hits = int(line.attrib["hits"])
        # ReportGenerator can sum hits across repeated inputs.
        if hits < 0 or (hits > 0) != covered:
            raise AssertionError(f"Wrong hits for {filename}:10 in {report}: {hits}, expected covered={covered}")
        condition_coverage = line.get("condition-coverage")
        if line.get("branch") != "true" or condition_coverage != branches:
            raise AssertionError(f"Wrong branch coverage for {filename}:10 in {report}: "
                                 f"branch={line.get('branch')!r}, coverage={condition_coverage!r}, "
                                 f"expected branch='true', coverage={branches!r}")

    totals = {name: coverage.get(name) for name in expected_totals}
    if totals != expected_totals:
        raise AssertionError(f"Wrong coverage totals in {report}: {totals!r} != {expected_totals!r}")


def verify_fixture(root):
    left = str(root / "left & origin" / "Bar.cs")
    right = str(root / "right" / "Bar.cs")
    combined = {left: (True, "100% (2/2)"), right: (True, "50% (1/2)")}
    combined_totals = {"lines-covered": "2", "lines-valid": "2", "branches-covered": "3", "branches-valid": "4"}
    for name in ("forward", "reverse", "repeat"):
        check_report(root / name / "Cobertura.xml", root, combined, combined_totals)

    repeated_only = {left: (True, "50% (1/2)"), right: (False, "0% (0/2)")}
    repeated_totals = {"lines-covered": "1", "lines-valid": "2", "branches-covered": "1", "branches-valid": "4"}
    check_report(root / "same-only" / "Cobertura.xml", root, repeated_only, repeated_totals)
    original = json.loads((root / "raw-digests.json").read_text(encoding="utf-8"))
    if original != raw_digests(root):
        raise AssertionError("Raw fixture inputs changed")
    print("Coverage path and branch regression passed")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("mode", choices=("create", "verify"))
    parser.add_argument("root", type=Path)
    args = parser.parse_args()
    if args.mode == "create":
        create_fixture(args.root)
    else:
        verify_fixture(args.root)


if __name__ == "__main__":
    main()
