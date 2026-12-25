---
title: Validating a vocabulary
permalink: /skos/validator/
tagline: The 14 checks of the SKOS validator on the new styles of WineScope
lede: The SKOS validator reads the concepts of an ontology and reports the ones that break the rules of SKOS, such as 2 preferred names in one language or a name both shown and hidden. It warns about what SKOS allows but a vocabulary rarely means, such as a hierarchy that turns back on itself, 2 grapes sharing a barrel code or a style with no name.
---

> In the [SHACL validation](https://mdesalvo.github.io/RDFSharp/model/shacl-validation/) chapter of the RDFSharp manual an import brought `vrd:nero-2024` with 4 mistakes in 3 lines of data; in [A bad import](https://mdesalvo.github.io/OWLSharp/validation/bad-import/) of the OWLSharp manual the validator of OWLSharp took the next one apart. Now *WineScope* sends the 2026 edition of its styles, typed by hand by an editor in a hurry. Before the sales office maps it onto *Guida ai Calici*, the SKOS validator reads it.
{: .story}

## The 14 rules

`SKOSValidator` holds a list of rules, `SKOSEnums.SKOSValidatorRules`; `SKOSValidator.Default` has all 14. `ApplyToOntologyAsync` runs them in parallel on the ontology and returns the list of `OWLIssue` they found, each with its `Severity`, `RuleName`, `Description` (what the rule wants) and `Suggestion` (which concepts to look at). An issue is an `Error` when the concepts break an integrity condition of SKOS, a `Warning` when SKOS allows what they do but a vocabulary rarely means it.

| Rule | Reports a concept that | Severity | SKOS Reference |
|---|---|---|---|
| `PreferredLabelAnalysis` | has 2 `skos:prefLabel` in one language or 2 `skosxl:prefLabel` whose literal forms share a language | `Error` | S14 |
| `AlternativeLabelAnalysis` | has the same text as `skos:altLabel` and as `skos:prefLabel` or `skos:hiddenLabel` (the SKOS-XL labels as well) | `Error` | S13 |
| `HiddenLabelAnalysis` | has the same text as `skos:hiddenLabel` and as `skos:prefLabel` or `skos:altLabel` (the SKOS-XL labels as well) | `Error` | S13 |
| `LiteralFormAnalysis` | is a `skosxl:Label` with more than one `skosxl:literalForm` | `Error` | S52 |
| `NotationAnalysis` | shares its `skos:notation` with another concept of the same scheme | `Warning` | section 6.5.3 |
| `HierarchyCycleAnalysis` | is broader than a concept that is broader than it, through `skos:broader`, `skos:broaderTransitive` or `skos:broadMatch` | `Warning` | section 8.6.8 |
| `BroaderConceptAnalysis` | is broader than a concept it is also narrower than, related to or mapped to | `Error` when related, `Warning` otherwise | S27 |
| `NarrowerConceptAnalysis` | is narrower than a concept it is also broader than, related to or mapped to | `Error` when related, `Warning` otherwise | S27 |
| `RelatedConceptAnalysis` | is related (`skos:related`, `skos:relatedMatch`) to a concept it is also broader, narrower or mapped to | `Error` when broader, narrower or a `skos:relatedMatch` beside an exact match, `Warning` otherwise | S27, S46 |
| `CloseOrExactMatchConceptAnalysis` | is a close or exact match of a concept it is also related to or an exact match of one it has a broad or narrow match with | `Error` for an exact match beside a broad, narrow or related match, `Warning` otherwise | S46 |
| `MissingPreferredLabelAnalysis` | has neither a `skos:prefLabel` nor a `skosxl:prefLabel` with a literal form | `Warning` | section 5.6.4 |
| `IsolatedConceptAnalysis` | is in no scheme and in no collection and has no relation with another concept | `Warning` | |
| `TopConceptAnalysis` | is a top concept of a scheme and has a broader concept in the same scheme | `Warning` | section 4.6.3 |
| `SchemeMappingAnalysis` | has a mapping relation with a concept of its own scheme | `Warning` | section 10.6.1 |

The first 10 rules look for what contradicts itself, the last 4 for what is missing or out of place. What a concept lacks is looked for under all its names: `dbr:Sangiovese`, which is `owl:sameAs` `vrd:sangiovese`, needs no label of its own.

The rules read each relation with its inverse and its symmetry, as the getters of `SKOSHelper` do: a clash is found whichever of the 2 concepts its links are asserted on. Each rule reports each pair of concepts once. They follow `skos:broaderTransitive`, `skos:narrowerTransitive` and `skos:exactMatch` to the end of their chains, so the cycle check sees a loop of any length written with `skos:broaderTransitive`. A loop of plain `skos:broader` links, A over B over C over A, is not reported: SKOS makes a chain of them transitive only through `skos:broaderTransitive` (S22, S24). The rules do no reasoning of their own: a clash that only a reasoner would bring out stays hidden, unless the reasoner of OWLSharp runs before them, as [a loop of 3 styles](#a-loop-of-3-styles) shows. In the same way the [SKOS reasoner]({{ '/skos/labels/#a-brunello-at-the-counter' | relative_url }}) brings out the clashes between a SKOS-XL label and a plain one.

```csharp
using OWLSharp;
using OWLSharp.Ontology;
using OWLSharp.Validator;
using OWLSharp.Reasoner;
using OWLSharp.Extensions.SKOS;
using RDFSharp.Model;

OWLOntology vallerosa = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa-linked.owx");
await vallerosa.InitializeSKOSAsync();

List<OWLIssue> issues = await SKOSValidator.Default.ApplyToOntologyAsync(vallerosa);
Console.WriteLine($"{issues.Count} issues");
```

<div class="result" markdown="1">

```
0 issues
```

</div>

The 5 schemes of the file pass every check.

## The 2026 styles of WineScope

The editor added a style for sparkling wines and one for sweet wines, gave the whites a second English name, the rosés an alternative name equal to their preferred one, the same code to 2 styles, filed the dessert wines under the sweet ones and the sweet ones under the dessert wines; last, it made the rosés both narrower than the reds and related to them:

```csharp
RDFNamespace ws = new RDFNamespace("ws", "https://winescope.example/styles/");

OWLNamedIndividual styles = new RDFResource(ws + "styles").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual redWines = new RDFResource(ws + "red").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual whiteWines = new RDFResource(ws + "white").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual roseWines = new RDFResource(ws + "rose").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual dessertWines = new RDFResource(ws + "dessert").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual sparklingWines = new RDFResource(ws + "sparkling").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual sweetWines = new RDFResource(ws + "sweet").ToEntity<OWLNamedIndividual>();

OWLAnnotationProperty prefLabel = RDFVocabulary.SKOS.PREF_LABEL.ToEntity<OWLAnnotationProperty>();
OWLAnnotationProperty altLabel = RDFVocabulary.SKOS.ALT_LABEL.ToEntity<OWLAnnotationProperty>();

OWLLiteral styleCode = new OWLLiteral(new RDFTypedLiteral("SP", RDFModelEnums.RDFDatatypes.XSD_STRING));

vallerosa.DeclareConcept(sparklingWines, new[] { new OWLLiteral(new RDFPlainLiteral("Sparkling wines", "en")) }, styles);
vallerosa.DeclareConcept(sweetWines, new[] { new OWLLiteral(new RDFPlainLiteral("Sweet wines", "en")) }, styles);
vallerosa.DeclareAnnotationAxiom(new OWLAnnotationAssertion(prefLabel, whiteWines.GetIRI(), new OWLLiteral(new RDFPlainLiteral("Whites", "en"))));
vallerosa.DeclareAnnotationAxiom(new OWLAnnotationAssertion(altLabel, roseWines.GetIRI(), new OWLLiteral(new RDFPlainLiteral("Rosé wines", "en"))));
vallerosa.DeclareNotation(sparklingWines, styleCode);
vallerosa.DeclareNotation(sweetWines, styleCode);
vallerosa.DeclareBroaderConcept(dessertWines, sweetWines);
vallerosa.DeclareBroaderConcept(sweetWines, dessertWines);
vallerosa.DeclareBroaderConcept(roseWines, redWines);
vallerosa.DeclareRelatedConcept(roseWines, redWines);
```

`DeclareConcept` checks the language of the labels it is given, not of those already there, so "Whites" goes in without complaint. The validator sees everything:

```csharp
string Short(string text) => text.Replace(ws.ToString(), "ws:");

issues = await SKOSValidator.Default.ApplyToOntologyAsync(vallerosa);
foreach (OWLIssue issue in issues)
    Console.WriteLine($"{issue.Severity} | {issue.RuleName} | {Short(issue.Suggestion)}");
```

<div class="result" markdown="1">

```
Error | AlternativeLabelAnalysis | SKOS concept 'ws:rose' should be adjusted to not clash on skos:altLabel and skos:prefLabel values
Error | PreferredLabelAnalysis | SKOS concept 'ws:white' should be adjusted to not have more than one occurrence of the same language tag (EN) in skos:prefLabel values
Warning | NotationAnalysis | SKOS concepts 'ws:sparkling' and 'ws:sweet' should be adjusted to not clash on skos:Notation values
Warning | NotationAnalysis | SKOS concepts 'ws:sweet' and 'ws:sparkling' should be adjusted to not clash on skos:Notation values
Warning | BroaderConceptAnalysis | SKOS concepts 'ws:dessert' and 'ws:sweet' should be adjusted to not clash on hierarchical relations (skos:broader VS skos:narrower)
Error | BroaderConceptAnalysis | SKOS concepts 'ws:rose' and 'ws:red' should be adjusted to not clash on hierarchical/associative relations (skos:broader VS skos:related)
Warning | NarrowerConceptAnalysis | SKOS concepts 'ws:sweet' and 'ws:dessert' should be adjusted to not clash on hierarchical relations (skos:narrower VS skos:broader)
Error | NarrowerConceptAnalysis | SKOS concepts 'ws:red' and 'ws:rose' should be adjusted to not clash on hierarchical/associative relations (skos:narrower VS skos:related)
Error | RelatedConceptAnalysis | SKOS concepts 'ws:rose' and 'ws:red' should be adjusted to not clash on associative VS hierarchical relations (skos:related VS skos:broader)
Warning | HierarchyCycleAnalysis | SKOS concepts 'ws:dessert' and 'ws:sweet' should be adjusted to not clash on hierarchical cycle (skos:broader)
```

</div>

## Reading the report

Every mistake of the editor is there, once for each rule that covers it. The 5 errors break SKOS: the whites have 2 English names, the rosés have the same name as preferred and as alternative, the rosés are both under the reds and related to them (S27), which 3 rules see each from its own side. The 5 warnings are what SKOS allows but no style guide means: the dessert and the sweet wines filed under each other, 2 styles sharing a code, which the notation check names from either style. The office sends the errors back at once and asks *WineScope* about the warnings.

## Fixing the styles

The office sends the report back to *WineScope*. The editor drops the second English name of the whites, the alternative name of the rosés and the code of the sweet wines, keeps the dessert wines under the sweet ones and makes the rosés a style of their own. The removals go through `RemoveAll`, since no helper takes an axiom away:

```csharp
OWLDataProperty notation = RDFVocabulary.SKOS.NOTATION.ToEntity<OWLDataProperty>();
OWLObjectProperty broader = RDFVocabulary.SKOS.BROADER.ToEntity<OWLObjectProperty>();
OWLObjectProperty narrower = RDFVocabulary.SKOS.NARROWER.ToEntity<OWLObjectProperty>();
OWLObjectProperty related = RDFVocabulary.SKOS.RELATED.ToEntity<OWLObjectProperty>();

bool Links(OWLAxiom axiom, OWLObjectProperty property, OWLNamedIndividual from, OWLNamedIndividual to)
    => axiom is OWLObjectPropertyAssertion assertion
        && assertion.ObjectPropertyExpression.GetIRI().Equals(property.GetIRI())
        && assertion.SourceIndividualExpression.GetIRI().Equals(from.GetIRI())
        && assertion.TargetIndividualExpression.GetIRI().Equals(to.GetIRI());

vallerosa.AnnotationAxioms.RemoveAll(axiom => axiom is OWLAnnotationAssertion annotation
    && ((annotation.SubjectIRI.Equals(whiteWines.GetIRI().ToString()) && annotation.ValueLiteral?.Value == "Whites")
        || (annotation.SubjectIRI.Equals(roseWines.GetIRI().ToString()) && annotation.AnnotationProperty.GetIRI().Equals(altLabel.GetIRI()))));
vallerosa.AssertionAxioms.RemoveAll(axiom =>
    (axiom is OWLDataPropertyAssertion code && code.DataProperty.GetIRI().Equals(notation.GetIRI()) && code.IndividualExpression.GetIRI().Equals(sweetWines.GetIRI()))
    || Links(axiom, broader, sweetWines, dessertWines) || Links(axiom, narrower, dessertWines, sweetWines)
    || Links(axiom, broader, roseWines, redWines) || Links(axiom, narrower, redWines, roseWines)
    || Links(axiom, related, roseWines, redWines) || Links(axiom, related, redWines, roseWines));

issues = await SKOSValidator.Default.ApplyToOntologyAsync(vallerosa);
Console.WriteLine($"{issues.Count} issues");
```

<div class="result" markdown="1">

```
0 issues
```

</div>

Each helper wrote 2 assertions, the link and its inverse or symmetric half, so each fix removes 2. The styles of 2026 can now be mapped onto *Guida ai Calici*, as [Mappings and collections]({{ '/skos/mappings/' | relative_url }}) did with those of 2025.

## The style nobody can find

A week later the editor writes again: *WineScope* has a new style for orange wines, its website now opens on the dessert wines and readers who like the whites should be shown the sparkling wines too. Nothing contradicts anything, yet the sales office cannot find the orange wines anywhere.

```csharp
OWLNamedIndividual orangeWines = new RDFResource(ws + "orange").ToEntity<OWLNamedIndividual>();
OWLObjectProperty hasTopConcept = RDFVocabulary.SKOS.HAS_TOP_CONCEPT.ToEntity<OWLObjectProperty>();

vallerosa.DeclareConcept(orangeWines);
vallerosa.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(hasTopConcept, styles, dessertWines));
vallerosa.DeclareMappingConcept(whiteWines, sparklingWines, SKOSEnums.SKOSMappingRelation.RelatedMatch);

issues = await SKOSValidator.Default.ApplyToOntologyAsync(vallerosa);
foreach (OWLIssue issue in issues)
    Console.WriteLine($"{issue.Severity} | {issue.RuleName} | {Short(issue.Suggestion)}");
```

<div class="result" markdown="1">

```
Warning | MissingPreferredLabelAnalysis | SKOS concept 'ws:orange' should be given a preferred label
Warning | IsolatedConceptAnalysis | SKOS concept 'ws:orange' should be in a scheme, in a collection or linked to another concept
Warning | TopConceptAnalysis | SKOS concept 'ws:dessert' should not be a top concept of scheme 'ws:styles', since it has a broader concept there
Warning | SchemeMappingAnalysis | SKOS concepts 'ws:white' and 'ws:sparkling' of scheme 'ws:styles' should be linked by skos:broader, skos:narrower or skos:related instead of a mapping relation
```

</div>

The orange wines have no name and no shelf: they are in the file, but no list prints them and no walk from the scheme reaches them. The dessert wines cannot be on top, since the editor filed them under the sweet ones. The whites and the sparkling wines are 2 styles of the same guide, while a mapping links the styles of 2 guides: between them the relation is `skos:related`. SKOS allows all of it, so all 4 are warnings.

The editor gives the orange wines a name and a scheme, takes the dessert wines off the top and relates the 2 styles:

```csharp
OWLObjectProperty relatedMatch = RDFVocabulary.SKOS.RELATED_MATCH.ToEntity<OWLObjectProperty>();

vallerosa.AssertionAxioms.RemoveAll(axiom => Links(axiom, hasTopConcept, styles, dessertWines)
    || Links(axiom, relatedMatch, whiteWines, sparklingWines) || Links(axiom, relatedMatch, sparklingWines, whiteWines));

vallerosa.DeclareConcept(orangeWines, new[] { new OWLLiteral(new RDFPlainLiteral("Orange wines", "en")) }, styles);
vallerosa.DeclareRelatedConcept(whiteWines, sparklingWines);

issues = await SKOSValidator.Default.ApplyToOntologyAsync(vallerosa);
Console.WriteLine($"{issues.Count} issues");
```

<div class="result" markdown="1">

```
0 issues
```

</div>

## A loop of 3 styles

Before the mapping *WineScope* sends one more style for fortified wines and files it between the 2 it had: the sweet wines under the fortified ones, the fortified ones under the dessert wines. The dessert wines are still under the sweet ones, so the 3 styles go round in a loop, which the cycle check does not see: it follows `skos:broaderTransitive` to the end, but plain `skos:broader` links make no chain of it. The reasoner of OWLSharp does: it turns the plain links into chains of `skos:broaderTransitive` (S22, S24); on a loop every style ends up above the other 2.

```csharp
OWLNamedIndividual fortifiedWines = new RDFResource(ws + "fortified").ToEntity<OWLNamedIndividual>();

vallerosa.DeclareConcept(fortifiedWines, new[] { new OWLLiteral(new RDFPlainLiteral("Fortified wines", "en")) }, styles);
vallerosa.DeclareBroaderConcept(sweetWines, fortifiedWines);
vallerosa.DeclareBroaderConcept(fortifiedWines, dessertWines);

issues = await SKOSValidator.Default.ApplyToOntologyAsync(vallerosa);
Console.WriteLine($"{issues.Count} issues");

await OWLReasoner.Default.ApplyToOntologyAsync(vallerosa);

issues = await SKOSValidator.Default.ApplyToOntologyAsync(vallerosa);
foreach (IGrouping<string, OWLIssue> rule in issues.GroupBy(issue => issue.RuleName))
    Console.WriteLine($"{rule.Key}: {rule.Count()}");
```

<div class="result" markdown="1">

```
0 issues
BroaderConceptAnalysis: 3
NarrowerConceptAnalysis: 3
HierarchyCycleAnalysis: 3
```

</div>

Without the reasoner the loop passes. With it each of the 3 styles is above and below the other 2 through `skos:broaderTransitive`: the cycle check reports each of the 3 pairs once, as the 2 hierarchy checks do from their own side, all of them warnings, since SKOS does not forbid a loop. The office runs the reasoner before the validator on every edition that comes from outside: with one pass more no loop goes unseen, however long it is.
