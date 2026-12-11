---
title: Spatial relations
permalink: /geo/relations/
tagline: Near, north of, within, touching, crossing
lede: 2 shapes on a map stand to each other in a few plain ways. One holds the other, they share a border, a line runs through an area, one lies north of the other. The library answers for a pair of features, or lists every feature that stands to a given one in a given way.
---

> The [GeoSPARQL chapter](https://mdesalvo.github.io/RDFSharp/query/geosparql/) of the RDFSharp manual asks 2 questions of its map with `geof:sfContains` and `geof:sfTouches`: which subzone a plot offered by a farmer falls in, which subzones share a border. Here they are asked of the ontology, together with the ones the sales office asks next.
{: .story}

## Where the new plot falls

A farmer offers the cooperative a vineyard at longitude 11.355, latitude 43.365. Which subzone would it join? 10 methods check one relation between 2 features, or between a feature and a geometry literal:

<!-- pagecheck: skip -->
```csharp
public static Task<bool> CheckContainsAsync(OWLOntology ontology, OWLNamedIndividual fromFeatureUri, OWLNamedIndividual toFeatureUri)
public static Task<bool> CheckContainsAsync(OWLOntology ontology, OWLNamedIndividual fromFeatureUri, OWLLiteral toFeatureLiteral)
```

Each one is true when the relation holds between the default geometries of the 2 features (the first other geometry of a feature with no default), false otherwise, false too when either has no geometry; a null argument throws an `OWLException`. The relations are those of Simple Features, the ones the `geof:sf...` functions of GeoSPARQL compute; the table at the end of this page lists them all.

```csharp
using OWLSharp;
using OWLSharp.Ontology;
using OWLSharp.Extensions.GEO;
using RDFSharp.Model;

OWLOntology vallerosa = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa-linked.owx");
await vallerosa.InitializeGEOAsync();

RDFNamespace vrd = new RDFNamespace("vrd", "https://vallerosa.example/id/");

OWLNamedIndividual hilltop = new RDFResource(vrd + "poggio").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual northHill = new RDFResource(vrd + "colle-nord").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual plain = new RDFResource(vrd + "piana").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual[] subzones = { hilltop, northHill, plain };

OWLLiteral offeredPlot = new OWLLiteral(new RDFTypedLiteral("POINT (11.355 43.365)", RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT));

foreach (OWLNamedIndividual subzone in subzones)
    Console.WriteLine($"{subzone.GetIRI()} | contains the plot: {await GEOHelper.CheckContainsAsync(vallerosa, subzone, offeredPlot)}");
```

<div class="result" markdown="1">

```
https://vallerosa.example/id/poggio | contains the plot: False
https://vallerosa.example/id/colle-nord | contains the plot: True
https://vallerosa.example/id/piana | contains the plot: False
```

</div>

North Hill, as in the RDFSharp manual.

## Which subzones share a border

5 methods turn a relation into a search. They take a feature or a geometry literal and list every feature of the ontology that stands to it in that way:

| Method | Lists the features that the given one |
|---|---|
| `GetFeaturesTouchedByAsync` | touches: they meet on their edges, their insides do not meet |
| `GetFeaturesWithinAsync` | contains: they lie inside it |
| `GetFeaturesCrossedByAsync` | crosses: a line runs through them and out of them, or through and out of the line |
| `GetFeaturesOverlappedByAsync` | overlaps: 2 shapes of the same kind share part of their inside, each with a part of its own |
| `GetFeaturesIntersectedByAsync` | intersects: they have at least one point in common, edges included |

The search starts from the default geometry of the feature or, when it has none, from its first other geometry. It compares it with the default geometry of every other feature (its first other one when it has none): the list answers as the checks of the previous section do, one answer per feature. The answer is null when the feature has no geometry. The features searched are the individuals of `geo:Feature`, asserted as such or through a subclass.

```csharp
foreach (OWLNamedIndividual subzone in subzones)
    Console.WriteLine($"{subzone.GetIRI()} | {string.Join(", ", (await GEOHelper.GetFeaturesTouchedByAsync(vallerosa, subzone)).Select(neighbour => neighbour.GetIRI()))}");
```

<div class="result" markdown="1">

```
https://vallerosa.example/id/poggio | https://vallerosa.example/id/colle-nord, https://vallerosa.example/id/piana
https://vallerosa.example/id/colle-nord | https://vallerosa.example/id/poggio, https://vallerosa.example/id/piana
https://vallerosa.example/id/piana | https://vallerosa.example/id/poggio, https://vallerosa.example/id/colle-nord
```

</div>

Each subzone borders the other 2. The vineyards are not in the lists: they lie inside the subzones, away from the borders.

## What lies in each subzone

```csharp
foreach (OWLNamedIndividual subzone in subzones)
    Console.WriteLine($"{subzone.GetIRI()} | {string.Join(", ", (await GEOHelper.GetFeaturesWithinAsync(vallerosa, subzone)).Select(inside => inside.GetIRI()))}");
```

<div class="result" markdown="1">

```
https://vallerosa.example/id/poggio | https://vallerosa.example/id/vigna-poggio-sangiovese, https://vallerosa.example/id/vigna-poggio-canaiolo
https://vallerosa.example/id/colle-nord | https://vallerosa.example/id/vigna-colle-trebbiano, https://vallerosa.example/id/vigna-colle-malvasia
https://vallerosa.example/id/piana | https://vallerosa.example/id/vallerosa, https://vallerosa.example/id/vigna-piana-vermentino, https://vallerosa.example/id/vigna-piana-sangiovese
```

</div>

2 vineyards in each subzone, as `vr:partOf` says; the cellar lies in The Plain. Geometry and facts agree here, but they are separate: the ontology does not deduce `vr:partOf` from the map, nor the map from `vr:partOf`.

## What the van passes through

The van round is a line from the cellar to Pisa, by way of Siena and Florence. The office wants to know which subzones and vineyards it drives through and which shops it serves:

```csharp
OWLNamedIndividual vanRound = new RDFResource(vrd + "van-route").ToEntity<OWLNamedIndividual>();

Console.WriteLine($"crosses: {string.Join(", ", (await GEOHelper.GetFeaturesCrossedByAsync(vallerosa, vanRound)).Select(feature => feature.GetIRI()))}");
Console.WriteLine($"touches: {string.Join(", ", (await GEOHelper.GetFeaturesTouchedByAsync(vallerosa, vanRound)).Select(feature => feature.GetIRI()))}");
Console.WriteLine($"intersects: {string.Join(", ", (await GEOHelper.GetFeaturesIntersectedByAsync(vallerosa, vanRound)).Select(feature => feature.GetIRI()))}");
```

<div class="result" markdown="1">

```
crosses: https://vallerosa.example/id/colle-nord, https://vallerosa.example/id/piana, https://vallerosa.example/id/vigna-colle-trebbiano
touches: https://vallerosa.example/id/vallerosa, https://vallerosa.example/id/cantinetta-torre
intersects: https://vallerosa.example/id/vallerosa, https://vallerosa.example/id/colle-nord, https://vallerosa.example/id/piana, https://vallerosa.example/id/vigna-colle-trebbiano, https://vallerosa.example/id/enoteca-del-campo, https://vallerosa.example/id/bottega-arno, https://vallerosa.example/id/cantinetta-torre
```

</div>

The round crosses The Plain and North Hill; on its way to Florence it also crosses the Trebbiano vineyard of North Hill. A line touches only with its 2 ends: the cellar where it starts and the shop in Pisa where it stops. The shops of Siena and Florence lie on the line, not at its ends: the round intersects them without touching them. No feature of Vallerosa overlaps another: the subzones only share borders, the vineyards lie wholly inside them.

## Close to the cellar

A buyer visiting the cellar has an hour before the train. What can be seen within 5 km?

<!-- pagecheck: skip -->
```csharp
public static async Task<List<OWLNamedIndividual>> GetFeaturesNearBy(OWLOntology ontology, OWLNamedIndividual featureUri, double distanceMeters)
public static async Task<List<OWLNamedIndividual>> GetFeaturesNearBy(OWLOntology ontology, OWLLiteral featureLiteral, double distanceMeters)
```

`GetFeaturesNearBy` measures from the centroid of the feature, the point the [previous chapter]({{ '/geo/measures/' | relative_url }}) computes: it lists every other feature with a geometry within the given distance of it, in metres. A feature counts as soon as any point of it is close enough: a subzone whose border passes nearby is near. The answer is null when the feature has no geometry. Its name has no `Async`, although it is awaited like the others.

```csharp
OWLNamedIndividual cellar = new RDFResource(vrd + "vallerosa").ToEntity<OWLNamedIndividual>();

foreach (OWLNamedIndividual feature in await GEOHelper.GetFeaturesNearBy(vallerosa, cellar, 5000))
    Console.WriteLine(feature.GetIRI());
```

<div class="result" markdown="1">

```
https://vallerosa.example/id/poggio
https://vallerosa.example/id/colle-nord
https://vallerosa.example/id/piana
https://vallerosa.example/id/vigna-colle-trebbiano
https://vallerosa.example/id/vigna-colle-malvasia
https://vallerosa.example/id/vigna-piana-vermentino
https://vallerosa.example/id/vigna-piana-sangiovese
https://vallerosa.example/id/van-route
https://vallerosa.example/id/enoteca-del-campo
```

</div>

The 3 subzones, 4 of the 6 vineyards, the van round (which starts at the cellar) and the shop in Siena. The vineyards of Hilltop are farther west.

## North of the cellar

The sales office splits the shops between 2 agents, one for the north and one for the south. `GetFeaturesDirectionAsync` lists the features in a direction from a feature:

<!-- pagecheck: skip -->
```csharp
public static async Task<List<OWLNamedIndividual>> GetFeaturesDirectionAsync(OWLOntology ontology, OWLNamedIndividual featureUri, GEOEnums.GeoDirections geoDirection)
public static async Task<List<OWLNamedIndividual>> GetFeaturesDirectionAsync(OWLOntology ontology, OWLLiteral featureLiteral, GEOEnums.GeoDirections geoDirection)
```

`GEOEnums.GeoDirections` has the 4 cardinal directions and the 4 between them: `North`, `East`, `South`, `West`, `NorthEast`, `NorthWest`, `SouthEast`, `SouthWest`. The method compares the points of the shapes one by one: a feature is north of another when any of its points lies north of any point of the other, north-east when one of its points lies both north and east of one point of the other. The feature itself is left out; the answer is null when it has no geometry.

```csharp
foreach (OWLNamedIndividual feature in await GEOHelper.GetFeaturesDirectionAsync(vallerosa, cellar, GEOEnums.GeoDirections.North))
    Console.WriteLine(feature.GetIRI());
```

<div class="result" markdown="1">

```
https://vallerosa.example/id/poggio
https://vallerosa.example/id/colle-nord
https://vallerosa.example/id/piana
https://vallerosa.example/id/vigna-poggio-sangiovese
https://vallerosa.example/id/vigna-poggio-canaiolo
https://vallerosa.example/id/vigna-colle-trebbiano
https://vallerosa.example/id/vigna-colle-malvasia
https://vallerosa.example/id/van-route
https://vallerosa.example/id/bottega-arno
https://vallerosa.example/id/cantinetta-torre
https://vallerosa.example/id/due-torri
https://vallerosa.example/id/navigli
```

</div>

4 shops are north of the cellar: Florence, Pisa, Bologna and Milan. The answer holds more than the shops, because "any point" is generous with large shapes: The Plain, around the cellar, has points on every side of it and is in all 8 directions; the van round, which reaches Florence, is north and south of it at once. For points, such as the shops, the answer is the plain one. [Where grapes grow and wines go]({{ '/geo/distribution/' | relative_url }}) gives each shop its direction.

## Every check at a glance

| Method | True when the first feature ... the second |
|---|---|
| `CheckIsEqualToAsync` | covers the same points as |
| `CheckIsDisjointFromAsync` | has no point in common with |
| `CheckIsIntersectedByAsync` | has at least one point in common with |
| `CheckIsTouchedByAsync` | meets only on the edges of |
| `CheckIsCrossedByAsync` | is run through by, when one of the 2 is a line |
| `CheckIsOverlappedByAsync` | shares part of its inside with, each keeping a part of its own |
| `CheckIsWithinAsync` | lies inside, not wholly on the edge of |
| `CheckContainsAsync` | has inside |
| `CheckIsCoveredByAsync` | has no point outside |
| `CheckCoversAsync` | has every point of |

Disjoint is the opposite of intersects; equals, touches, crosses and overlaps hold both ways; within and contains are each other's reverse, as are covered by and covers. Covered by differs from within only for a shape that lies wholly on the edge: a path running along the border of a subzone is covered by the subzone, not within it.

```csharp
OWLNamedIndividual hilltopSangiovese = new RDFResource(vrd + "vigna-poggio-sangiovese").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual sienaShop = new RDFResource(vrd + "enoteca-del-campo").ToEntity<OWLNamedIndividual>();

Console.WriteLine($"the Hilltop Sangiovese vineyard is within Hilltop: {await GEOHelper.CheckIsWithinAsync(vallerosa, hilltopSangiovese, hilltop)}");
Console.WriteLine($"Hilltop covers it: {await GEOHelper.CheckCoversAsync(vallerosa, hilltop, hilltopSangiovese)}");
Console.WriteLine($"Hilltop is touched by The Plain: {await GEOHelper.CheckIsTouchedByAsync(vallerosa, hilltop, plain)}");
Console.WriteLine($"Hilltop is disjoint from The Plain: {await GEOHelper.CheckIsDisjointFromAsync(vallerosa, hilltop, plain)}");
Console.WriteLine($"The Plain is crossed by the van round: {await GEOHelper.CheckIsCrossedByAsync(vallerosa, plain, vanRound)}");
Console.WriteLine($"the Siena shop is touched by the van round: {await GEOHelper.CheckIsTouchedByAsync(vallerosa, sienaShop, vanRound)}");
Console.WriteLine($"the Siena shop is intersected by the van round: {await GEOHelper.CheckIsIntersectedByAsync(vallerosa, sienaShop, vanRound)}");
```

<div class="result" markdown="1">

```
the Hilltop Sangiovese vineyard is within Hilltop: True
Hilltop covers it: True
Hilltop is touched by The Plain: True
Hilltop is disjoint from The Plain: False
The Plain is crossed by the van round: True
the Siena shop is touched by the van round: False
the Siena shop is intersected by the van round: True
```

</div>

Sharing a border is touching, not overlapping: Hilltop and The Plain are not disjoint, since their border belongs to both.
