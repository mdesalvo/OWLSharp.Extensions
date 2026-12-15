---
title: Hierarchies and associations
permalink: /skos/hierarchies/
tagline: The shelves of the cellar shop, from still wines to the Reserve
lede: In the cellar shop the Reserve stands on the shelf of the reds and the reds on the wall of the still wines; on the wine list Sangiovese stands under black grapes and goes with Canaiolo. The first links are broader and narrower concepts, the last one a related concept.
---

> The cooperative opens a shop at the cellar and shelves its wines by style: still wines on one wall, with the reds, the whites and the rosés, sweet wines on the other. The style of each wine is in the ontology, `vr:style`. In the [Object property axioms](https://mdesalvo.github.io/OWLSharp/modeling/object-properties/) chapter of the OWLSharp manual `vr:partOf` became transitive, so a wine of Hilltop is a wine of Tuscany. The shelves have a hierarchy too, but SKOS reads it another way: the Reserve is a red, the reds are still wines, and the Reserve is not a still wine unless someone asks for the whole chain.
{: .story}

## The links between styles

| Property | Says | Characteristics in SKOS |
|---|---|---|
| `skos:broader` | the other concept is more general, one step up | none: not transitive |
| `skos:narrower` | the other concept is more specific, one step down | inverse of `skos:broader` (S25) |
| `skos:broaderTransitive` | the other concept is more general, any number of steps up | transitive (S24); `skos:broader` is a sub-property of it (S22) |
| `skos:narrowerTransitive` | the other concept is more specific, any number of steps down | transitive (S24), inverse of `skos:broaderTransitive` (S26) |
| `skos:related` | the 2 concepts are associated, neither is more general | symmetric (S23), not transitive |

The [SKOS Reference](https://www.w3.org/TR/skos-reference/) is explicit (section 8.6.6): A broader B and B broader C do not give A broader C. They give A `skos:broaderTransitive` C: `skos:broader` states the direct link, `skos:broaderTransitive` the whole chain. `skos:related` must not link 2 concepts that are already linked by `skos:broaderTransitive` (S27): related means "associated, not ranked".

## The shelves, as the file holds them

<!-- pagecheck: skip -->
```csharp
public static OWLOntology DeclareBroaderConcept(this OWLOntology ontology, OWLNamedIndividual childConcept, OWLNamedIndividual parentConcept, bool transitive=false)
public static OWLOntology DeclareNarrowerConcept(this OWLOntology ontology, OWLNamedIndividual parentConcept, OWLNamedIndividual childConcept, bool transitive=false)
```

`DeclareBroaderConcept` declares both concepts, as `DeclareConcept` would, and asserts `skos:broader` from the child to the parent. It also adds the inverse assertion, `skos:narrower` from the parent to the child, marked as an inference: it is in the ontology, so the views and the helpers see it, but `ToFileAsync` leaves it out when asked to write no inferences, which is how `vallerosa-linked.owx` was written. With `transitive: true` the 2 assertions are `skos:broaderTransitive` and `skos:narrowerTransitive` instead. `DeclareNarrowerConcept` does the same in the other direction. Null concepts, or the same concept on both sides, throw an `OWLException`.

The shelf of the reds:

<div class="pair" markdown="1">

```manchester
Individual: vrd:style-red
    Facts: skos:broader vrd:still-wines

Individual: vrd:style-riserva
    Facts: skos:broader vrd:style-red

Individual: vrd:riserva-2019
    Facts: vr:style vrd:style-riserva
```

```functional
ObjectPropertyAssertion( skos:broader vrd:style-red vrd:still-wines )
ObjectPropertyAssertion( skos:broader vrd:style-riserva vrd:style-red )
ObjectPropertyAssertion( vr:style vrd:riserva-2019 vrd:style-riserva )
```

```xml
<ObjectPropertyAssertion>
  <ObjectProperty IRI="http://www.w3.org/2004/02/skos/core#broader" />
  <NamedIndividual IRI="https://vallerosa.example/id/style-red" />
  <NamedIndividual IRI="https://vallerosa.example/id/still-wines" />
</ObjectPropertyAssertion>
<ObjectPropertyAssertion>
  <ObjectProperty IRI="http://www.w3.org/2004/02/skos/core#broader" />
  <NamedIndividual IRI="https://vallerosa.example/id/style-riserva" />
  <NamedIndividual IRI="https://vallerosa.example/id/style-red" />
</ObjectPropertyAssertion>
<ObjectPropertyAssertion>
  <ObjectProperty IRI="https://vallerosa.example/vocab#style" />
  <NamedIndividual IRI="https://vallerosa.example/id/riserva-2019" />
  <NamedIndividual IRI="https://vallerosa.example/id/style-riserva" />
</ObjectPropertyAssertion>
```

```csharp
using OWLSharp;
using OWLSharp.Ontology;
using OWLSharp.Reasoner;
using OWLSharp.Extensions.SKOS;
using RDFSharp.Model;

OWLOntology vallerosa = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa-linked.owx");
await vallerosa.InitializeSKOSAsync();

RDFNamespace vr = new RDFNamespace("vr", "https://vallerosa.example/vocab#");
RDFNamespace vrd = new RDFNamespace("vrd", "https://vallerosa.example/id/");

OWLNamedIndividual stillWines = new RDFResource(vrd + "still-wines").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual reds = new RDFResource(vrd + "style-red").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual reserve = new RDFResource(vrd + "style-riserva").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual riserva2019 = new RDFResource(vrd + "riserva-2019").ToEntity<OWLNamedIndividual>();

OWLObjectProperty style = new RDFResource(vr + "style").ToEntity<OWLObjectProperty>();

vallerosa.DeclareBroaderConcept(reds, stillWines);
vallerosa.DeclareBroaderConcept(reserve, reds);
vallerosa.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(style, riserva2019, reserve));
```

</div>

`vr:style` is a property of the Vallerosa vocabulary, from a wine to the concept of its style: SKOS says how concepts relate to each other, not how a thing is filed under one, so each vocabulary brings its own property for that.

The file already holds these assertions. Since OWLSharp 5.2 a declaration does not look for an equal axiom: declaring one again adds a copy, which the reasoner, the validator, the profiler and the export drop on their own, while a direct read of the assertions sees it until `DeduplicateAsync` drops it on demand:

```csharp
await vallerosa.DeduplicateAsync();
```

## What stands under the still wines

| Method | Answers |
|---|---|
| `GetBroaderConcepts(concept)` | the concepts one `skos:broader` step up, plus every concept up a chain of `skos:broaderTransitive` |
| `GetNarrowerConcepts(concept)` | the concepts one `skos:narrower` step down, plus every concept down a chain of `skos:narrowerTransitive` |
| `CheckHasBroaderConcept(child, parent)`, `CheckHasNarrowerConcept(parent, child)` | whether the second concept is among those answers |

Each method reads both directions: `GetBroaderConcepts(reserve)` finds `skos:broader` from the Reserve and `skos:narrower` towards it, so it answers the same on an ontology that states only one of the 2. The `skos:broader` step is never repeated, as SKOS wants; the transitive properties are followed to the end of the chain, cycles included, and the concept itself is never in the answer.

```csharp
string Short(RDFResource iri) => iri.ToString().Replace(vr.ToString(), "vr:").Replace(vrd.ToString(), "vrd:");

Console.WriteLine(string.Join(", ", vallerosa.GetNarrowerConcepts(stillWines).Select(concept => Short(concept.GetIRI()))));
Console.WriteLine(string.Join(", ", vallerosa.GetBroaderConcepts(reserve).Select(concept => Short(concept.GetIRI()))));
Console.WriteLine(vallerosa.CheckHasBroaderConcept(reserve, stillWines));
```

<div class="result" markdown="1">

```
vrd:style-red, vrd:style-white, vrd:style-rose
vrd:style-red
False
```

</div>

The still wines have 3 styles under them. The Reserve is a red and, as far as the plain `skos:broader` goes, it is not a still wine.

## Every wine of a wall

The shop assistant wants every wine of the still wines wall, whatever the shelf. There are 2 ways; a third comes at [closing time](#the-whole-chain-at-closing-time). The first walks down the styles, one `GetNarrowerConcepts` per style, then takes the wines filed under any of them:

```csharp
List<OWLNamedIndividual> AllNarrower(OWLNamedIndividual concept)
    => vallerosa.GetNarrowerConcepts(concept).SelectMany(narrower => AllNarrower(narrower).Prepend(narrower)).ToList();

List<OWLNamedIndividual> WinesUnder(OWLNamedIndividual wall)
{
    List<RDFResource> wallStyles = AllNarrower(wall).Prepend(wall).Select(concept => concept.GetIRI()).ToList();
    return vallerosa.GetAssertionAxiomsOfType<OWLObjectPropertyAssertion>()
        .Where(assertion => assertion.ObjectPropertyExpression.GetIRI().Equals(style.GetIRI())
                             && wallStyles.Contains(assertion.TargetIndividualExpression.GetIRI()))
        .Select(assertion => (OWLNamedIndividual)assertion.SourceIndividualExpression)
        .ToList();
}

Console.WriteLine(string.Join(", ", AllNarrower(stillWines).Select(concept => Short(concept.GetIRI()))));
Console.WriteLine(string.Join(", ", WinesUnder(stillWines).Select(wine => Short(wine.GetIRI()))));
```

<div class="result" markdown="1">

```
vrd:style-red, vrd:style-riserva, vrd:style-white, vrd:style-rose
vrd:rosso-2021, vrd:riserva-2019, vrd:bianco-2023, vrd:vermentino-2023, vrd:rosato-2024
```

</div>

The Reserve is on the wall, through the shelf of the reds. The walk assumes styles without cycles, which the [validator]({{ '/skos/validator/' | relative_url }}) checks.

The second way writes the chain down: a link declared with `transitive: true` is a `skos:broaderTransitive`, which `GetNarrowerConcepts` follows to the end. Le Crete wants to try a Vin Santo Occhio di Pernice, the rosé-coloured Vin Santo of Tuscany, from Sangiovese grapes of Tre Ulivi dried on its mats. It gets a shelf under the Vin Santo, and the office files the sweet wall with transitive links:

```csharp
OWLNamedIndividual styles = new RDFResource(vrd + "styles").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual sweetWines = new RDFResource(vrd + "sweet-wines").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual passito = new RDFResource(vrd + "style-passito").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual vinSanto = new RDFResource(vrd + "style-vinsanto").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual occhioDiPernice = new RDFResource(vrd + "style-occhio-di-pernice").ToEntity<OWLNamedIndividual>();

OWLLiteral occhioDiPerniceName = new OWLLiteral(new RDFPlainLiteral("Vin Santo Occhio di Pernice", "it"));

Console.WriteLine(string.Join(", ", vallerosa.GetNarrowerConcepts(sweetWines).Select(concept => Short(concept.GetIRI()))));

vallerosa.DeclareConcept(occhioDiPernice, new[] { occhioDiPerniceName }, styles);
vallerosa.DeclareBroaderConcept(occhioDiPernice, vinSanto, transitive: true);
vallerosa.DeclareBroaderConcept(vinSanto, passito, transitive: true);
vallerosa.DeclareBroaderConcept(passito, sweetWines, transitive: true);

Console.WriteLine(string.Join(", ", vallerosa.GetNarrowerConcepts(sweetWines).Select(concept => Short(concept.GetIRI()))));
Console.WriteLine(vallerosa.CheckHasBroaderConcept(occhioDiPernice, sweetWines));
```

<div class="result" markdown="1">

```
vrd:style-passito
vrd:style-passito, vrd:style-vinsanto, vrd:style-occhio-di-pernice
True
```

</div>

Before the transitive links the sweet wall had one shelf under it, the wines from dried grapes; after them it reaches the Vin Santo and the new Occhio di Pernice. The still wines wall keeps its plain links: mixing the 2 kinds of link in one scheme is legal SKOS, but then the answer depends on how each style was filed, so a scheme should pick one kind.

## Grapes that go together

<!-- pagecheck: skip -->
```csharp
public static OWLOntology DeclareRelatedConcept(this OWLOntology ontology, OWLNamedIndividual conceptA, OWLNamedIndividual conceptB)
```

On the wine list a grape is related to the one it is traditionally blended with: Sangiovese with Canaiolo in the reds, Trebbiano with Malvasia in the Vin Santo. `DeclareRelatedConcept` declares both concepts and asserts `skos:related` from the first to the second, plus the other direction marked as an inference, since the property is symmetric. `GetRelatedConcepts` and `CheckHasRelatedConcept` read it in both directions. Colorino, the grape Poggio Alto is planting in the [previous chapter]({{ '/skos/concepts/' | relative_url }}), is a black grape meant for the blends of Sangiovese:

<div class="pair" markdown="1">

```manchester
Individual: vrd:colorino
    Facts: skos:broader vrd:black-grapes, skos:related vrd:sangiovese
```

```functional
ObjectPropertyAssertion( skos:broader vrd:colorino vrd:black-grapes )
ObjectPropertyAssertion( skos:related vrd:colorino vrd:sangiovese )
```

```xml
<ObjectPropertyAssertion>
  <ObjectProperty IRI="http://www.w3.org/2004/02/skos/core#broader" />
  <NamedIndividual IRI="https://vallerosa.example/id/colorino" />
  <NamedIndividual IRI="https://vallerosa.example/id/black-grapes" />
</ObjectPropertyAssertion>
<ObjectPropertyAssertion>
  <ObjectProperty IRI="http://www.w3.org/2004/02/skos/core#related" />
  <NamedIndividual IRI="https://vallerosa.example/id/colorino" />
  <NamedIndividual IRI="https://vallerosa.example/id/sangiovese" />
</ObjectPropertyAssertion>
```

```csharp
OWLNamedIndividual blackGrapes = new RDFResource(vrd + "black-grapes").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual sangiovese = new RDFResource(vrd + "sangiovese").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual colorino = new RDFResource(vrd + "colorino").ToEntity<OWLNamedIndividual>();

vallerosa.DeclareBroaderConcept(colorino, blackGrapes);
vallerosa.DeclareRelatedConcept(colorino, sangiovese);

Console.WriteLine(string.Join(", ", vallerosa.GetRelatedConcepts(sangiovese).Select(concept => Short(concept.GetIRI()))));
Console.WriteLine(string.Join(", ", vallerosa.GetNarrowerConcepts(blackGrapes).Select(concept => Short(concept.GetIRI()))));
```

</div>

<div class="result" markdown="1">

```
vrd:canaiolo, vrd:colorino
vrd:colorino, vrd:sangiovese, vrd:canaiolo
```

</div>

Related is not transitive: Colorino goes with Sangiovese and Sangiovese with Canaiolo, but the wine list says nothing about Colorino and Canaiolo together.

## The whole chain, at closing time

The shop assistant still walks the still wines wall shelf by shelf, since its links are plain. There is a way that leaves them as the office typed them. SKOS makes `skos:broader` a sub-property of `skos:broaderTransitive` (S22) and `skos:broaderTransitive` transitive (S24): the T-BOX that `InitializeSKOSAsync` adds holds both axioms, so the reasoner of OWLSharp writes the whole chain down from the plain links and merges it into the ontology. At closing time the office runs it:

```csharp
await OWLReasoner.Default.ApplyToOntologyAsync(vallerosa);

Console.WriteLine(string.Join(", ", vallerosa.GetNarrowerConcepts(stillWines).Select(concept => Short(concept.GetIRI()))));
Console.WriteLine(vallerosa.CheckHasBroaderConcept(reserve, stillWines));
```

<div class="result" markdown="1">

```
vrd:style-red, vrd:style-white, vrd:style-rose, vrd:style-riserva
True
```

</div>

The Reserve is now a still wine, though nobody filed it with a transitive link: the reasoner wrote `skos:broaderTransitive` from the Reserve to the still wines and `skos:narrowerTransitive` back; `GetNarrowerConcepts` follows them as it follows those the office declares. With the reasoner the 2 walls answer alike, however each style was filed. The deduced links are marked as inferences, so `ToFileAsync` leaves them out when asked to write no inferences: the file keeps the links the office typed.
