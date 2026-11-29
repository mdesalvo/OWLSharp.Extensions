---
title: Concept schemes and concepts
permalink: /skos/concepts/
tagline: The headings the cooperative files its grapes under
lede: The wine list of Vallerosa files its grapes under 2 headings, black and white. A heading of that kind is a SKOS concept and the list of headings a concept scheme. Both are individuals, so a grape becomes a concept and stays a grape.
---

> The cooperative prints a new wine list for its 6 shops. In the [Individuals and assertions](https://mdesalvo.github.io/OWLSharp/modeling/assertions/) chapter of the OWLSharp manual each grape became an individual of `vr:Grape`, the same individual as its DBpedia resource: the ontology knows what a grape *is*. The wine list needs something else, the headings the grapes are filed under and the names the trade knows them by.
{: .story}

## A heading is not a class

`vr:RedWine` is a class: its members are wines and every one of them is a `vr:Wine`. "Black grapes" on the wine list is not a class of that kind. Nothing is a black grape the way the Vallerosa Red is a red wine: Sangiovese is *filed under* black grapes. SKOS calls such a heading a concept, an individual of the class `skos:Concept`, with labels and links to other concepts but no members. The [SKOS Reference](https://www.w3.org/TR/skos-reference/) defines SKOS as an OWL Full ontology (section 1.2), so concepts, schemes and the links between them are ordinary individuals and object property assertions; the helpers of `SKOSHelper` write them.

| | An OWL class | A SKOS concept |
|---|---|---|
| is | a class | an individual of `skos:Concept` |
| groups | members, by meaning | other concepts, by filing (`skos:broader`, `skos:narrower`) |
| reasoning | the members of a subclass are members of the superclass | a narrower concept is not an individual of the broader one |
| at Vallerosa | `vr:Grape`, `vr:RedWine` | `vrd:black-grapes`, `vrd:sangiovese` |

The 2 live side by side. `vrd:sangiovese` is a `vr:Grape`, the same individual as `dbr:Sangiovese` and a concept of the wine list, all at once.

## Before the first heading

The helpers write what the cooperative says about its own concepts, the A-BOX. What `skos:Concept` or `skos:broader` mean, the T-BOX of SKOS and SKOS-XL, comes with the library: `InitializeSKOSAsync` imports it from copies embedded in the assembly, never from the network, so the office computer needs no connection.

<!-- pagecheck: skip -->
```csharp
public static async Task InitializeSKOSAsync(this OWLOntology ontology, int timeoutMilliseconds=20000, int cacheMilliseconds=3600000)
```

It adds the 2 imports (`http://www.w3.org/2004/02/skos/core#` and `http://www.w3.org/2008/05/skos-xl#`), the prefixes the ontology has not bound yet and the axioms of SKOS and SKOS-XL, marked as imported. If the ontology already imports either of the 2, it does nothing. The 2 parameters are kept only for compatibility with older versions and have no effect.

```csharp
using OWLSharp;
using OWLSharp.Ontology;
using OWLSharp.Extensions.SKOS;
using RDFSharp.Model;

OWLOntology vallerosa = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa-linked.owx");
await vallerosa.InitializeSKOSAsync();

RDFNamespace vrd = new RDFNamespace("vrd", "https://vallerosa.example/id/");

Console.WriteLine(string.Join(Environment.NewLine, vallerosa.Imports.Select(import => import.IRI)));
```

<div class="result" markdown="1">

```
http://www.w3.org/2004/02/skos/core#
http://www.w3.org/2008/05/skos-xl#
```

</div>

## The wine list of the grapes

A concept scheme (`skos:ConceptScheme`) is one list of headings: the grapes of the wine list, the styles of the cellar shop, the soils of the valley, the categories of a wine guide. The file holds 5 of them. A concept says which scheme it belongs to with `skos:inScheme` and may belong to more than one.

<!-- pagecheck: skip -->
```csharp
public static OWLOntology DeclareConceptScheme(this OWLOntology ontology, OWLNamedIndividual conceptScheme, OWLNamedIndividual[] concepts=null)
```

`DeclareConceptScheme` declares the scheme as a named individual and asserts it a `skos:ConceptScheme`. For each of the concepts it is given, it does the same with `skos:Concept` and asserts `skos:inScheme` from the concept to the scheme. A null scheme throws an `OWLException`. The scheme of the grapes, with its name in the 2 languages of the wine list:

<div class="pair" markdown="1">

```manchester
Individual: vrd:grapes
    Types: skos:ConceptScheme
    Annotations: skos:prefLabel "Vitigni di Vallerosa"@IT, skos:prefLabel "Vallerosa grapes"@EN
```

```functional
ClassAssertion( skos:ConceptScheme vrd:grapes )
AnnotationAssertion( skos:prefLabel vrd:grapes "Vitigni di Vallerosa"@IT )
AnnotationAssertion( skos:prefLabel vrd:grapes "Vallerosa grapes"@EN )
```

```xml
<ClassAssertion>
  <Class IRI="http://www.w3.org/2004/02/skos/core#ConceptScheme" />
  <NamedIndividual IRI="https://vallerosa.example/id/grapes" />
</ClassAssertion>
<AnnotationAssertion>
  <AnnotationProperty IRI="http://www.w3.org/2004/02/skos/core#prefLabel" />
  <IRI>https://vallerosa.example/id/grapes</IRI>
  <Literal xml:lang="IT">Vitigni di Vallerosa</Literal>
</AnnotationAssertion>
<AnnotationAssertion>
  <AnnotationProperty IRI="http://www.w3.org/2004/02/skos/core#prefLabel" />
  <IRI>https://vallerosa.example/id/grapes</IRI>
  <Literal xml:lang="EN">Vallerosa grapes</Literal>
</AnnotationAssertion>
```

```csharp
OWLNamedIndividual grapes = new RDFResource(vrd + "grapes").ToEntity<OWLNamedIndividual>();

OWLAnnotationProperty prefLabel = RDFVocabulary.SKOS.PREF_LABEL.ToEntity<OWLAnnotationProperty>();

vallerosa.DeclareConceptScheme(grapes);
vallerosa.DeclareAnnotationAxiom(new OWLAnnotationAssertion(prefLabel, grapes.GetIRI(), new OWLLiteral(new RDFPlainLiteral("Vitigni di Vallerosa", "it"))));
vallerosa.DeclareAnnotationAxiom(new OWLAnnotationAssertion(prefLabel, grapes.GetIRI(), new OWLLiteral(new RDFPlainLiteral("Vallerosa grapes", "en"))));
```

</div>

The helper gives labels to concepts and collections, not to schemes: a scheme gets its `skos:prefLabel` as a plain annotation assertion. Every call here repeats an axiom the file already has, and `DeclareAssertionAxiom` and `DeclareAnnotationAxiom` never add an axiom twice, so the ontology does not change.

## A new grape in the vineyard

<!-- pagecheck: skip -->
```csharp
public static OWLOntology DeclareConcept(this OWLOntology ontology, OWLNamedIndividual concept, OWLLiteral[] labels=null, OWLNamedIndividual conceptScheme=null)
```

`DeclareConcept` declares the concept and asserts it a `skos:Concept`. Each literal of `labels` becomes a `skos:prefLabel`, its preferred label. With a scheme it also declares the scheme, as `DeclareConceptScheme` would, and asserts `skos:inScheme`. A null concept throws an `OWLException`, as do 2 labels with the same language tag: SKOS allows one preferred label per language (integrity condition S14 of the SKOS Reference).

Poggio Alto is planting Colorino, an old Tuscan grape that gives colour to the blends of Sangiovese. The office adds it to the wine list with one call:

<div class="pair" markdown="1">

```manchester
Individual: vrd:colorino
    Types: skos:Concept
    Facts: skos:inScheme vrd:grapes
    Annotations: skos:prefLabel "Colorino"@IT, skos:prefLabel "Colorino"@EN
```

```functional
ClassAssertion( skos:Concept vrd:colorino )
ObjectPropertyAssertion( skos:inScheme vrd:colorino vrd:grapes )
AnnotationAssertion( skos:prefLabel vrd:colorino "Colorino"@IT )
AnnotationAssertion( skos:prefLabel vrd:colorino "Colorino"@EN )
```

```xml
<ClassAssertion>
  <Class IRI="http://www.w3.org/2004/02/skos/core#Concept" />
  <NamedIndividual IRI="https://vallerosa.example/id/colorino" />
</ClassAssertion>
<ObjectPropertyAssertion>
  <ObjectProperty IRI="http://www.w3.org/2004/02/skos/core#inScheme" />
  <NamedIndividual IRI="https://vallerosa.example/id/colorino" />
  <NamedIndividual IRI="https://vallerosa.example/id/grapes" />
</ObjectPropertyAssertion>
<AnnotationAssertion>
  <AnnotationProperty IRI="http://www.w3.org/2004/02/skos/core#prefLabel" />
  <IRI>https://vallerosa.example/id/colorino</IRI>
  <Literal xml:lang="IT">Colorino</Literal>
</AnnotationAssertion>
<AnnotationAssertion>
  <AnnotationProperty IRI="http://www.w3.org/2004/02/skos/core#prefLabel" />
  <IRI>https://vallerosa.example/id/colorino</IRI>
  <Literal xml:lang="EN">Colorino</Literal>
</AnnotationAssertion>
```

```csharp
OWLNamedIndividual colorino = new RDFResource(vrd + "colorino").ToEntity<OWLNamedIndividual>();

OWLLiteral italianName = new OWLLiteral(new RDFPlainLiteral("Colorino", "it"));
OWLLiteral englishName = new OWLLiteral(new RDFPlainLiteral("Colorino", "en"));

vallerosa.DeclareConcept(colorino, new[] { italianName, englishName }, grapes);
```

</div>

Colorino is a heading and nothing more: it is not a `vr:Grape` yet, because no wine of the catalog is made from it. The first harvest is years away. Someone at the office tries to give it a second English name at once and the helper refuses:

```csharp
OWLLiteral otherEnglishName = new OWLLiteral(new RDFPlainLiteral("Colorino del Valdarno", "en"));

try
{
    vallerosa.DeclareConcept(colorino, new[] { englishName, otherEnglishName }, grapes);
}
catch (OWLException exception)
{
    Console.WriteLine(exception.Message);
}
```

<div class="result" markdown="1">

```
Cannot setup preferred label of concept 'https://vallerosa.example/id/colorino' because having more than one occurrence of the same language tag is not allowed!
```

</div>

The check looks only at the labels of the same call: a preferred label already in the ontology is not compared with the new ones. The [SKOS validator]({{ '/skos/validator/' | relative_url }}) finds a concept with 2 preferred labels in one language, wherever they came from. A name a concept is also known by is an alternative label, the subject of [Labels and notations]({{ '/skos/labels/' | relative_url }}).

## What the wine list holds

| Method | Answers |
|---|---|
| `CheckHasConceptScheme(scheme)` | whether the individual is a `skos:ConceptScheme` |
| `GetConceptsInScheme(scheme)` | the concepts of the scheme |
| `CheckHasConcept(scheme, concept)` | whether the concept is among them |

`GetConceptsInScheme` collects 3 kinds of link: a `skos:inScheme` from an individual that is a `skos:Concept` to the scheme, a `skos:hasTopConcept` from the scheme, a `skos:topConceptOf` to the scheme. A top concept is one at the head of the hierarchy of its scheme; Vallerosa states none, so `skos:inScheme` does all the work here. A collection is not a concept: `GetCollectionsInScheme` lists the [collections]({{ '/skos/mappings/' | relative_url }}) of a scheme.

```csharp
string EnglishLabel(OWLNamedIndividual concept) => vallerosa.GetAnnotationAxiomsOfType<OWLAnnotationAssertion>()
    .First(annotation => annotation.AnnotationProperty.GetIRI().Equals(prefLabel.GetIRI())
                          && annotation.SubjectIRI.Equals(concept.GetIRI().ToString())
                          && annotation.ValueLiteral.Language == "EN")
    .ValueLiteral.Value;

foreach (OWLNamedIndividual concept in vallerosa.GetConceptsInScheme(grapes))
    Console.WriteLine($"{concept.GetIRI()} | {EnglishLabel(concept)}");

Console.WriteLine(vallerosa.CheckHasConcept(grapes, colorino));
```

<div class="result" markdown="1">

```
https://vallerosa.example/id/black-grapes | Black grapes
https://vallerosa.example/id/white-grapes | White grapes
https://vallerosa.example/id/sangiovese | Sangiovese
https://vallerosa.example/id/canaiolo | Canaiolo
https://vallerosa.example/id/trebbiano | Trebbiano
https://vallerosa.example/id/malvasia | Malvasia
https://vallerosa.example/id/vermentino | Vermentino
https://vallerosa.example/id/colorino | Colorino
True
```

</div>

The 2 headings, the 5 grapes of the catalog and Colorino, all at the same level: the scheme does not say which grapes are black and which are white. `skos:broader` does, in the [next chapter]({{ '/skos/hierarchies/' | relative_url }}).
