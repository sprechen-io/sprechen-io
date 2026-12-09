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

## Second batch

Run the five affected suites from the repository root with the .NET 11 SDK.

```bash
dotnet test src/voice-assistant/Sprechen.VoiceAssistant.Dialogs.Tests -c Release
dotnet test src/voice-assistant/Sprechen.VoiceAssistant.Behavior.Tests -c Release
dotnet test src/speech/Sprechen.Speech.Runtime.Tests -c Release
dotnet test src/voice/Sprechen.Voice.App.Tests -c Release
dotnet test src/service/Sprechen.Service.Deepgram.Tests -c Release
```

With the published Codemetr.CSharp 0.8.0 package installed, compare clean exports
of the second baseline and candidate. Inspect the full type-cycle membership
and confirm that both clone pairs and the five specified cyclic groups are
absent from the candidate.

```bash
codemetr-csharp compare --before "$baseline_dir" --after "$candidate_dir" \
  --before-revision "$baseline_sha" --after-revision "$candidate_sha" --format json
codemetr-csharp analyze src --root "$candidate_dir" --duplication --format json
codemetr-csharp check src --root "$candidate_dir" --format json
```

## Assigned follow-up

Use the second batch's clean-snapshot comparison with
`d71a9914ed59c82bd38c5905ebe18aa9feec7987` as the immediate baseline.
Check the full type-cycle membership for the former wake-context group and
inspect the concrete FormEngine edge `FormNavigator → FocusNavigationTransitions`.
The FormEngine namespace component can remain.

Run the Speech Runtime, Behavior, Dialogs, Forms and Voice App suites. The
Speech Runtime suite includes the actual browser reporter composition,
controlled HTTP response, cancellation and repeated-report cases for VC015a.
The existing CI runs the two Chromium harnesses.
