---
title: Getting started
permalink: /getting-started/
tagline: From an empty project to the first family, date and distance
lede: 3 steps to a console program that loads the Vallerosa ontology, opts in to SKOS, OWL-TIME and GeoSPARQL and asks a question of each.
---

## 1. Install

OWLSharp.Extensions is one NuGet package for `netstandard2.0`, `net8.0` and `net10.0`. It brings [OWLSharp](https://mdesalvo.github.io/OWLSharp/) and [RDFSharp](https://mdesalvo.github.io/RDFSharp/) along, together with NetTopologySuite and ProjNet for the geometry.

```shell
dotnet new console -n Vallerosa
cd Vallerosa
dotnet add package OWLSharp.Extensions
```

## 2. Get the ontology

Download [vallerosa-linked.owx]({{ '/assets/data/vallerosa-linked.owx' | relative_url }}) into the project folder. It is the ontology that every example of this manual uses, written in OWL2/XML: [Meet Vallerosa]({{ '/vallerosa/' | relative_url }}) tells what is inside.

## 3. Ask a question of each part

The file uses the terms of SKOS, OWL-TIME and GeoSPARQL without importing them. A program opts in to each standard with one call, which adds its T-BOX from the copy embedded in the library; it can call one, 2 or all 3.

Replace `Program.cs` with this program:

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

OWLNamedIndividual whiteGrapes = new RDFResource(vrd + "white-grapes").ToEntity<OWLNamedIndividual>();
RDFResource vinSanto = new RDFResource(vrd + "vinsanto-2015");
OWLNamedIndividual cellar = new RDFResource(vrd + "vallerosa").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual milanShop = new RDFResource(vrd + "navigli").ToEntity<OWLNamedIndividual>();

foreach (OWLNamedIndividual grape in vallerosa.GetNarrowerConcepts(whiteGrapes))
    Console.WriteLine($"white grape: {grape.GetIRI()}");
foreach (TIMEInterval interval in vallerosa.GetTemporalFeature(vinSanto).OfType<TIMEInterval>())
    Console.WriteLine($"Vin Santo: {interval} | {interval.Beginning.DateTime:yyyy-MM-dd} | {interval.End.DateTime:yyyy-MM-dd}");

double? toMilan = await GEOHelper.GetDistanceBetweenFeaturesAsync(vallerosa, cellar, milanShop);
Console.WriteLine($"to Milan: {Math.Round(toMilan.Value / 1000)} km");
```

Run it with `dotnet run`:

<div class="result" markdown="1">

```
white grape: https://vallerosa.example/id/trebbiano
white grape: https://vallerosa.example/id/malvasia
white grape: https://vallerosa.example/id/vermentino
Vin Santo: https://vallerosa.example/id/vinsanto-2015-harvest | 2015-09-21 | 2015-09-30
Vin Santo: https://vallerosa.example/id/vinsanto-2015-drying | 2015-09-30 | 2016-01-20
Vin Santo: https://vallerosa.example/id/vinsanto-2015-ageing | 2016-01-20 | 2021-01-20
to Milan: 291 km
```

</div>

The wine list files 3 white grapes; the Vin Santo was picked in September 2015, dried on mats until January and aged 5 years in small casks; the shop in Milan is a day's drive away. The next pages explain each piece: the [concept schemes]({{ '/skos/concepts/' | relative_url }}), the [instants and intervals]({{ '/time/instants-intervals/' | relative_url }}) and the [features and geometries]({{ '/geo/features/' | relative_url }}).
