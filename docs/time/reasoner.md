---
title: Temporal reasoning
permalink: /time/reasoner/
tagline: What follows from one season after another
lede: If the harvest meets the drying and the drying meets the ageing, the harvest is before the ageing. Nobody needs to write that down. The temporal reasoner deduces the relations between intervals that follow from the ones the ontology states, with 99 rules taken from the composition table of Allen.
---

> In [The reasoner](https://mdesalvo.github.io/OWLSharp/reasoning/reasoner/) of the OWLSharp manual the reasoner wrote down what the axioms of the cooperative implied and nobody had said. The winemaker of Le Crete keeps the cellar book of the Vin Santo as a sequence, each step starting the day the one before ends. The winemaker wants the ontology to answer for the steps that are not next to each other.
{: .story}

## 99 rules on the relations

`TIMEReasoner` holds a list of rules, `TIMEEnums.TIMEReasonerRules`; `TIMEReasoner.Default` has all 99, while `AddRule` builds a reasoner with only the ones you choose. `ApplyToOntologyAsync` runs them in parallel and returns the list of `OWLInference` they found, each with its `Axiom` (an object property assertion between 2 intervals) and the `RuleName` that found it.

Almost every rule composes 2 relations. Its name says which: `MeetsMeetsEntailment` reads 2 intervals that meet a third one in a chain and deduces the relation between the first and the last.

| Rule | If | Then |
|---|---|---|
| `MeetsMeetsEntailment` | `a` meets `b`, `b` meets `c` | `a` is before `c` |
| `BeforeMeetsEntailment` | `a` is before `b`, `b` meets `c` | `a` is before `c` |
| `BeforeTransitiveEntailment` | `a` is before `b`, `b` is before `c` | `a` is before `c` |
| `DuringTransitiveEntailment` | `a` is during `b`, `b` is during `c` | `a` is during `c` |
| `MeetsStartsEntailment` | `a` meets `b`, `b` starts `c` | `a` meets `c` |
| `EqualsEntailment` | `a` starts `b` and finishes it | `a` equals `b` |

The 3 intervals of a composition must be distinct. Each name is in the enum, with its rule in the documentation comment of the value; the `RuleName` of an inference spells it as the class that runs it, `TIMEMeetsMeetsEntailmentRule` for `MeetsMeetsEntailment`.

The reasoner works on the relations the ontology asserts, never on the dates: 2 intervals with a beginning and an end but no relation between them give it nothing. The relations that hold on the dates are the business of `TIMEIntervalHelper`, in [Allen relations]({{ '/time/allen-relations/' | relative_url }}); the reasoner deduces from the relations someone wrote, with or without dates. It writes no inverse either: from `a` meets `b` it does not deduce that `b` is met by `a`.

```csharp
using OWLSharp;
using OWLSharp.Ontology;
using OWLSharp.Reasoner;
using OWLSharp.Extensions.TIME;
using RDFSharp.Model;

OWLOntology vallerosa = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa-linked.owx");
await vallerosa.InitializeTIMEAsync();

RDFNamespace vrd = new RDFNamespace("vrd", "https://vallerosa.example/id/");

List<OWLInference> fromTheFile = await TIMEReasoner.Default.ApplyToOntologyAsync(vallerosa);
Console.WriteLine($"{TIMEReasoner.Default.Rules.Count} rules, {fromTheFile.Count} inferences");
```

<div class="result" markdown="1">

```
99 rules, 0 inferences
```

</div>

The file gives every interval its dates and no relation, so there is nothing to deduce.

## The cellar book of the Vin Santo

The cellar book says that the harvest meets the drying, the drying meets the cask ageing, the cask ageing meets the rest in bottle of the [previous chapter]({{ '/time/allen-relations/' | relative_url }}). 3 assertions of `time:intervalMeets`:

<div class="pair" markdown="1">

```manchester
Individual: vrd:vinsanto-2015-harvest
    Facts: time:intervalMeets vrd:vinsanto-2015-drying
Individual: vrd:vinsanto-2015-drying
    Facts: time:intervalMeets vrd:vinsanto-2015-ageing
Individual: vrd:vinsanto-2015-ageing
    Facts: time:intervalMeets vrd:vinsanto-2015-bottle-rest
```

```functional
ObjectPropertyAssertion( time:intervalMeets vrd:vinsanto-2015-harvest vrd:vinsanto-2015-drying )
ObjectPropertyAssertion( time:intervalMeets vrd:vinsanto-2015-drying vrd:vinsanto-2015-ageing )
ObjectPropertyAssertion( time:intervalMeets vrd:vinsanto-2015-ageing vrd:vinsanto-2015-bottle-rest )
```

```xml
<ObjectPropertyAssertion>
  <ObjectProperty IRI="http://www.w3.org/2006/time#intervalMeets" />
  <NamedIndividual IRI="https://vallerosa.example/id/vinsanto-2015-harvest" />
  <NamedIndividual IRI="https://vallerosa.example/id/vinsanto-2015-drying" />
</ObjectPropertyAssertion>
<ObjectPropertyAssertion>
  <ObjectProperty IRI="http://www.w3.org/2006/time#intervalMeets" />
  <NamedIndividual IRI="https://vallerosa.example/id/vinsanto-2015-drying" />
  <NamedIndividual IRI="https://vallerosa.example/id/vinsanto-2015-ageing" />
</ObjectPropertyAssertion>
<ObjectPropertyAssertion>
  <ObjectProperty IRI="http://www.w3.org/2006/time#intervalMeets" />
  <NamedIndividual IRI="https://vallerosa.example/id/vinsanto-2015-ageing" />
  <NamedIndividual IRI="https://vallerosa.example/id/vinsanto-2015-bottle-rest" />
</ObjectPropertyAssertion>
```

```csharp
OWLNamedIndividual vinSantoHarvest = new RDFResource(vrd + "vinsanto-2015-harvest").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual vinSantoDrying = new RDFResource(vrd + "vinsanto-2015-drying").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual vinSantoAgeing = new RDFResource(vrd + "vinsanto-2015-ageing").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual vinSantoBottleRest = new RDFResource(vrd + "vinsanto-2015-bottle-rest").ToEntity<OWLNamedIndividual>();

OWLObjectProperty intervalMeets = RDFVocabulary.TIME.INTERVAL_MEETS.ToEntity<OWLObjectProperty>();

vallerosa.DeclareEntity(vinSantoBottleRest);
vallerosa.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(intervalMeets, vinSantoHarvest, vinSantoDrying));
vallerosa.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(intervalMeets, vinSantoDrying, vinSantoAgeing));
vallerosa.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(intervalMeets, vinSantoAgeing, vinSantoBottleRest));
```

</div>

The rest in bottle has no date here at all. It needs none:

```csharp
int assertionsBefore = vallerosa.AssertionAxioms.Count;
List<OWLInference> inferences = await TIMEReasoner.Default.ApplyToOntologyAsync(vallerosa);

foreach (OWLInference inference in inferences)
{
    OWLObjectPropertyAssertion relation = (OWLObjectPropertyAssertion)inference.Axiom;
    Console.WriteLine($"{relation.SourceIndividualExpression.GetIRI()} | {relation.ObjectPropertyExpression.GetIRI()} | {relation.TargetIndividualExpression.GetIRI()} | {inference.RuleName}");
}
Console.WriteLine($"{vallerosa.AssertionAxioms.Count - assertionsBefore} assertions added to the ontology");
```

<div class="result" markdown="1">

```
https://vallerosa.example/id/vinsanto-2015-harvest | http://www.w3.org/2006/time#intervalBefore | https://vallerosa.example/id/vinsanto-2015-ageing | TIMEMeetsMeetsEntailmentRule
https://vallerosa.example/id/vinsanto-2015-drying | http://www.w3.org/2006/time#intervalBefore | https://vallerosa.example/id/vinsanto-2015-bottle-rest | TIMEMeetsMeetsEntailmentRule
https://vallerosa.example/id/vinsanto-2015-harvest | http://www.w3.org/2006/time#intervalBefore | https://vallerosa.example/id/vinsanto-2015-bottle-rest | TIMEBeforeMeetsEntailmentRule
3 assertions added to the ontology
```

</div>

The harvest is before the ageing, the drying before the rest in bottle. The third inference took 2 rounds: the first found that the harvest is before the ageing, the second joined it to the ageing meeting the rest in bottle.

## Rounds until nothing is new

`ApplyToOntologyAsync` takes the `OWLReasonerOptions` of OWLSharp. With `EnableIterativeReasoning`, true by default, the reasoner adds what it found to the assertions of the ontology and runs again, until a round finds nothing new: the inferences of every round are in the list it returns. The ontology keeps them. With `EnableIterativeReasoning` false, it runs once and leaves the ontology as it was:

```csharp
OWLOntology cellarBook = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa-linked.owx");
cellarBook.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(intervalMeets, vinSantoHarvest, vinSantoDrying));
cellarBook.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(intervalMeets, vinSantoDrying, vinSantoAgeing));
cellarBook.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(intervalMeets, vinSantoAgeing, vinSantoBottleRest));

int cellarBookAssertions = cellarBook.AssertionAxioms.Count;
List<OWLInference> oneRound = await TIMEReasoner.Default.ApplyToOntologyAsync(cellarBook, new OWLReasonerOptions { EnableIterativeReasoning = false });

Console.WriteLine($"{oneRound.Count} inferences, {cellarBook.AssertionAxioms.Count - cellarBookAssertions} assertions added");
```

<div class="result" markdown="1">

```
2 inferences, 0 assertions added
```

</div>

An inference the ontology already asserts is left out of the list. `MaxAllowedIterations` does not bound the rounds of the temporal reasoner, which stops when nothing is new. The relations it writes can contradict each other when the ontology states the wrong ones: finding those is the job of the [temporal validator]({{ '/time/validator/' | relative_url }}).

## The boundaries of the clays

The leaflet of Le Crete tells the age of its clays with the epochs of the [geologic scale]({{ '/time/calendars/' | relative_url }}): the Miocene, then the Pliocene that laid them down, then the Pleistocene. The scale states each epoch with the boundary it begins at and the boundary it ends at; it does not state which boundary comes first. THORS says neither: its eras are `time:ProperInterval`, whose beginning OWL-TIME puts before the end, but no axiom of THORS or OWL-TIME can turn that into an order of the boundaries.

`THORSReasoner` does, with rules of its own, `TIMEEnums.THORSReasonerRules`, since THORS extends OWL-TIME rather than being part of it. It is built and run as the temporal reasoner: `THORSReasoner.Default` has every rule, `AddRule` builds one with the rules you choose, `ApplyToOntologyAsync` returns the `OWLInference` it found. Its rule is `EraBoundaryBeforeEntailment`: for every `thors:Era`, the boundary whose `thors:nextEra` it is comes `time:before` the boundary whose `thors:previousEra` it is. The era must be typed `thors:Era`, as `DeclareEra` does; an inference the ontology already asserts is left out.

```csharp
TIMEOrdinalReferenceSystem geologicScale = new TIMEOrdinalReferenceSystem(new RDFResource(vrd + "geologic-scale"));

TIMEInstant baseOfMiocene = new TIMEInstant(new RDFResource(vrd + "base-of-miocene"), new TIMEInstantPosition(new RDFResource(vrd + "base-of-miocene-position"), TIMEPositionReferenceSystem.Geologic, 23.03));
TIMEInstant baseOfPliocene = new TIMEInstant(new RDFResource(vrd + "base-of-pliocene"), new TIMEInstantPosition(new RDFResource(vrd + "base-of-pliocene-position"), TIMEPositionReferenceSystem.Geologic, 5.333));
TIMEInstant baseOfPleistocene = new TIMEInstant(new RDFResource(vrd + "base-of-pleistocene"), new TIMEInstantPosition(new RDFResource(vrd + "base-of-pleistocene-position"), TIMEPositionReferenceSystem.Geologic, 2.58));
TIMEInstant baseOfHolocene = new TIMEInstant(new RDFResource(vrd + "base-of-holocene"), new TIMEInstantPosition(new RDFResource(vrd + "base-of-holocene-position"), TIMEPositionReferenceSystem.Geologic, 0.0117));

geologicScale.DeclareEra(new RDFResource(vrd + "miocene"), baseOfMiocene, baseOfPliocene)
             .DeclareEra(new RDFResource(vrd + "pliocene"), baseOfPliocene, baseOfPleistocene)
             .DeclareEra(new RDFResource(vrd + "pleistocene"), baseOfPleistocene, baseOfHolocene);

List<OWLInference> boundaryOrder = await THORSReasoner.Default.ApplyToOntologyAsync(geologicScale.Ontology);

foreach (OWLInference inference in boundaryOrder)
{
    OWLObjectPropertyAssertion order = (OWLObjectPropertyAssertion)inference.Axiom;
    Console.WriteLine($"{order.SourceIndividualExpression.GetIRI()} | {order.ObjectPropertyExpression.GetIRI()} | {order.TargetIndividualExpression.GetIRI()} | {inference.RuleName}");
}
```

<div class="result" markdown="1">

```
https://vallerosa.example/id/base-of-miocene | http://www.w3.org/2006/time#before | https://vallerosa.example/id/base-of-pliocene | THORSEraBoundaryBeforeEntailmentRule
https://vallerosa.example/id/base-of-pliocene | http://www.w3.org/2006/time#before | https://vallerosa.example/id/base-of-pleistocene | THORSEraBoundaryBeforeEntailmentRule
https://vallerosa.example/id/base-of-pleistocene | http://www.w3.org/2006/time#before | https://vallerosa.example/id/base-of-holocene | THORSEraBoundaryBeforeEntailmentRule
```

</div>

Each epoch orders its own 2 boundaries. `time:before` is transitive in OWL-TIME, so the 3 orders chain: a reasoner that reads them with the T-BOX of OWL-TIME also puts the base of the Miocene before the base of the Holocene.
