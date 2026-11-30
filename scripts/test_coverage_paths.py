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


def check_report(report, root, expected):
    staged = root / "staged"
    restore(staged, report)
    if str(staged) in report.read_text(encoding="utf-8"):
        raise AssertionError(f"Staged paths remain in {report}")
    document = ElementTree.parse(report)
    actual = {Path(cls.attrib["filename"]): line.attrib["condition-coverage"]
              for cls in document.iter("class") for line in cls.findall("./lines/line")
              if int(line.attrib["hits"]) > 0}
    if actual != expected:
        raise AssertionError(f"Wrong line or branch coverage in {report}: {actual!r} != {expected!r}")


def verify_fixture(root):
    left = root / "left & origin" / "Bar.cs"
    right = root / "right" / "Bar.cs"
    expected = {left: "100% (2/2)", right: "50% (1/2)"}
    for name in ("forward", "reverse", "repeat"):
        check_report(root / name / "Cobertura.xml", root, expected)
    check_report(root / "same-only" / "Cobertura.xml", root, {left: "50% (1/2)"})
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
