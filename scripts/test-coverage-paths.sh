#!/usr/bin/env bash
set -euo pipefail

coverage_python=$1
fixture=$(mktemp -d)
"$coverage_python" -B scripts/test_coverage_paths.py create "$fixture"

merge_fixture() {
  local output=$1 reports
  shift
  printf -v reports '%s;' "$@"
  reportgenerator \
    "-reports:${reports%;}" \
    "-targetdir:$fixture/$output" \
    '-reporttypes:Cobertura' \
    '-filefilters:-**/obj/**' \
    '-assemblyfilters:-*.TestDoubles' \
    '-verbosity:Off'
}

first="$fixture/staged/a/coverage.cobertura.xml"
second="$fixture/staged/b/coverage.cobertura.xml"
duplicate="$fixture/staged/copy/coverage.cobertura.xml"
merge_fixture forward "$first" "$second"
merge_fixture reverse "$second" "$first"
merge_fixture repeat "$first" "$second" "$duplicate"
merge_fixture same-only "$first" "$duplicate"
"$coverage_python" -B scripts/test_coverage_paths.py verify "$fixture"
