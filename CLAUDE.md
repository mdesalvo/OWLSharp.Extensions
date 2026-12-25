# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

OWLSharp.Extensions is a set of extension libraries for [OWLSharp](https://github.com/mdesalvo/OWLSharp) that make it more convenient to model, validate and reason over ontologies in three LinkedData domains, each isolated in its own namespace/folder under `OWLSharp.Extensions/`:

- **SKOS** (`OWLSharp.Extensions.SKOS`) — controlled vocabularies / concept schemes (W3C SKOS + SKOS-XL).
- **GEO** (`OWLSharp.Extensions.GEO`) — spatial features (GeoSPARQL), backed by NetTopologySuite/ProjNet.
- **TIME** (`OWLSharp.Extensions.TIME`) — temporal features and Allen relations (OWL-TIME).

All three follow the same shape: a static `<Domain>Helper` class exposing extension methods on `OWLOntology` (declare A-BOX axioms, query/analyze), plus a `<Domain>Validator` and a `<Domain>Reasoner`, each built from a pluggable rule set. TIME also has a `THORSReasoner` for the THORS extension of OWL-TIME.

## Build & test

```bash
dotnet build -c Release
dotnet test -c Release
```

Run a single test class or method (MSTest):

```bash
dotnet test --filter "FullyQualifiedName~SKOSHelperTest"
dotnet test --filter "FullyQualifiedName~GEOHelperTest.ShouldGetDistanceBetweenFeatures"
```

The main library multi-targets `netstandard2.0;net8.0;net10.0`; the test project targets `net10.0`. CI (`.github/workflows/linux.yml`, `windows.yml`) builds Release and runs `dotnet test` on both Linux and Windows (dotnet 10) against every push to `master`; Linux also collects coverage via Codecov.

Releases go out from a version tag: pushing `vX.Y.Z` triggers `.github/workflows/nuget-publish.yml`, which checks the tag against `<Version>` in `OWLSharp.Extensions/OWLSharp.Extensions.csproj`, builds, runs the full suite and pushes `.nupkg` + `.snupkg` to nuget.org via Trusted Publishing (no API key stored in the repository). Bump `<Version>` in both csproj before tagging.

Code targeting `netstandard2.0` cannot assume `Parallel.ForEachAsync` or other net8-only APIs — validator/reasoner code guards this with `#if !NET8_0_OR_GREATER` blocks (see below).

## Architecture

### Helper classes (`<Domain>Helper.cs`)

Each helper is a `static class` of extension methods on `OWLOntology`, organized under `#region`s:

- **Helper (Initializer, Declarer[, Getter])** — `InitializeXAsync` is the consumer's opt-in: it imports the domain's T-BOX from copies embedded in the assembly (`<Domain>/Ontologies/`, `EmbeddedResource` with a fixed `LogicalName` in the csproj), never from the network. Its overload on `RDFGraph` joins the graph with the embedded files before loading the ontology, since the OWLSharp RDF loader drops the triples of undeclared terms. `DeclareX` methods inject A-BOX axioms (class assertions, object/data property assertions) for domain entities. Declare methods validate arguments and throw `OWLException` on invalid input.

### Embedded ontologies

Each helper has one `EmbeddedOntologiesLazy` field (at the end of its `Utilities` region) that parses the embedded files once per process into `(ImportIRIs, Ontology)` pairs; `InitializeXAsync` skips a pair whose import IRIs (from `RDFVocabulary.*.DEREFERENCE_URI`) are already in `ontology.Imports`, otherwise it adds the imports and the axioms flagged `IsImport`. Files that type their entities with classes of another file must be parsed as one union graph (the OWLSharp RDF loader only recognizes entities declared in the same graph): skos ∪ skos-xl, geosparql ∪ sf, time ∪ gregorian ∪ thors.

Embedded files stay byte-identical to their published source (`wgs84_pos.ttl` is our OWL 2 translation of an RDFS vocabulary), except for modifications declared in `THIRD-PARTY-NOTICES.md` (repository root, packed into the nupkg), which lists source, retrieval date, SHA-256, copyright and license of each one. Adding or refreshing an ontology means updating that file too.
- **Analyzer** — read-only query methods (`CheckHasX`, `GetX...`) that traverse the ontology's assertions/graph to answer domain questions (e.g. SKOS broader/narrower closure, GEO distance/direction/containment between features, TIME instant/interval coordinates and extents).
- **Utilities** — internal helpers backing the above (WKT/GML conversion via NTS in GEO, the transitive closure of SKOS hierarchies and matches).

Every GEO query reads geometries through one `GEOGeometryReader` (internal, nested in `GEOHelper`; the validator rules use it too), built per public call on the `OWLKnowledgeContext` of OWLSharp: it indexes the default geometries (`geo:hasDefaultGeometry` of 1.1, `geo:defaultGeometry` of 1.0) and the other geometries (`geo:hasGeometry` with the sub-properties the T-BOX gives it) by feature, `asWKT`/`asGML` by geometry, so loading every feature costs one pass over the A-BOX. A relation between features uses one geometry per feature (the default one, else the first other one), as the GeoSPARQL rewrite rules do; an unreadable geometry counts as absent with an `OWLEvents.RaiseWarning`. A feature without a readable GeoSPARQL geometry falls back to its W3C Basic Geo coordinates (`geo:lat`, `geo:long`: data assertions first, then annotations), which the reader gives as its only secondary geometry. Never read geometries assertion by assertion inside a loop over features.

Every TIME getter reads the ontology through one `TIMEOntologyReader` (private, nested in `TIMEHelper`), built per public call on the same context: it indexes each object property by individual in both directions (with its sub-properties and equivalent properties), each data property by individual, the members of each class it tests. Readers follow the OWL-TIME axioms: Allen relations count from either interval they are asserted on, an individual must be explicitly typed as the class expected (a range never types it), unreadable data counts as absent with an `OWLEvents.RaiseWarning`, coordinates are converted from the calendar they are written in, the positional uncertainty of an instant widens the interval it bounds.

GEO and TIME model entities as dedicated value types rather than raw RDF: `GEOEntity`/`GEOPoint`/`GEOLine`/`GEOArea` (`GEO/GEOEntity.cs`) wrap an NTS `Geometry` and know how to serialize themselves to WKT/GML; `TIMEInstant`/`TIMEInterval`/`TIMECoordinate`/`TIMEExtent`/`TIMEUnit` (`TIME/Abstractions/`) model temporal positions/durations across reference systems, with `TIMEConverter` doing position↔coordinate and calendar-TRS conversions.

### Validators (SKOS, TIME, GEO) and Reasoners (SKOS, TIME, THORS, GEO)

`SKOSValidator` / `TIMEValidator` / `GEOValidator` / `SKOSReasoner` / `TIMEReasoner` / `THORSReasoner` / `GEOReasoner` all share one pattern:

- A `Rules` list of an enum (`SKOSEnums.SKOSValidatorRules`, `TIMEEnums.TIMEValidatorRules`, `GEOEnums.GEOValidatorRules`, `SKOSEnums.SKOSReasonerRules`, `TIMEEnums.TIMEReasonerRules`, `TIMEEnums.THORSReasonerRules`, `GEOEnums.GEOReasonerRules`); a `Default` static instance runs every rule in the enum.
- `ApplyToOntologyAsync(ontology)` fans the selected rules out in parallel (`Parallel.ForEachAsync` on net8+, `Dasync.Collections.ParallelForEachAsync` otherwise — this is the reason for the `#if !NET8_0_OR_GREATER` guard), collects results into a per-rule dictionary, then flattens to `List<OWLIssue>` (validators) or `List<OWLInference>` (reasoner). A reasoner always merges its inferences into the ontology, as `OWLReasoner` does: `EnableIterativeReasoning` only decides whether another round follows. `SKOSReasoner` takes no options, since one round finds everything.
- Each individual rule lives in its own `internal static class` under a `RuleSet/` subfolder (`SKOS/Validator/RuleSet/`, `TIME/Validator/RuleSet/`, `GEO/Validator/RuleSet/`, `SKOS/Reasoner/RuleSet/`, `TIME/Reasoner/RuleSet/TIME/`, `TIME/Reasoner/RuleSet/THORS/`, `GEO/Reasoner/RuleSet/`), named `<Rule>AnalysisRule` (validators) or `<Rule>EntailmentRule` (reasoner), sharing the parent namespace (no extra `using` needed). SKOS validator rules on labels and notations take the `OWLOntology` and mostly evaluate `SWRLRule`s; the ones on relations and on what a concept lacks take the `OWLKnowledgeContext` and read it through `SKOSValidatorHelper`, since SWRL cannot state an absence. The 3 SKOS reasoner rules call `SKOSReasonerHelper.EntailPlainLabelsAsync`, a `SWRLRule` for the chains S55-S57 of SKOS-XL, which end on a literal and thus have no OWL 2 axiom; their inferences are annotation axioms.
- TIME rules take instead the `OWLKnowledgeContext` of OWLSharp (internal, visible to this assembly through `InternalsVisibleTo`) that `TIMEValidator` builds once per run and `TIMEReasoner` once per round: its assertions indexed by property are read once for all the rules. TIME validator rules call `TIMEValidatorHelper.CheckRelationClash`; 97 of the 99 reasoner rules call `TIMEReasonerHelper.ComposeRelationsAsync`, a join of two relations that skips the pairs the resulting relation already holds, while `EqualsEntailment` and `EqualsInverseEntailment` evaluate a `SWRLRule` and drop the equalities already asserted. The only THORS rule (`EraBoundaryBeforeEntailment`) evaluates a `SWRLRule` the same way. GEO reasoner rules work on the RCC8 relations only (the Simple Features and Egenhofer ones apply to points and lines too, where the RCC8 composition table does not hold): 27 call `GEOReasonerHelper.ComposeRelationsAsync` for the compositions with a single result, 8 call `GEOReasonerHelper.ReverseRelationAsync` for inverses and symmetries, since the GeoSPARQL T-BOX declares neither. Every reasoner rule thus returns only new assertions: the reasoner merges them without checking them against the ontology.
- GEO validator rules take the same `OWLKnowledgeContext`, built by `GEOValidator` after deduplicating the ontology. The 3 relation rules (`RCC8`, `Egenhofer`, `SimpleFeatures`) call `GEOValidatorHelper.CheckRelationClashes` with the inverses and the compatible relations of their family; clashes are errors. `GeometryValidity` and `GeometryMismatch` read the shapes through `GEOValidatorHelper.ReadGeometries`. `GeometryRelation` (a warning) compares the asserted relations with the default geometries only (the W3C position of a feature without one), through `GEOGeometryReader` and `EvaluateSpatialRelation`; RCC8 relations are compared between areas only, where each one is an Egenhofer relation.

**To add a new rule**: create the rule class in the appropriate `RuleSet/` folder following an existing sibling as a template, add the corresponding enum value to `SKOSEnums`/`TIMEEnums`/`GEOEnums` and wire a `case` for it into the `switch` in `SKOSValidator`/`TIMEValidator`/`GEOValidator`/`SKOSReasoner`/`TIMEReasoner`/`THORSReasoner`/`GEOReasoner`.

### Namespace boundary

Everything for a domain stays inside its own top-level folder/namespace (`OWLSharp.Extensions.SKOS`, `.GEO`, `.TIME`); there is no cross-domain coupling between SKOS/GEO/TIME — each maps directly to one W3C/OGC spec and depends only on `OWLSharp` (+ NetTopologySuite/ProjNet for GEO).
