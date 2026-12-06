# Verify the architecture follow-up

Run from the root of the GitHub checkout with the .NET 11 SDK.

```bash
dotnet test src/forms/Sprechen.Forms.Tests/Sprechen.Forms.Tests.csproj -c Release
dotnet test src/service/Sprechen.Service.Tests/Sprechen.Service.Tests.csproj -c Release
dotnet test src/voice-assistant/Sprechen.VoiceAssistant.Dialogs.Tests/Sprechen.VoiceAssistant.Dialogs.Tests.csproj -c Release
```

For source evidence, export the baseline and candidate to separate directories. Run the published Codemetr 0.6.0 tool with the same full-root selection on both.

```bash
codemetr-csharp compare --before "$baseline_dir" --after "$candidate_dir" \
  --before-revision "$baseline_sha" --after-revision "$candidate_sha" --format json
codemetr-csharp analyze --root "$candidate_dir" --duplication --format json
```

Use the candidate's cycle membership to verify the removed groups. The comparison reports additions and expansions. Check both snapshots for syntax errors, standard findings and duplicate totals. The GitHub CI runs the all-project solution and browser harnesses.
