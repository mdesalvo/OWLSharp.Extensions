---
title: Validating a vocabulary
permalink: /skos/validator/
tagline: The 10 checks of the SKOS validator on the new styles of WineScope
lede: The SKOS validator reads the concepts of an ontology and reports the ones that break the rules of SKOS, such as 2 preferred names in one language, a name both shown and hidden, a hierarchy that turns back on itself, 2 grapes sharing a barrel code.
---

> In the [SHACL validation](https://mdesalvo.github.io/RDFSharp/model/shacl-validation/) chapter of the RDFSharp manual an import brought `vrd:nero-2024` with 4 mistakes in 3 lines of data, and in [A bad import](https://mdesalvo.github.io/OWLSharp/validation/bad-import/) of the OWLSharp manual the validator of OWLSharp took the next one apart. Now *WineScope* sends the 2026 edition of its styles, typed by hand by an editor in a hurry. Before the sales office maps it onto *Guida ai Calici*, the SKOS validator reads it.
{: .story}

## The 10 rules

`SKOSValidator` holds a list of rules, `SKOSEnums.SKOSValidatorRules`; `SKOSValidator.Default` has all 10. `ApplyToOntologyAsync` runs them in parallel on the ontology and returns the list of `OWLIssue` they found, each with its `Severity`, `RuleName`, `Description` (what the rule wants) and `Suggestion` (which concepts to look at). Every issue of the SKOS validator is an `Error`.

| Rule | Reports a concept that | SKOS Reference |
|---|---|---|
| `PreferredLabelAnalysis` | has 2 `skos:prefLabel` in one language, or 2 `skosxl:prefLabel` whose literal forms share a language | S14 |
| `AlternativeLabelAnalysis` | has the same text as `skos:altLabel` and as `skos:prefLabel` or `skos:hiddenLabel`, or the same for the SKOS-XL labels | S13 |
| `HiddenLabelAnalysis` | has the same text as `skos:hiddenLabel` and as `skos:prefLabel` or `skos:altLabel`, or the same for the SKOS-XL labels | S13 |
| `LiteralFormAnalysis` | is a `skosxl:Label` with more than one `skosxl:literalForm` | S52 |
| `NotationAnalysis` | shares its `skos:notation` with another concept of the same scheme | section 6.5.1 |
| `HierarchyCycleAnalysis` | is broader than a concept that is broader than it (and the same with `skos:narrower` and the transitive properties) | section 8.6.8 |
| `BroaderConceptAnalysis` | is broader than a concept it is also narrower than, related to or mapped to | S27 |
| `NarrowerConceptAnalysis` | is narrower than a concept it is also broader than, related to or mapped to | S27 |
| `RelatedConceptAnalysis` | is related (`skos:related`, `skos:relatedMatch`) to a concept it is also broader, narrower or mapped to | S27 |
| `CloseOrExactMatchConceptAnalysis` | is a close or exact match of a concept it is also related to, or an exact match of one it has a broad or narrow match with | S46 |

The cycle check looks for 2 concepts broader than each other: a longer loop, A over B over C over A, is not reported. The rules read the assertions of the ontology as they are, with no reasoning first: a clash that only a reasoner would bring out stays hidden, unless the reasoner of OWLSharp runs before them, as [a loop of 3 styles](#a-loop-of-3-styles) shows.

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

The editor added a style for sparkling wines and one for sweet wines, gave the whites a second English name, the rosés an alternative name equal to their preferred one, the same code to 2 styles, filed the dessert wines under the sweet ones and the sweet ones under the dessert wines, and made the rosés both narrower than the reds and related to them:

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
    Console.WriteLine($"{issue.RuleName} | {Short(issue.Suggestion)}");
```

<div class="result" markdown="1">

```
AlternativeLabelAnalysis | SKOS concept 'ws:rose' should be adjusted to not clash on skos:altLabel and skos:prefLabel values
PreferredLabelAnalysis | SKOS concept 'ws:white' should be adjusted to not have more than one occurrence of the same language tag (EN) in skos:prefLabel values
NotationAnalysis | SKOS concepts 'ws:sparkling' and 'ws:sweet' should be adjusted to not clash on skos:Notation values
NotationAnalysis | SKOS concepts 'ws:sweet' and 'ws:sparkling' should be adjusted to not clash on skos:Notation values
BroaderConceptAnalysis | SKOS concepts 'ws:dessert' and 'ws:sweet' should be adjusted to not clash on hierarchical relations (skos:broader VS skos:narrower)
BroaderConceptAnalysis | SKOS concepts 'ws:sweet' and 'ws:dessert' should be adjusted to not clash on hierarchical relations (skos:broader VS skos:narrower)
BroaderConceptAnalysis | SKOS concepts 'ws:rose' and 'ws:red' should be adjusted to not clash on hierarchical/associative relations (skos:broader VS skos:related)
NarrowerConceptAnalysis | SKOS concepts 'ws:dessert' and 'ws:sweet' should be adjusted to not clash on hierarchical relations (skos:narrower VS skos:broader)
NarrowerConceptAnalysis | SKOS concepts 'ws:sweet' and 'ws:dessert' should be adjusted to not clash on hierarchical relations (skos:narrower VS skos:broader)
NarrowerConceptAnalysis | SKOS concepts 'ws:red' and 'ws:rose' should be adjusted to not clash on hierarchical/associative relations (skos:narrower VS skos:related)
RelatedConceptAnalysis | SKOS concepts 'ws:rose' and 'ws:red' should be adjusted to not clash on associative VS hierarchical relations (skos:related VS skos:broader)
RelatedConceptAnalysis | SKOS concepts 'ws:red' and 'ws:rose' should be adjusted to not clash on associative VS hierarchical relations (skos:related VS skos:narrower)
HierarchyCycleAnalysis | SKOS concepts 'ws:dessert' and 'ws:sweet' should be adjusted to not clash on hierarchical cycle (skos:broader)
HierarchyCycleAnalysis | SKOS concepts 'ws:sweet' and 'ws:dessert' should be adjusted to not clash on hierarchical cycle (skos:broader)
HierarchyCycleAnalysis | SKOS concepts 'ws:dessert' and 'ws:sweet' should be adjusted to not clash on hierarchical cycle (skos:narrower)
HierarchyCycleAnalysis | SKOS concepts 'ws:sweet' and 'ws:dessert' should be adjusted to not clash on hierarchical cycle (skos:narrower)
```

</div>

## Reading the report

Every mistake of the editor is there.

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

## A loop of 3 styles

Before the mapping *WineScope* sends one more style for fortified wines and files it between the 2 it had: the sweet wines under the fortified ones, the fortified ones under the dessert wines. The dessert wines are still under the sweet ones, so the 3 styles go round in a loop, which the cycle check, looking at 2 concepts at a time, does not see. The reasoner of OWLSharp does: it turns the plain links into chains of `skos:broaderTransitive` (S22, S24); on a loop every style ends up above the other 2.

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
BroaderConceptAnalysis: 6
NarrowerConceptAnalysis: 6
HierarchyCycleAnalysis: 12
```

</div>

Without the reasoner the loop passes. With it each of the 3 styles is above and below the other 2: the cycle check reports every pair in both directions, on `skos:broaderTransitive` and on `skos:narrowerTransitive`; the hierarchy checks report the same pairs as broader and narrower at once. The office runs the reasoner before the validator on every edition that comes from outside: with one pass more no loop goes unseen, however long it is.
