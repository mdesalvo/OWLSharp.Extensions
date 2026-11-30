---
title: Temporal validation
permalink: /time/validator/
tagline: 2 relations that cannot both hold
lede: An interval cannot meet another and also be before it, nor meet it from both sides. The temporal validator finds the pairs of intervals or instants that the ontology relates in 2 ways that exclude each other.
---

> In [Validating a vocabulary]({{ '/skos/validator/' | relative_url }}) an editor of *WineScope* in a hurry gave the SKOS validator its work. Now it is the turn of the website of the cooperative: a student on an internship types the steps of the Vin Santo into the ontology from the cellar book of Le Crete. The student reads them wrong twice.
{: .story}

## The 19 rules

`TIMEValidator` holds a list of rules, `TIMEEnums.TIMEValidatorRules`; `TIMEValidator.Default` has all 19, while `AddRule` builds a validator with only the ones you choose. `ApplyToOntologyAsync` runs them in parallel and returns the list of `OWLIssue` they found, each with its `Severity`, always `Error`, its `RuleName`, a `Description` that names the 2 relations in clash and a `Suggestion` that names the 2 intervals or instants.

There is one rule per relation. Each takes every pair related by that relation and reports it when the same pair, in the same order, is also related by a relation that excludes it; when the 2 relations are the same, the rule looks for the pair in the opposite order.

| Rule | Relation |
|---|---|
| `InstantAfterAnalysis`, `InstantBeforeAnalysis` | `time:after`, `time:before` between instants |
| `IntervalAfterAnalysis`, `IntervalBeforeAnalysis` | `time:intervalAfter`, `time:intervalBefore` |
| `IntervalMeetsAnalysis`, `IntervalMetByAnalysis` | `time:intervalMeets`, `time:intervalMetBy` |
| `IntervalOverlapsAnalysis`, `IntervalOverlappedByAnalysis` | `time:intervalOverlaps`, `time:intervalOverlappedBy` |
| `IntervalStartsAnalysis`, `IntervalStartedByAnalysis` | `time:intervalStarts`, `time:intervalStartedBy` |
| `IntervalDuringAnalysis`, `IntervalContainsAnalysis` | `time:intervalDuring`, `time:intervalContains` |
| `IntervalFinishesAnalysis`, `IntervalFinishedByAnalysis` | `time:intervalFinishes`, `time:intervalFinishedBy` |
| `IntervalEqualsAnalysis` | `time:intervalEquals` |
| `IntervalInAnalysis`, `IntervalHasInsideAnalysis` | `time:intervalIn`, `time:hasInside` |
| `IntervalDisjointAnalysis`, `IntervalNotDisjointAnalysis` | `time:intervalDisjoint`, `time:notDisjoint` |

`IntervalMeetsAnalysis`, for one, reports a pair that meets and is also before, after, during, equal or in any other of the 16 relations. It also reports 2 intervals that meet each other both ways. A clash between 2 relations is seen by the rules of both, so it comes twice, once from each side.

As the [reasoner]({{ '/time/reasoner/' | relative_url }}), the validator reads the relations the ontology asserts, never the dates: an interval that meets another on paper and ends a week before it on the calendar is not reported.

```csharp
using OWLSharp;
using OWLSharp.Ontology;
using OWLSharp.Validator;
using OWLSharp.Extensions.TIME;
using RDFSharp.Model;

OWLOntology vallerosa = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa-linked.owx");
await vallerosa.InitializeTIMEAsync();

RDFNamespace vrd = new RDFNamespace("vrd", "https://vallerosa.example/id/");

List<OWLIssue> issues = await TIMEValidator.Default.ApplyToOntologyAsync(vallerosa);
Console.WriteLine($"{TIMEValidator.Default.Rules.Count} rules, {issues.Count} issues");
```

<div class="result" markdown="1">

```
19 rules, 0 issues
```

</div>

The file has no relation between intervals, so there is nothing to clash.

## The steps of the Vin Santo, typed by hand

The student writes that the harvest meets the drying and, to be safe, also that it is before it; that the drying meets the cask ageing and the cask ageing meets the drying; that the harvest is after the ageing, reading a line of the book upside down:

```csharp
OWLNamedIndividual vinSantoHarvest = new RDFResource(vrd + "vinsanto-2015-harvest").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual vinSantoDrying = new RDFResource(vrd + "vinsanto-2015-drying").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual vinSantoAgeing = new RDFResource(vrd + "vinsanto-2015-ageing").ToEntity<OWLNamedIndividual>();

OWLObjectProperty intervalMeets = RDFVocabulary.TIME.INTERVAL_MEETS.ToEntity<OWLObjectProperty>();
OWLObjectProperty intervalBefore = RDFVocabulary.TIME.INTERVAL_BEFORE.ToEntity<OWLObjectProperty>();
OWLObjectProperty intervalAfter = RDFVocabulary.TIME.INTERVAL_AFTER.ToEntity<OWLObjectProperty>();

vallerosa.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(intervalMeets, vinSantoHarvest, vinSantoDrying));
vallerosa.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(intervalBefore, vinSantoHarvest, vinSantoDrying));
vallerosa.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(intervalMeets, vinSantoDrying, vinSantoAgeing));
vallerosa.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(intervalMeets, vinSantoAgeing, vinSantoDrying));
vallerosa.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(intervalAfter, vinSantoHarvest, vinSantoAgeing));

foreach (OWLIssue issue in await TIMEValidator.Default.ApplyToOntologyAsync(vallerosa))
    Console.WriteLine($"{issue.RuleName} | {issue.Description}");
```

<div class="result" markdown="1">

```
IntervalBeforeAnalysis | There should not be OWL-TIME intervals having a clash in temporal relations (time:intervalBefore VS time:intervalMeets)
IntervalMeetsAnalysis | There should not be OWL-TIME intervals having a clash in temporal relations (time:intervalMeets VS time:intervalBefore)
IntervalMeetsAnalysis | There should not be OWL-TIME intervals having a clash in temporal relations (time:intervalMeets VS time:intervalMeets)
IntervalMeetsAnalysis | There should not be OWL-TIME intervals having a clash in temporal relations (time:intervalMeets VS time:intervalMeets)
```

</div>

To be before is to end with a gap, to meet is to end with none: the 2 cannot both hold. The "to be safe" is a mistake. The drying and the ageing meeting each other both ways would make each end where the other begins. The third mistake does not show: the harvest after the ageing clashes with nothing the ontology says.

## Reason first, then validate

The ontology does not say that the harvest is before the ageing; it follows from the harvest meeting the drying and the drying meeting the ageing. The reasoner writes it; the validator, run after it, finds the clash:

```csharp
await TIMEReasoner.Default.ApplyToOntologyAsync(vallerosa);

foreach (OWLIssue issue in await TIMEValidator.Default.ApplyToOntologyAsync(vallerosa))
    if (issue.RuleName == nameof(TIMEEnums.TIMEValidatorRules.IntervalAfterAnalysis))
        Console.WriteLine(issue.Suggestion);
```

<div class="result" markdown="1">

```
TIME intervals 'https://vallerosa.example/id/vinsanto-2015-harvest' and 'https://vallerosa.example/id/vinsanto-2015-ageing' should be adjusted to not clash on temporal relations (time:intervalAfter VS time:intervalBefore)
```

</div>

The reasoner of the default options adds its inferences to the ontology, so the validator reads them as if they were asserted. The student takes the 3 wrong assertions out of `AssertionAxioms` before the next run, together with the inferences that came from them. The [Space]({{ '/geo/' | relative_url }}) chapters leave time for the map: where the vineyards lie and how far the shops are.
