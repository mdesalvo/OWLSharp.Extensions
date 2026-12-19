---
title: Spatial reasoning
permalink: /geo/reasoner/
tagline: What follows from one place inside another
lede: If a plot lies inside a vineyard and the vineyard inside a subzone, the plot lies inside the subzone, even before anyone draws it. The spatial reasoner deduces the relations between regions that follow from the ones the ontology states, with 35 rules taken from the region connection calculus.
---

> In [The reasoner](https://mdesalvo.github.io/OWLSharp/reasoning/reasoner/) of the OWLSharp manual the reasoner wrote down what the axioms of the cooperative implied and nobody had said. The cooperative is buying a plot of North Hill. The surveyor comes in spring; until then the deed only says where the plot lies, in words. The sales office wants the map to answer for it already.
{: .story}

## 35 rules on the regions

[Spatial relations]({{ '/geo/relations/' | relative_url }}) computes how 2 features stand from their geometries. GeoSPARQL can also state it, with no geometry at all, through 3 families of object properties: Simple Features, Egenhofer and RCC8, the region connection calculus. The reasoner works on RCC8, the family made for areas, whose 8 relations leave no gap and no overlap: 2 regions stand in exactly one of them.

| Property | The first region |
|---|---|
| `geo:rcc8dc` | is disconnected from the second: no point in common |
| `geo:rcc8ec` | is externally connected to the second: they share a border and nothing else |
| `geo:rcc8po` | partially overlaps the second |
| `geo:rcc8eq` | equals the second |
| `geo:rcc8tpp` | is a tangential proper part of the second: inside it, touching its border |
| `geo:rcc8ntpp` | is a non-tangential proper part of the second: inside it, away from its border |
| `geo:rcc8tppi`, `geo:rcc8ntppi` | holds the second as a tangential or non-tangential proper part |

`GEOReasoner` holds a list of rules, `GEOEnums.GEOReasonerRules`; `GEOReasoner.Default` has all 35, while `AddRule` builds a reasoner with only the ones you choose. `ApplyToOntologyAsync` runs them in parallel and returns the list of `OWLInference` they found, each with its `Axiom` (an object property assertion between 2 features) and the `RuleName` that found it.

8 rules read a relation backwards: dc, ec, po and eq hold both ways, tpp and tppi are each other's reverse, as are ntpp and ntppi. The T-BOX of GeoSPARQL says none of this, so the reasoner of OWLSharp cannot. The other 27 compose 2 relations, where the composition table of RCC8 leaves a single outcome. The name of a rule says which relations it joins, with their short names:

| Rule | If | Then |
|---|---|---|
| `NtppNtppEntailment` | `a` is inside `b` away from its border, `b` is inside `c` away from its border | `a` is inside `c` away from its border |
| `TppNtppEntailment` | `a` is inside `b` touching its border, `b` is inside `c` away from its border | `a` is inside `c` away from its border |
| `NtppEcEntailment` | `a` is inside `b` away from its border, `b` shares a border with `c` | `a` is disconnected from `c` |
| `DcNtppiEntailment` | `a` is disconnected from `b`, `b` holds `c` | `a` is disconnected from `c` |
| `EqTppEntailment` | `a` equals `b`, `b` is inside `c` touching its border | `a` is inside `c` touching its border |
| `TppInverseEntailment` | `a` is inside `b` touching its border | `b` holds `a` touching its border |
| `EcSymmetryEntailment` | `a` shares a border with `b` | `b` shares a border with `a` |

The 3 features of a composition must be distinct. Each name is in the enum, with its rule in the documentation comment of the value; the `RuleName` of an inference spells it as the class that runs it, `GEONtppNtppEntailmentRule` for `NtppNtppEntailment`.

The reasoner works on the relations the ontology asserts, never on the geometries: it deduces from the relations someone wrote, with or without a shape. The Simple Features and Egenhofer relations stay out. They apply to points and lines too, where the table of RCC8 does not hold.

```csharp
using OWLSharp;
using OWLSharp.Ontology;
using OWLSharp.Reasoner;
using OWLSharp.Extensions.GEO;
using RDFSharp.Model;

OWLOntology vallerosa = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa-linked.owx");
await vallerosa.InitializeGEOAsync();

RDFNamespace vrd = new RDFNamespace("vrd", "https://vallerosa.example/id/");

List<OWLInference> fromTheFile = await GEOReasoner.Default.ApplyToOntologyAsync(vallerosa);
Console.WriteLine($"{GEOReasoner.Default.Rules.Count} rules, {fromTheFile.Count} inferences");
```

<div class="result" markdown="1">

```
35 rules, 0 inferences
```

</div>

The file gives every feature its geometry and no RCC8 relation, so there is nothing to deduce.

## A plot with no coordinates

The deed says that the new plot lies inside the Trebbiano vineyard of North Hill, away from its edges. The land survey of the cooperative adds what the map of [Spatial relations]({{ '/geo/relations/' | relative_url }}) shows: the Trebbiano vineyard lies inside North Hill away from its border, North Hill shares a border with Hilltop and with The Plain. 4 assertions:

<div class="pair" markdown="1">

```manchester
Individual: vrd:vigna-colle-nuova
    Facts: geo:rcc8ntpp vrd:vigna-colle-trebbiano
Individual: vrd:vigna-colle-trebbiano
    Facts: geo:rcc8ntpp vrd:colle-nord
Individual: vrd:colle-nord
    Facts: geo:rcc8ec vrd:poggio, geo:rcc8ec vrd:piana
```

```functional
ObjectPropertyAssertion( geo:rcc8ntpp vrd:vigna-colle-nuova vrd:vigna-colle-trebbiano )
ObjectPropertyAssertion( geo:rcc8ntpp vrd:vigna-colle-trebbiano vrd:colle-nord )
ObjectPropertyAssertion( geo:rcc8ec vrd:colle-nord vrd:poggio )
ObjectPropertyAssertion( geo:rcc8ec vrd:colle-nord vrd:piana )
```

```xml
<ObjectPropertyAssertion>
  <ObjectProperty IRI="http://www.opengis.net/ont/geosparql#rcc8ntpp" />
  <NamedIndividual IRI="https://vallerosa.example/id/vigna-colle-nuova" />
  <NamedIndividual IRI="https://vallerosa.example/id/vigna-colle-trebbiano" />
</ObjectPropertyAssertion>
<ObjectPropertyAssertion>
  <ObjectProperty IRI="http://www.opengis.net/ont/geosparql#rcc8ntpp" />
  <NamedIndividual IRI="https://vallerosa.example/id/vigna-colle-trebbiano" />
  <NamedIndividual IRI="https://vallerosa.example/id/colle-nord" />
</ObjectPropertyAssertion>
<ObjectPropertyAssertion>
  <ObjectProperty IRI="http://www.opengis.net/ont/geosparql#rcc8ec" />
  <NamedIndividual IRI="https://vallerosa.example/id/colle-nord" />
  <NamedIndividual IRI="https://vallerosa.example/id/poggio" />
</ObjectPropertyAssertion>
<ObjectPropertyAssertion>
  <ObjectProperty IRI="http://www.opengis.net/ont/geosparql#rcc8ec" />
  <NamedIndividual IRI="https://vallerosa.example/id/colle-nord" />
  <NamedIndividual IRI="https://vallerosa.example/id/piana" />
</ObjectPropertyAssertion>
```

```csharp
OWLNamedIndividual newPlot = new RDFResource(vrd + "vigna-colle-nuova").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual northHillTrebbiano = new RDFResource(vrd + "vigna-colle-trebbiano").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual northHill = new RDFResource(vrd + "colle-nord").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual hilltop = new RDFResource(vrd + "poggio").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual plain = new RDFResource(vrd + "piana").ToEntity<OWLNamedIndividual>();

OWLObjectProperty insideAwayFromBorder = RDFVocabulary.GEOSPARQL.RCC8NTPP.ToEntity<OWLObjectProperty>();
OWLObjectProperty sharesBorder = RDFVocabulary.GEOSPARQL.RCC8EC.ToEntity<OWLObjectProperty>();

vallerosa.DeclareEntity(newPlot);
vallerosa.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(insideAwayFromBorder, newPlot, northHillTrebbiano));
vallerosa.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(insideAwayFromBorder, northHillTrebbiano, northHill));
vallerosa.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(sharesBorder, northHill, hilltop));
vallerosa.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(sharesBorder, northHill, plain));
```

</div>

The new plot has no geometry. It needs none:

```csharp
int assertionsBefore = vallerosa.AssertionAxioms.Count;
List<OWLInference> inferences = await GEOReasoner.Default.ApplyToOntologyAsync(vallerosa);

foreach (OWLInference inference in inferences)
{
    OWLObjectPropertyAssertion relation = (OWLObjectPropertyAssertion)inference.Axiom;
    if (relation.SourceIndividualExpression.GetIRI().Equals(newPlot.GetIRI()))
        Console.WriteLine($"{relation.SourceIndividualExpression.GetIRI()} | {relation.ObjectPropertyExpression.GetIRI()} | {relation.TargetIndividualExpression.GetIRI()} | {inference.RuleName}");
}
Console.WriteLine($"{vallerosa.AssertionAxioms.Count - assertionsBefore} assertions added to the ontology");
```

<div class="result" markdown="1">

```
https://vallerosa.example/id/vigna-colle-nuova | http://www.opengis.net/ont/geosparql#rcc8ntpp | https://vallerosa.example/id/colle-nord | GEONtppNtppEntailmentRule
https://vallerosa.example/id/vigna-colle-nuova | http://www.opengis.net/ont/geosparql#rcc8dc | https://vallerosa.example/id/poggio | GEONtppDcEntailmentRule
https://vallerosa.example/id/vigna-colle-nuova | http://www.opengis.net/ont/geosparql#rcc8dc | https://vallerosa.example/id/piana | GEONtppDcEntailmentRule
14 assertions added to the ontology
```

</div>

The plot lies inside North Hill, away from its border, so it touches neither Hilltop nor The Plain: whoever farms it will deal with one subzone only. The first answer took one round, the other 2 took 2: the first round found the Trebbiano vineyard disconnected from Hilltop and The Plain, since it lies inside North Hill away from the borders they share; the second carried that to the plot inside the vineyard. The other 11 assertions are the 2 of the Trebbiano vineyard and 9 relations read backwards. As the [temporal reasoner]({{ '/time/reasoner/#rounds-until-nothing-is-new' | relative_url }}), with `EnableIterativeReasoning` true by default it adds what it found to the ontology and runs again until a round finds nothing new.

## What stays open

A new assistant of the sales office knows only that North Hill shares a border with Hilltop and that Hilltop shares one with The Plain. Do North Hill and The Plain share a border too? They may share one, lie apart or even overlap: 2 neighbours of the same region can stand to each other in 6 of the 8 ways. GeoSPARQL has no property for "one of the 6", so the reasoner writes nothing about North Hill and The Plain:

```csharp
OWLOntology assistantNotes = new OWLOntology();
assistantNotes.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(sharesBorder, northHill, hilltop));
assistantNotes.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(sharesBorder, hilltop, plain));

List<OWLInference> openAnswer = await GEOReasoner.Default.ApplyToOntologyAsync(assistantNotes);
int aboutNorthHillAndPlain = openAnswer.Count(inference => inference.Axiom is OWLObjectPropertyAssertion relation
    && relation.SourceIndividualExpression.GetIRI().Equals(northHill.GetIRI())
    && relation.TargetIndividualExpression.GetIRI().Equals(plain.GetIRI()));

Console.WriteLine($"{openAnswer.Count} inferences, about North Hill and The Plain: {aboutNorthHillAndPlain}");
Console.WriteLine($"on the map, North Hill is touched by The Plain: {await GEOHelper.CheckIsTouchedByAsync(vallerosa, northHill, plain)}");
```

<div class="result" markdown="1">

```
2 inferences, about North Hill and The Plain: 0
on the map, North Hill is touched by The Plain: True
```

</div>

The 2 inferences are the borders read backwards. The geometries settle what the relations leave open: the checks of [Spatial relations]({{ '/geo/relations/' | relative_url }}) answer on the shapes; once the surveyor draws the new plot they answer for it too. The [next chapter]({{ '/geo/validator/' | relative_url }}) receives that drawing and holds it against the deed.
