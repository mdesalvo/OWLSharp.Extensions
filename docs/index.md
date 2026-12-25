---
title: OWLSharp.Extensions
permalink: /
lede: "OWLSharp.Extensions adds to OWLSharp the LinkedData ontologies of everyday data: SKOS for classification schemes, OWL-TIME for when things happen, GeoSPARQL for where they are. Each one comes with helpers that write its axioms, read them back and answer its questions."
---

<div class="hero" markdown="0">
  <h1>Families, times and places, <em>in plain C#</em></h1>
  <p>An OWL2 ontology says what things are; some questions need more than that. Under which heading a grape is filed, on which days a wine was picked, how far a shop is from the cellar: W3C and OGC have a standard ontology for each; OWLSharp.Extensions speaks them. Every page of this manual shows it on the wine cooperative of the <a href="https://mdesalvo.github.io/OWLSharp/">OWLSharp manual</a>, picked up where that manual leaves it.</p>
</div>

## A first taste

The OWLSharp manual ends with 3 things left untold: how the grapes fall into families, when the wines are made, where the shops are. One ontology, 3 calls to initialize it, 3 questions:

```csharp
using OWLSharp;
using OWLSharp.Ontology;
using OWLSharp.Extensions.SKOS;
using OWLSharp.Extensions.TIME;
using OWLSharp.Extensions.GEO;
using RDFSharp.Model;

OWLOntology vallerosa = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa-linked.owx");
await vallerosa.InitializeSKOSAsync();
await vallerosa.InitializeTIMEAsync();
await vallerosa.InitializeGEOAsync();

RDFNamespace vrd = new RDFNamespace("vrd", "https://vallerosa.example/id/");

OWLNamedIndividual blackGrapes = new RDFResource(vrd + "black-grapes").ToEntity<OWLNamedIndividual>();
RDFResource reserveAgeing = new RDFResource(vrd + "riserva-2019-ageing");
OWLNamedIndividual cellar = new RDFResource(vrd + "vallerosa").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual florenceShop = new RDFResource(vrd + "bottega-arno").ToEntity<OWLNamedIndividual>();

Console.WriteLine($"black grapes: {string.Join(", ", vallerosa.GetNarrowerConcepts(blackGrapes).Select(grape => grape.GetIRI()))}");
Console.WriteLine($"the Reserve aged in oak for {vallerosa.GetExtentOfInterval(reserveAgeing).Days} days");
Console.WriteLine($"Bottega Arno is {Math.Round((await GEOHelper.GetDistanceBetweenFeaturesAsync(vallerosa, cellar, florenceShop)).Value / 1000)} km from the cellar");
```

<div class="result" markdown="1">

```
black grapes: https://vallerosa.example/id/sangiovese, https://vallerosa.example/id/canaiolo
the Reserve aged in oak for 848 days
Bottega Arno is 48 km from the cellar
```

</div>

## 3 parts, one library

OWLSharp.Extensions ships as a NuGet package targeting `netstandard2.0`, `net8.0` and `net10.0`, built on OWLSharp. The T-BOX of each standard comes embedded in it: nothing is downloaded. Its 3 parts work on the same ontology object, each one independent of the others.

<div class="cards">
  <a class="card" href="{{ '/skos/' | relative_url }}"><span class="kind">OWLSharp.Extensions.SKOS</span><h3>Vocabularies</h3><p>Concept schemes, broader and narrower concepts, labels and notations, SKOS-XL, mappings between schemes, collections. A reasoner that brings SKOS-XL labels back to plain ones and a validator with 14 checks.</p></a>
  <a class="card" href="{{ '/time/' | relative_url }}"><span class="kind">OWLSharp.Extensions.TIME</span><h3>Time</h3><p>Instants and intervals in any calendar or scale, the 13 relations of Allen, a reasoner that deduces them and a validator that finds the ones that clash.</p></a>
  <a class="card" href="{{ '/geo/' | relative_url }}"><span class="kind">OWLSharp.Extensions.GEO</span><h3>Space</h3><p>Points, lines and areas in WKT and GML. Distances, lengths, areas, buffers and hulls, the spatial relations of Simple Features, a reasoner that deduces the ones of RCC8 and a validator for shapes and relations.</p></a>
</div>

## The family

<div class="cards">
  <a class="card" href="https://mdesalvo.github.io/RDFSharp/"><span class="kind">RDF</span><h3>RDFSharp</h3><p>RDF graphs and stores, SPARQL queries and updates, SHACL validation. Its manual starts the Vallerosa case.</p></a>
  <a class="card" href="https://mdesalvo.github.io/OWLSharp/"><span class="kind">OWL2</span><h3>OWLSharp</h3><p>OWL2 ontologies, a reasoner, the profiles and a validator. This library is built on it; its manual turns the Vallerosa catalog into an ontology.</p></a>
</div>
