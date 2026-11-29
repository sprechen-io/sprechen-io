"""Exercise coverage merge and path restoration with the CI ReportGenerator."""

from pathlib import Path
import shutil
import subprocess
import tempfile
import unittest
import xml.etree.ElementTree as ET

from coverage_paths import prepare, restore


def write_report(path, root, entries):
    coverage = ET.Element("coverage")
    ET.SubElement(ET.SubElement(coverage, "sources"), "source").text = str(root)
    packages = ET.SubElement(coverage, "packages")
    for package_name, filename, branches in entries:
        package = ET.SubElement(packages, "package", name=package_name)
        cls = ET.SubElement(ET.SubElement(package, "classes"), "class", name="Fixture.Bar", filename=str(filename.relative_to(root)))
        line = ET.SubElement(ET.SubElement(cls, "lines"), "line", number="10", hits=str(int(any(branches))), branch="true")
        line.set("condition-coverage", f"{sum(branches) * 50}% ({sum(branches)}/2)")
        conditions = ET.SubElement(line, "conditions")
        for index, covered in enumerate(branches):
            ET.SubElement(conditions, "condition", number=str(index), type="jump", coverage="100%" if covered else "0%")
    path.parent.mkdir(parents=True)
    ET.ElementTree(coverage).write(path, encoding="utf-8")


class CoveragePathsTest(unittest.TestCase):
    def test_merge_keeps_partial_class_paths_and_branch_hits(self):
        with tempfile.TemporaryDirectory() as root:
            root = Path(root)
            left, right, generated, doubles = [root / name / "Bar.cs" for name in ("left", "right", "obj", "doubles")]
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
            original_inputs = {report: report.read_bytes() for report in (a, b, duplicate)}
            prepare(raw, staged)
            inputs = [staged / report.relative_to(raw) for report in (a, b, duplicate)]

            def merge(name, reports):
                output = root / name
                subprocess.run(["reportgenerator", "-reports:" + ";".join(map(str, reports)), f"-targetdir:{output}",
                                "-reporttypes:Cobertura", "-filefilters:-**/obj/**", "-assemblyfilters:-*.TestDoubles",
                                "-verbosity:Off"], check=True)
                report = output / "Cobertura.xml"
                restore(staged, report)
                self.assertNotIn(str(staged), report.read_text(encoding="utf-8"))
                return {Path(cls.attrib["filename"]): line.attrib["condition-coverage"]
                        for cls in ET.parse(report).iter("class") for line in cls.findall("./lines/line")
                        if int(line.attrib["hits"]) > 0}

            expected = {left: "100% (2/2)", right: "50% (1/2)"}
            self.assertEqual(merge("forward", inputs[:2]), expected)
            self.assertEqual(merge("reverse", inputs[1::-1]), expected)
            self.assertEqual(merge("repeat", inputs), expected)
            self.assertEqual(merge("same-only", [inputs[0], inputs[2]]), {left: "50% (1/2)"})
            self.assertEqual({report: report.read_bytes() for report in original_inputs}, original_inputs)


if __name__ == "__main__":
    unittest.main()
