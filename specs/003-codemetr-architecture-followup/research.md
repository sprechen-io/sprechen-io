# Baseline research

Codemetr.CSharp 0.6.0 on `5a9995b343f4a0d1523408ab98a33437bdce8462` measured 4,765 C# files, zero standard findings, 38 cyclic type groups and 12,884 duplicated code lines. The ten-type gRPC strongly connected component and the Forms navigation pair are the two scoped cycles. Use the source graph for resolved static type references. Project and runtime behavior are covered by the existing build and tests.

- The URL builder reads only application and language from the model. Passing those two values and the requested form isolates URL construction and helps keep study identifiers out of the query.
- Both picker factories duplicate validation, trimming and result assignment. Their distinct enum values are the input to the common path. The public methods remain the call sites' named operations.
- Eight gRPC helpers refer to the facade for `ILogger<SpeechGrpcService>`. A service-owned singleton holder forwards the configured logger. Resolving the generic logger centrally preserves the existing category and filters without a string key or a second registration scheme.

## Verification result

The characterization run on the baseline passed seven cases. The candidate passed the complete Forms Tests (343), Service Tests (157) and Voice Assistant Dialogs Tests (4,953) suites in Release.

| Full-source measurement at 50 tokens | Before | Candidate |
| --- | ---: | ---: |
| Standard findings | 0 | 0 |
| Syntax errors | 0 | 0 |
| Cyclic type groups | 38 | 36 |
| Largest cyclic type group | 10 | 9 |
| Duplicated code lines | 12884 | 12864 |

The removed groups are the Forms navigation pair and the ten-type gRPC group. The comparison reports no newly cyclic or expanded group. Nine new cross-namespace type edges lie within already observed namespace pairs. The source fingerprint for measured candidate code is `2d30964a3261df39605a2f54dcf9ab1b4949edc6d5d8881cfbaf066b6ee00466`.
