---
title: Measures and derived geometries
permalink: /geo/measures/
tagline: Distances, lengths, areas and the shapes that follow
lede: A shape in the ontology can be measured in metres and square metres, true on the ground. It can also give rise to new shapes, the area within 100 km of it, its centre, the box around it, which come back as geometry literals the other helpers accept.
---

> The [GeoSPARQL chapter](https://mdesalvo.github.io/RDFSharp/query/geosparql/) of the RDFSharp manual measures the distance of each shop from the cellar and draws the 100 km of the van with SPARQL queries over the map file. Here the map is part of the ontology: one call answers each question; the 100 km become a geometry the ontology can be asked about.
{: .story}

## How far is each shop

Every week the sales office plans the deliveries starting from one question: how far from the cellar is each shop? `GetDistanceBetweenFeaturesAsync` answers it in metres:

<!-- pagecheck: skip -->
```csharp
public static async Task<double?> GetDistanceBetweenFeaturesAsync(OWLOntology ontology, OWLNamedIndividual fromFeatureUri, OWLNamedIndividual toFeatureUri)
public static async Task<double?> GetDistanceBetweenFeaturesAsync(OWLOntology ontology, OWLNamedIndividual fromFeatureUri, OWLLiteral toFeatureLiteral)
public static async Task<double?> GetDistanceBetweenFeaturesAsync(OWLLiteral fromFeatureLiteral, OWLLiteral toFeatureLiteral)
```

The coordinates are degrees of longitude and latitude; a degree of longitude is shorter in Tuscany than at the equator. Before measuring, the library projects both shapes on a plane centred halfway between them (a Lambert azimuthal equal-area projection), where a metre is a metre in every direction: the distances are those on the ground. The distance between 2 features is the shortest between any geometry of the one and any geometry of the other, 0 when they touch or overlap. When either feature has no geometry the answer is null; a null argument throws an `OWLException`.

```csharp
using OWLSharp;
using OWLSharp.Ontology;
using OWLSharp.Extensions.GEO;
using RDFSharp.Model;

OWLOntology vallerosa = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa-linked.owx");
await vallerosa.InitializeGEOAsync();

RDFNamespace vrd = new RDFNamespace("vrd", "https://vallerosa.example/id/");

OWLNamedIndividual cellar = new RDFResource(vrd + "vallerosa").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual[] shops =
{
    new RDFResource(vrd + "enoteca-del-campo").ToEntity<OWLNamedIndividual>(),
    new RDFResource(vrd + "bottega-arno").ToEntity<OWLNamedIndividual>(),
    new RDFResource(vrd + "cantinetta-torre").ToEntity<OWLNamedIndividual>(),
    new RDFResource(vrd + "due-torri").ToEntity<OWLNamedIndividual>(),
    new RDFResource(vrd + "sette-colli").ToEntity<OWLNamedIndividual>(),
    new RDFResource(vrd + "navigli").ToEntity<OWLNamedIndividual>()
};

foreach (OWLNamedIndividual shop in shops)
{
    double? metres = await GEOHelper.GetDistanceBetweenFeaturesAsync(vallerosa, cellar, shop);
    Console.WriteLine($"{shop.GetIRI()} | {Math.Round(metres.Value / 1000)} km");
}
```

<div class="result" markdown="1">

```
https://vallerosa.example/id/enoteca-del-campo | 2 km
https://vallerosa.example/id/bottega-arno | 48 km
https://vallerosa.example/id/cantinetta-torre | 86 km
https://vallerosa.example/id/due-torri | 128 km
https://vallerosa.example/id/sette-colli | 186 km
https://vallerosa.example/id/navigli | 291 km
```

</div>

The shop in Siena is 2 km down the road, the one in Milan a day's drive.

## How long is the van round

The van leaves the cellar, stops in Siena, Florence and Pisa; the driver is paid by the kilometre. `GetLengthOfFeatureAsync` gives the length of a feature in metres:

<!-- pagecheck: skip -->
```csharp
public static async Task<double?> GetLengthOfFeatureAsync(OWLOntology ontology, OWLNamedIndividual featureUri)
public static async Task<double?> GetLengthOfFeatureAsync(OWLLiteral featureLiteral)
```

The length of a line is the sum of its segments, the length of an area is its perimeter, the length of a point is 0. A feature with more than one geometry gets the largest length among them; one with no geometry gets null.

```csharp
OWLNamedIndividual vanRound = new RDFResource(vrd + "van-route").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual hilltop = new RDFResource(vrd + "poggio").ToEntity<OWLNamedIndividual>();

double? vanRoundMetres = await GEOHelper.GetLengthOfFeatureAsync(vallerosa, vanRound);
double? hilltopBorderMetres = await GEOHelper.GetLengthOfFeatureAsync(vallerosa, hilltop);

Console.WriteLine($"van round: {Math.Round(vanRoundMetres.Value / 1000)} km");
Console.WriteLine($"border of Hilltop: {Math.Round(hilltopBorderMetres.Value / 1000)} km");
```

<div class="result" markdown="1">

```
van round: 122 km
border of Hilltop: 20 km
```

</div>

The round measures the straight lines between its stops: the line knows 4 points, not the roads between them.

## How many hectares

The region pays its contribution to the vineyards by the hectare. `GetAreaOfFeatureAsync` gives the area of a feature in square metres; a hectare is 10,000 of them:

<!-- pagecheck: skip -->
```csharp
public static async Task<double?> GetAreaOfFeatureAsync(OWLOntology ontology, OWLNamedIndividual featureUri)
public static async Task<double?> GetAreaOfFeatureAsync(OWLLiteral featureLiteral)
```

The area of a point or of a line is 0. A feature with more than one geometry gets the largest area among them; one with no geometry gets null. The printing below fixes the decimal point, so the output reads the same on any computer:

```csharp
using System.Globalization;

OWLNamedIndividual[] vineyards =
{
    new RDFResource(vrd + "vigna-poggio-sangiovese").ToEntity<OWLNamedIndividual>(),
    new RDFResource(vrd + "vigna-poggio-canaiolo").ToEntity<OWLNamedIndividual>(),
    new RDFResource(vrd + "vigna-colle-trebbiano").ToEntity<OWLNamedIndividual>(),
    new RDFResource(vrd + "vigna-colle-malvasia").ToEntity<OWLNamedIndividual>(),
    new RDFResource(vrd + "vigna-piana-vermentino").ToEntity<OWLNamedIndividual>(),
    new RDFResource(vrd + "vigna-piana-sangiovese").ToEntity<OWLNamedIndividual>()
};

foreach (OWLNamedIndividual vineyard in vineyards)
{
    double? squareMetres = await GEOHelper.GetAreaOfFeatureAsync(vallerosa, vineyard);
    Console.WriteLine($"{vineyard.GetIRI()} | {(squareMetres.Value / 10000).ToString("0.0", CultureInfo.InvariantCulture)} ha");
}
```

<div class="result" markdown="1">

```
https://vallerosa.example/id/vigna-poggio-sangiovese | 21.6 ha
https://vallerosa.example/id/vigna-poggio-canaiolo | 10.8 ha
https://vallerosa.example/id/vigna-colle-trebbiano | 21.6 ha
https://vallerosa.example/id/vigna-colle-malvasia | 10.8 ha
https://vallerosa.example/id/vigna-piana-vermentino | 36.0 ha
https://vallerosa.example/id/vigna-piana-sangiovese | 18.0 ha
```

</div>

## The 100 km of the van

The van delivers for free within 100 km of the cellar. The RDFSharp manual draws that disc inside a query and throws it away at the end; `GetBufferAroundFeatureAsync` gives it as a literal, to keep and to ask about:

<!-- pagecheck: skip -->
```csharp
public static async Task<OWLLiteral> GetBufferAroundFeatureAsync(OWLOntology ontology, OWLNamedIndividual featureUri, double bufferMeters)
public static async Task<OWLLiteral> GetBufferAroundFeatureAsync(OWLLiteral featureLiteral, double bufferMeters)
```

The buffer of a shape is the area of the points within the given distance from it: around a point a disc, around a line a band with round ends, around an area the area grown on every side. The library draws the disc as a polygon of 32 sides and gives it as a WKT literal in WGS84. `GetFeaturesWithinAsync`, which the [next chapter]({{ '/geo/relations/' | relative_url }}) presents, finds the features inside a shape:

```csharp
OWLLiteral deliveryArea = await GEOHelper.GetBufferAroundFeatureAsync(vallerosa, cellar, 100000);

Console.WriteLine(deliveryArea.DatatypeIRI);
foreach (OWLNamedIndividual feature in await GEOHelper.GetFeaturesWithinAsync(vallerosa, deliveryArea))
    if (shops.Any(shop => shop.GetIRI().Equals(feature.GetIRI())))
        Console.WriteLine(feature.GetIRI());
```

<div class="result" markdown="1">

```
http://www.opengis.net/ont/geosparql#wktLiteral
https://vallerosa.example/id/enoteca-del-campo
https://vallerosa.example/id/bottega-arno
https://vallerosa.example/id/cantinetta-torre
```

</div>

Siena, Florence and Pisa are inside, as in the RDFSharp manual. The buffer could become the geometry of a feature of its own, the delivery area of the cooperative, with an ordinary data property assertion of OWLSharp; here it stays a literal.

## The centre of Hilltop, the box around the round

A buffer is one of 5 geometries that follow from a shape. Each method takes the default geometry of the feature, or its first other geometry when it has no default; it gives a WKT literal in WGS84, or null when the feature has no geometry; an empty or invalid shape throws an `OWLException`. Each one also has an overload on a geometry literal.

| Method | Gives | of a point | of a line | of an area |
|---|---|---|---|---|
| `GetBoundaryOfFeatureAsync` | the edge | an empty collection | its 2 ends | its outline, as a line |
| `GetBufferAroundFeatureAsync` | the points within a distance | a disc | a band | a larger area |
| `GetCentroidOfFeatureAsync` | the centre of mass | the point | a point, maybe off the line | a point, maybe outside the area |
| `GetConvexHullOfFeatureAsync` | the smallest convex shape around it | the point | the polygon around its points | the area without its hollows |
| `GetEnvelopeOfFeatureAsync` | the smallest rectangle around it, drawn on the plane of the measures | the point | a rectangle | a rectangle |

The winemakers of Poggio Alto want a meeting point in the middle of Hilltop; the van driver wants the stretch of map that covers the round; the land office wants the border of The Plain as a line:

```csharp
OWLNamedIndividual plain = new RDFResource(vrd + "piana").ToEntity<OWLNamedIndividual>();

Console.WriteLine((await GEOHelper.GetCentroidOfFeatureAsync(vallerosa, hilltop)).Value);
Console.WriteLine((await GEOHelper.GetEnvelopeOfFeatureAsync(vallerosa, vanRound)).Value);
Console.WriteLine((await GEOHelper.GetBoundaryOfFeatureAsync(vallerosa, plain)).Value);
Console.WriteLine((await GEOHelper.GetBoundaryOfFeatureAsync(vallerosa, vanRound)).Value);
```

<div class="result" markdown="1">

```
POINT (11.27259259 43.34999748)
POLYGON ((10.40565997 43.3177658, 10.40124988 43.76835448, 11.33330209 43.76939848, 11.3308 43.31879999, 10.40565997 43.3177658))
LINESTRING (11.29 43.31999999, 11.37 43.31999999, 11.37 43.34999999, 11.3 43.34999999, 11.29 43.31999999)
MULTIPOINT ((11.33 43.33999999), (10.4017 43.72279999))
```

</div>

The shapes are computed on the same plane as the measures and brought back to degrees, rounded to a hundred-millionth: a coordinate may come back as `43.31999999` where the file says `43.32`, about a millimetre away. For the same reason the sides of the envelope are straight on that plane, not along the meridians and the parallels: its 2 western corners differ by a few thousandths of a degree of longitude. The boundary of the round is its 2 ends, the cellar and Pisa: Siena and Florence are on the line, not at its edge.

Every result is a geometry literal, which the literal overloads take back. The convex hull of the round is the area the van circles on its way:

```csharp
OWLLiteral roundHull = await GEOHelper.GetConvexHullOfFeatureAsync(vallerosa, vanRound);
double? roundHullSquareMetres = await GEOHelper.GetAreaOfFeatureAsync(roundHull);

Console.WriteLine($"{Math.Round(roundHullSquareMetres.Value / 1000000)} km²");
```

<div class="result" markdown="1">

```
1744 km²
```

</div>
