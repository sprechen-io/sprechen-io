# Verification: Codemetr findings

Use .NET 11 and install Codemetr.CSharp.Tool 0.4.1 from NuGet.org.

## Compare source snapshots

Run from the repository root. Use a scratch directory outside the checkout for
the two snapshots and put the absolute path in `metric_dir`. Set
`candidate_commit` to the revision to verify.

```bash
mkdir -p "$metric_dir/before" "$metric_dir/after"
git archive 190bb8a63ff22ac256c996268cea500c0b8484d5 | tar -x -C "$metric_dir/before"
git archive "$candidate_commit" | tar -x -C "$metric_dir/after"
codemetr-csharp analyze --root "$metric_dir/before" --duplication --top 15 > "$metric_dir/before.json"
codemetr-csharp analyze --root "$metric_dir/after" --duplication --top 15 > "$metric_dir/after.json"
jq '{summary, cloneGroups: (.duplication.groups | length), duplicatedCode: .duplication.lineDuplication}' \
    "$metric_dir/before.json" "$metric_dir/after.json"
```

Compare findings by file, fully qualified type, member and rule. Check the new
fixture types for fresh findings, and compare the count of duplicated code
lines over the entire tree. To trace inherited findings, repeat the first run
against `1d603f3a75f408d1d11010cd49190e110979803b`.

## Run the affected test suite

```bash
dotnet test src/speech/Sprechen.Speech.Runtime.Tests/Sprechen.Speech.Runtime.Tests.csproj
```

The suite includes package capture, package allocation, cursor liveness,
terminal and admission races, voice-input pause ordering, and capture modes.
