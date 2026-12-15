---
title: Mappings and collections
permalink: /skos/mappings/
tagline: 2 guides that file wines their own way, and the grapes in a glass
lede: Guida ai Calici files the Vallerosa Red under "Rossi di Toscana", WineScope under "Red wines". Mapping relations say how the categories of 2 schemes correspond without merging them. A collection gathers concepts that belong together, such as the grapes of a blend.
---

> In the [Memory stores](https://mdesalvo.github.io/RDFSharp/store/stores/) chapter of the RDFSharp manual the scores of the 2 guides lived side by side, one named graph each, and did not always agree: 88 for the Vallerosa Red from one, 90 from the other. Each guide also files wines under categories of its own. The sales office wants to read the 2 guides together without pretending that their categories are the same thing.
{: .story}

## 2 guides, 2 schemes

*Guida ai Calici* has a scheme of Italian categories, `gc:categorie`, with "Rossi di Toscana" under "Rossi". *WineScope* has a scheme of English styles, `ws:styles`. The 2 schemes are in the file as concepts of their own, under the namespaces of the 2 guides.

## What WineScope calls it

The mapping properties link concepts of different schemes (SKOS Reference, section 10):

| Relation | `SKOSEnums.SKOSMappingRelation` | Says | Characteristics |
|---|---|---|---|
| `skos:exactMatch` | `ExactMatch` | the 2 concepts can be used interchangeably across a wide range of applications | symmetric (S44), transitive (S45), a sub-property of `skos:closeMatch` (S42) |
| `skos:closeMatch` | `CloseMatch` | the 2 concepts are similar enough to be interchanged in some applications | symmetric (S44), not transitive |
| `skos:broadMatch` | `BroadMatch` | the other concept is more general | inverse of `skos:narrowMatch` (S43), a sub-property of `skos:broader` (S41) |
| `skos:narrowMatch` | `NarrowMatch` | the other concept is more specific | a sub-property of `skos:narrower` (S41) |
| `skos:relatedMatch` | `RelatedMatch` | the 2 concepts are associated | symmetric (S44), a sub-property of `skos:related` (S41) |

<!-- pagecheck: skip -->
```csharp
public static OWLOntology DeclareMappingConcept(this OWLOntology ontology, OWLNamedIndividual leftConcept, OWLNamedIndividual rightConcept, SKOSEnums.SKOSMappingRelation relation)
```

`DeclareMappingConcept` declares both concepts and asserts the relation from the left one to the right one. It adds the other direction too, marked as an inference: the same property for the 3 symmetric relations, the inverse for `BroadMatch` and `NarrowMatch`. Null concepts, or the same concept on both sides, throw an `OWLException`. 3 of the 5 mappings of the file:

<div class="pair" markdown="1">

```manchester
Individual: gc:rossi
    Facts: skos:exactMatch ws:red

Individual: gc:rossi-toscani
    Facts: skos:broader gc:rossi, skos:broadMatch ws:red

Individual: gc:dolci
    Facts: skos:closeMatch ws:dessert
```

```functional
ObjectPropertyAssertion( skos:exactMatch gc:rossi ws:red )
ObjectPropertyAssertion( skos:broader gc:rossi-toscani gc:rossi )
ObjectPropertyAssertion( skos:broadMatch gc:rossi-toscani ws:red )
ObjectPropertyAssertion( skos:closeMatch gc:dolci ws:dessert )
```

```xml
<ObjectPropertyAssertion>
  <ObjectProperty IRI="http://www.w3.org/2004/02/skos/core#exactMatch" />
  <NamedIndividual IRI="https://guidacalici.example/categorie/rossi" />
  <NamedIndividual IRI="https://winescope.example/styles/red" />
</ObjectPropertyAssertion>
<ObjectPropertyAssertion>
  <ObjectProperty IRI="http://www.w3.org/2004/02/skos/core#broader" />
  <NamedIndividual IRI="https://guidacalici.example/categorie/rossi-toscani" />
  <NamedIndividual IRI="https://guidacalici.example/categorie/rossi" />
</ObjectPropertyAssertion>
<ObjectPropertyAssertion>
  <ObjectProperty IRI="http://www.w3.org/2004/02/skos/core#broadMatch" />
  <NamedIndividual IRI="https://guidacalici.example/categorie/rossi-toscani" />
  <NamedIndividual IRI="https://winescope.example/styles/red" />
</ObjectPropertyAssertion>
<ObjectPropertyAssertion>
  <ObjectProperty IRI="http://www.w3.org/2004/02/skos/core#closeMatch" />
  <NamedIndividual IRI="https://guidacalici.example/categorie/dolci" />
  <NamedIndividual IRI="https://winescope.example/styles/dessert" />
</ObjectPropertyAssertion>
```

```csharp
using OWLSharp;
using OWLSharp.Ontology;
using OWLSharp.Extensions.SKOS;
using RDFSharp.Model;

OWLOntology vallerosa = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa-linked.owx");
await vallerosa.InitializeSKOSAsync();

RDFNamespace vrd = new RDFNamespace("vrd", "https://vallerosa.example/id/");
RDFNamespace gc = new RDFNamespace("gc", "https://guidacalici.example/categorie/");
RDFNamespace ws = new RDFNamespace("ws", "https://winescope.example/styles/");

OWLNamedIndividual categories = new RDFResource(gc + "categorie").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual rossi = new RDFResource(gc + "rossi").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual rossiToscani = new RDFResource(gc + "rossi-toscani").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual dolci = new RDFResource(gc + "dolci").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual redWines = new RDFResource(ws + "red").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual dessertWines = new RDFResource(ws + "dessert").ToEntity<OWLNamedIndividual>();

vallerosa.DeclareMappingConcept(rossi, redWines, SKOSEnums.SKOSMappingRelation.ExactMatch);
vallerosa.DeclareBroaderConcept(rossiToscani, rossi);
vallerosa.DeclareMappingConcept(rossiToscani, redWines, SKOSEnums.SKOSMappingRelation.BroadMatch);
vallerosa.DeclareMappingConcept(dolci, dessertWines, SKOSEnums.SKOSMappingRelation.CloseMatch);
```

</div>

"Rossi" and "Red wines" are the same category. "Rossi di Toscana" is narrower than "Red wines", since WineScope has no style for Tuscany. "Vini dolci e passiti" is only close to "Dessert and fortified wines": the Italian guide puts the Vin Santo there, the international one also files a Port under its style.

## The 2 guides, side by side

Each mapping relation has its pair of methods, `Get...MatchConcepts(concept)` and `CheckHas...MatchConcept(left, right)`. They read the relation in both directions, so they answer the same whether the ontology holds one direction or both:

| Method | Answers |
|---|---|
| `GetExactMatchConcepts` | the concepts reached by a chain of `skos:exactMatch` of any length, in either direction |
| `GetCloseMatchConcepts` | the concepts one `skos:closeMatch` away, in either direction |
| `GetBroadMatchConcepts` | the concepts reached by `skos:broadMatch` from it or by `skos:narrowMatch` towards it |
| `GetNarrowMatchConcepts` | the concepts reached by `skos:narrowMatch` from it or by `skos:broadMatch` towards it |
| `GetRelatedMatchConcepts` | the concepts one `skos:relatedMatch` away, in either direction |

The office prints, for each category of *Guida ai Calici*, what *WineScope* calls it:

```csharp
string Short(RDFResource iri) => iri.ToString().Replace(gc.ToString(), "gc:").Replace(ws.ToString(), "ws:").Replace(vrd.ToString(), "vrd:");

foreach (OWLNamedIndividual category in vallerosa.GetConceptsInScheme(categories))
{
    List<string> mappings = new List<string>();
    mappings.AddRange(vallerosa.GetExactMatchConcepts(category).Select(style => $"exactly {Short(style.GetIRI())}"));
    mappings.AddRange(vallerosa.GetCloseMatchConcepts(category).Select(style => $"close to {Short(style.GetIRI())}"));
    mappings.AddRange(vallerosa.GetBroadMatchConcepts(category).Select(style => $"under {Short(style.GetIRI())}"));
    Console.WriteLine($"{Short(category.GetIRI())}: {string.Join(", ", mappings)}");
}

Console.WriteLine(vallerosa.CheckHasNarrowMatchConcept(redWines, rossiToscani));
```

<div class="result" markdown="1">

```
gc:rossi: exactly ws:red, exactly vrd:style-red
gc:rossi-toscani: under ws:red
gc:bianchi: exactly ws:white, exactly vrd:style-white
gc:rosati: exactly ws:rose, exactly vrd:style-rose
gc:dolci: close to ws:dessert
True
```

</div>

The styles of the cooperative show up too: the file maps the Reds, the Whites and the Rosés onto Rossi, Bianchi and Rosati; the method reads a mapping from either side.

An exact match is also a close match (S42), yet `gc:rossi` is not listed as close to `ws:red`: each method reads the assertions of its own property only. The reasoner of OWLSharp, run after `InitializeSKOSAsync`, applies the sub-property and writes the `skos:closeMatch` down.

## Same as, or exact match

The [OWLSharp manual](https://mdesalvo.github.io/OWLSharp/modeling/assertions/) made `vrd:sangiovese` the same individual as `dbr:Sangiovese`. `owl:sameAs` merges 2 names into one thing, so every fact of one is a fact of the other: the reasoner gives `dbr:Sangiovese` its place on the wine list of Vallerosa, `skos:inScheme` and `skos:broader`, and its related grapes. `skos:exactMatch` merges nothing. "Rossi" and "Red wines" stay 2 concepts, each with its own labels, its own scheme and its own place in its hierarchy; the mapping only says that a wine filed under one can be filed under the other. Between the vocabularies of 2 guides, which neither side controls, that is the safer promise.

## The grapes of a blend

The [Containers and collections](https://mdesalvo.github.io/RDFSharp/model/containers/) chapter of the RDFSharp manual wrote the blend of each wine as an `rdf:List`, in the order of the blend, and the OWLSharp manual left it in RDF: OWL 2 has no lists. SKOS has collections (section 9): a `skos:Collection` gathers concepts with `skos:member`, a `skos:OrderedCollection` (S29) adds the order through `skos:memberList`, whose value is an `rdf:List` (S34).

<!-- pagecheck: skip -->
```csharp
public static OWLOntology DeclareCollection(this OWLOntology ontology, OWLNamedIndividual collection, OWLNamedIndividual[] concepts, OWLLiteral[] labels=null, OWLNamedIndividual conceptScheme=null, bool ordered=false)
```

`DeclareCollection` declares the collection, asserts it a `skos:Collection` (or a `skos:OrderedCollection` when `ordered` is true) and asserts `skos:member` towards every concept, which it also declares as a concept unless it is a collection: a collection may hold collections, as long as they are declared first (S37 keeps collections and concepts apart). The labels become `skos:prefLabel`, one per language; the scheme is asserted with `skos:inScheme`. A null collection, a null or empty array of concepts, or 2 labels in one language throw an `OWLException`. What an ordered collection cannot keep is the order: `skos:memberList` would need an `rdf:List`, which is outside OWL 2 DL, so the helper writes the members and the class, not the sequence.

The 3 blends of the file, linked to their wines by `vr:blend`:

<div class="pair" markdown="1">

```manchester
Individual: vrd:rosso-2021-blend
    Types: skos:OrderedCollection
    Facts: skos:member vrd:sangiovese, skos:member vrd:canaiolo, skos:inScheme vrd:grapes
    Annotations: skos:prefLabel "Blend of the Vallerosa Red"@EN

Individual: vrd:rosso-2021
    Facts: vr:blend vrd:rosso-2021-blend
```

```functional
ClassAssertion( skos:OrderedCollection vrd:rosso-2021-blend )
ObjectPropertyAssertion( skos:member vrd:rosso-2021-blend vrd:sangiovese )
ObjectPropertyAssertion( skos:member vrd:rosso-2021-blend vrd:canaiolo )
ObjectPropertyAssertion( skos:inScheme vrd:rosso-2021-blend vrd:grapes )
ObjectPropertyAssertion( vr:blend vrd:rosso-2021 vrd:rosso-2021-blend )
AnnotationAssertion( skos:prefLabel vrd:rosso-2021-blend "Blend of the Vallerosa Red"@EN )
```

```xml
<ClassAssertion>
  <Class IRI="http://www.w3.org/2004/02/skos/core#OrderedCollection" />
  <NamedIndividual IRI="https://vallerosa.example/id/rosso-2021-blend" />
</ClassAssertion>
<ObjectPropertyAssertion>
  <ObjectProperty IRI="http://www.w3.org/2004/02/skos/core#member" />
  <NamedIndividual IRI="https://vallerosa.example/id/rosso-2021-blend" />
  <NamedIndividual IRI="https://vallerosa.example/id/sangiovese" />
</ObjectPropertyAssertion>
<ObjectPropertyAssertion>
  <ObjectProperty IRI="http://www.w3.org/2004/02/skos/core#member" />
  <NamedIndividual IRI="https://vallerosa.example/id/rosso-2021-blend" />
  <NamedIndividual IRI="https://vallerosa.example/id/canaiolo" />
</ObjectPropertyAssertion>
<ObjectPropertyAssertion>
  <ObjectProperty IRI="http://www.w3.org/2004/02/skos/core#inScheme" />
  <NamedIndividual IRI="https://vallerosa.example/id/rosso-2021-blend" />
  <NamedIndividual IRI="https://vallerosa.example/id/grapes" />
</ObjectPropertyAssertion>
<ObjectPropertyAssertion>
  <ObjectProperty IRI="https://vallerosa.example/vocab#blend" />
  <NamedIndividual IRI="https://vallerosa.example/id/rosso-2021" />
  <NamedIndividual IRI="https://vallerosa.example/id/rosso-2021-blend" />
</ObjectPropertyAssertion>
<AnnotationAssertion>
  <AnnotationProperty IRI="http://www.w3.org/2004/02/skos/core#prefLabel" />
  <IRI>https://vallerosa.example/id/rosso-2021-blend</IRI>
  <Literal xml:lang="EN">Blend of the Vallerosa Red</Literal>
</AnnotationAssertion>
```

```csharp
OWLNamedIndividual grapes = new RDFResource(vrd + "grapes").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual rossoBlend = new RDFResource(vrd + "rosso-2021-blend").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual sangiovese = new RDFResource(vrd + "sangiovese").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual canaiolo = new RDFResource(vrd + "canaiolo").ToEntity<OWLNamedIndividual>();

OWLLiteral blendName = new OWLLiteral(new RDFPlainLiteral("Blend of the Vallerosa Red", "en"));

vallerosa.DeclareCollection(rossoBlend, new[] { sangiovese, canaiolo }, new[] { blendName }, grapes, ordered: true);
```

</div>

The file already holds this blend. Since OWLSharp 5.2 a declaration does not look for an equal axiom: declaring one again adds a copy, which the reasoner, the validator, the profiler and the export drop on their own, while a direct read of the assertions sees it until `DeduplicateAsync` drops it on demand:

```csharp
await vallerosa.DeduplicateAsync();
```

`GetCollectionsInScheme(scheme)` lists the collections of a scheme and `CheckHasCollection(scheme, collection)` tells whether one is among them; the members are the `skos:member` assertions of the collection:

```csharp
OWLObjectProperty member = RDFVocabulary.SKOS.MEMBER.ToEntity<OWLObjectProperty>();

foreach (OWLNamedIndividual blend in vallerosa.GetCollectionsInScheme(grapes))
{
    OWLNamedIndividualView blendView = new OWLNamedIndividualView(blend, vallerosa);
    List<string> members = (await blendView.ObjectAssertionsAsync())
        .Where(assertion => assertion.ObjectPropertyExpression.GetIRI().Equals(member.GetIRI()))
        .Select(assertion => assertion.TargetIndividualExpression.GetIRI().ToString().Replace(vrd.ToString(), "vrd:"))
        .ToList();
    Console.WriteLine($"{blend.GetIRI().ToString().Replace(vrd.ToString(), "vrd:")}: {string.Join(", ", members)}");
}
```

<div class="result" markdown="1">

```
vrd:rosso-2021-blend: vrd:sangiovese, vrd:canaiolo
vrd:bianco-2023-blend: vrd:trebbiano, vrd:malvasia
vrd:vinsanto-2015-blend: vrd:malvasia, vrd:trebbiano
```

</div>

The members come back in the order they were written, which is the order of the blend only because the generator wrote them so: nothing in OWL promises it. The Vin Santo shows the point: the RDFSharp catalog lists Malvasia before Trebbiano, the Le Crete White the other way round, and only the `rdf:List` of the catalog says so for certain.
