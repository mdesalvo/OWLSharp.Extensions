---
title: Features and geometries
permalink: /geo/features/
tagline: The map on the wall of the sales office, inside the ontology
lede: A place is a feature, its shape on the map is a geometry. The cellar is a point, a subzone an area, the van round a line; each one keeps the classes and the facts it had and gains a shape that the helpers can measure and compare.
---

> In the [GeoSPARQL chapter](https://mdesalvo.github.io/RDFSharp/query/geosparql/) of the RDFSharp manual the sales office has a map on the wall; the map lives in a Turtle file next to the sales. Here it moves into the ontology: the cellar, the subzones, the vineyards, the shops and the van round get their shapes, next to the classes and the facts the OWLSharp manual gave them.
{: .story}

## A point, a line, an area

GeoSPARQL keeps a thing apart from its shape. The thing is a feature (`geo:Feature`): the cellar, the subzone of North Hill, Bottega Arno. Its shape is a geometry (`geo:Geometry`), an individual of its own that holds the coordinates in a literal: WKT, the Well-Known Text of the OGC (`geo:asWKT`), GML, the Geography Markup Language (`geo:asGML`), or both. `geo:defaultGeometry` links a feature to the geometry the helpers use first; `geo:hasGeometry` links it to any other.

| Shape | in C# | Geometry class | At Vallerosa |
|---|---|---|---|
| a point | `GEOPoint` | `sf:Point` | the cellar, the 6 shops |
| a line | `GEOLine` | `sf:LineString` | the van round |
| an area | `GEOArea` | `sf:Polygon` | the 3 subzones, the 6 vineyards |

`sf:` stands for `http://www.opengis.net/ont/sf#`, the namespace of Simple Features, which the Vallerosa file does not bind to a prefix.

The coordinates are in WGS84, the system of GPS, as `(longitude, latitude)` pairs: longitude first, from -180 to 180, then latitude, from -90 to 90. The constructors throw an `OWLException` for a coordinate out of range, for a line with fewer than 2 points or for an area with fewer than 3; an area whose last point is not its first is closed for you.

## Before the first shape

The T-BOX of GeoSPARQL and of Simple Features, the classes and properties that say what a feature, a geometry or a polygon is, comes with the library, next to the small vocabulary of the W3C for latitudes and longitudes. `InitializeGEOAsync` imports them from copies embedded in the assembly:

<!-- pagecheck: skip -->
```csharp
public static async Task InitializeGEOAsync(this OWLOntology ontology)
```

It adds the 3 imports, the prefixes the ontology has not bound yet and the imported axioms, marked as imported; an ontology that already imports one of them does not get it twice.

```csharp
using OWLSharp;
using OWLSharp.Ontology;
using OWLSharp.Extensions.GEO;
using RDFSharp.Model;

OWLOntology vallerosa = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa-linked.owx");
await vallerosa.InitializeGEOAsync();

RDFNamespace vrd = new RDFNamespace("vrd", "https://vallerosa.example/id/");

Console.WriteLine(string.Join(Environment.NewLine, vallerosa.Imports.Select(import => import.IRI)));
```

<div class="result" markdown="1">

```
http://www.opengis.net/ont/geosparql#
http://www.opengis.net/ont/sf#
http://www.w3.org/2003/01/geo/wgs84_pos#
```

</div>

## Where the cellar is

A courier from Milan asks where to pick up the bottles. `GetSpatialFeatureAsync` gives every geometry of a feature:

<!-- pagecheck: skip -->
```csharp
public static async Task<List<GEOEntity>> GetSpatialFeatureAsync(this OWLOntology ontology, OWLNamedIndividual featureURI)
```

It looks for the feature among the individuals of `geo:Feature`, then follows `geo:hasDefaultGeometry` of GeoSPARQL 1.1, `geo:defaultGeometry` of 1.0 and `geo:hasGeometry` with the sub-properties the T-BOX gives it (`geo:hasCentroid`, `geo:hasBoundingBox`) to its geometries, the default one first. Each geometry is read from its WKT literal; it is read from its GML literal when none of the geometries of the feature has a WKT one. It comes back as a `GEOPoint`, a `GEOLine` or a `GEOArea` named after the geometry individual; a shape of another kind, such as a multipolygon, is left out. An individual that is not a feature gives an empty list, as does a feature with no geometry; a null IRI throws an `OWLException`. A geometry whose literal cannot be read counts as absent.

```csharp
OWLNamedIndividual cellar = new RDFResource(vrd + "vallerosa").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual vanRound = new RDFResource(vrd + "van-route").ToEntity<OWLNamedIndividual>();

foreach (GEOEntity geometry in await vallerosa.GetSpatialFeatureAsync(cellar))
    Console.WriteLine($"{geometry.GetType().Name} {geometry} {geometry.ToWKT()}");
foreach (GEOEntity geometry in await vallerosa.GetSpatialFeatureAsync(vanRound))
    Console.WriteLine($"{geometry.GetType().Name} {geometry} {geometry.ToWKT()}");
```

<div class="result" markdown="1">

```
GEOPoint https://vallerosa.example/id/vallerosa-geom POINT (11.33 43.34)
GEOLine https://vallerosa.example/id/van-route-geom LINESTRING (11.33 43.34, 11.3308 43.3188, 11.2558 43.7696, 10.4017 43.7228)
```

</div>

The cellar is at longitude 11.33, latitude 43.34, a few kilometres north of Siena. The round of the van starts there, goes down to the shop in Siena, up to Florence and west to Pisa, where it ends. `ToWKT` and `ToGML` write a geometry in the 2 notations; they are what the declarers below put in `geo:asWKT` and `geo:asGML`:

```csharp
foreach (GEOEntity geometry in await vallerosa.GetSpatialFeatureAsync(cellar))
    Console.WriteLine(geometry.ToGML());
```

<div class="result" markdown="1">

```
<gml:Point xmlns:gml="http://www.opengis.net/gml"><gml:coord><gml:X>11.33</gml:X><gml:Y>43.34</gml:Y></gml:coord></gml:Point>
```

</div>

## A new plot on North Hill

A farmer offers the cooperative a plot on North Hill; the surveyor walks its 4 corners. The plot becomes a feature with an area:

<!-- pagecheck: skip -->
```csharp
public static OWLOntology DeclarePointFeature(this OWLOntology ontology, OWLNamedIndividual featureUri, GEOPoint geoPoint, bool isDefaultGeometry=true)
public static OWLOntology DeclareLineFeature(this OWLOntology ontology, OWLNamedIndividual featureUri, GEOLine geoLine, bool isDefaultGeometry=true)
public static OWLOntology DeclareAreaFeature(this OWLOntology ontology, OWLNamedIndividual featureUri, GEOArea geoArea, bool isDefaultGeometry=true)
```

The 3 declarers work alike. Each declares the feature and the geometry as named individuals, asserts the feature a `geo:Feature` and the geometry a `geo:Geometry` and an `sf:Point`, `sf:LineString` or `sf:Polygon`, links them with `geo:defaultGeometry`, then writes the coordinates in a `geo:asWKT` literal and in a `geo:asGML` one. A null feature or a null geometry throws an `OWLException`.

<div class="pair" markdown="1">

```manchester
Individual: vrd:new-plot
    Types: geo:Feature
    Facts: geo:defaultGeometry vrd:new-plot-geom

Individual: vrd:new-plot-geom
    Types: geo:Geometry, <http://www.opengis.net/ont/sf#Polygon>
    Facts: geo:asWKT "POLYGON ((11.352 43.363, 11.358 43.363, 11.358 43.367, 11.352 43.367, 11.352 43.363))"^^geo:wktLiteral, geo:asGML "<gml:Polygon xmlns:gml=\"http://www.opengis.net/gml\"><gml:outerBoundaryIs><gml:LinearRing><gml:coordinates>11.352,43.363 11.358,43.363 11.358,43.367 11.352,43.367 11.352,43.363</gml:coordinates></gml:LinearRing></gml:outerBoundaryIs></gml:Polygon>"^^geo:gmlLiteral
```

```functional
ClassAssertion( geo:Feature vrd:new-plot )
ClassAssertion( geo:Geometry vrd:new-plot-geom )
ClassAssertion( <http://www.opengis.net/ont/sf#Polygon> vrd:new-plot-geom )
ObjectPropertyAssertion( geo:defaultGeometry vrd:new-plot vrd:new-plot-geom )
DataPropertyAssertion( geo:asWKT vrd:new-plot-geom "POLYGON ((11.352 43.363, 11.358 43.363, 11.358 43.367, 11.352 43.367, 11.352 43.363))"^^geo:wktLiteral )
DataPropertyAssertion( geo:asGML vrd:new-plot-geom "<gml:Polygon xmlns:gml=\"http://www.opengis.net/gml\"><gml:outerBoundaryIs><gml:LinearRing><gml:coordinates>11.352,43.363 11.358,43.363 11.358,43.367 11.352,43.367 11.352,43.363</gml:coordinates></gml:LinearRing></gml:outerBoundaryIs></gml:Polygon>"^^geo:gmlLiteral )
```

```xml
<ClassAssertion>
  <Class IRI="http://www.opengis.net/ont/geosparql#Feature" />
  <NamedIndividual IRI="https://vallerosa.example/id/new-plot" />
</ClassAssertion>
<ClassAssertion>
  <Class IRI="http://www.opengis.net/ont/geosparql#Geometry" />
  <NamedIndividual IRI="https://vallerosa.example/id/new-plot-geom" />
</ClassAssertion>
<ClassAssertion>
  <Class IRI="http://www.opengis.net/ont/sf#Polygon" />
  <NamedIndividual IRI="https://vallerosa.example/id/new-plot-geom" />
</ClassAssertion>
<ObjectPropertyAssertion>
  <ObjectProperty IRI="http://www.opengis.net/ont/geosparql#defaultGeometry" />
  <NamedIndividual IRI="https://vallerosa.example/id/new-plot" />
  <NamedIndividual IRI="https://vallerosa.example/id/new-plot-geom" />
</ObjectPropertyAssertion>
<DataPropertyAssertion>
  <DataProperty IRI="http://www.opengis.net/ont/geosparql#asWKT" />
  <NamedIndividual IRI="https://vallerosa.example/id/new-plot-geom" />
  <Literal datatypeIRI="http://www.opengis.net/ont/geosparql#wktLiteral">POLYGON ((11.352 43.363, 11.358 43.363, 11.358 43.367, 11.352 43.367, 11.352 43.363))</Literal>
</DataPropertyAssertion>
<DataPropertyAssertion>
  <DataProperty IRI="http://www.opengis.net/ont/geosparql#asGML" />
  <NamedIndividual IRI="https://vallerosa.example/id/new-plot-geom" />
  <Literal datatypeIRI="http://www.opengis.net/ont/geosparql#gmlLiteral">&lt;gml:Polygon xmlns:gml="http://www.opengis.net/gml"&gt;&lt;gml:outerBoundaryIs&gt;&lt;gml:LinearRing&gt;&lt;gml:coordinates&gt;11.352,43.363 11.358,43.363 11.358,43.367 11.352,43.367 11.352,43.363&lt;/gml:coordinates&gt;&lt;/gml:LinearRing&gt;&lt;/gml:outerBoundaryIs&gt;&lt;/gml:Polygon&gt;</Literal>
</DataPropertyAssertion>
```

```csharp
OWLNamedIndividual newPlot = new RDFResource(vrd + "new-plot").ToEntity<OWLNamedIndividual>();
GEOArea newPlotCorners = new GEOArea(new RDFResource(vrd + "new-plot-geom"),
    new[] { (11.352, 43.363), (11.358, 43.363), (11.358, 43.367), (11.352, 43.367) });

vallerosa.DeclareAreaFeature(newPlot, newPlotCorners);
```

</div>

4 corners went in, 5 points came out: the WKT of a polygon repeats its first point at the end: the `GEOArea` closed the ring. The plot is a feature and nothing else yet: whether it becomes a `vr:Vineyard` of North Hill is the cooperative's call: an ordinary class assertion of OWLSharp.

## The point the farmer gave

Before the survey, the farmer had given a single point, the one the RDFSharp manual tests against the subzones. It stays with the plot as a second geometry: with `isDefaultGeometry` set to false, the declarer links it with `geo:hasGeometry` instead of `geo:defaultGeometry`:

<div class="pair" markdown="1">

```manchester
Individual: vrd:new-plot
    Types: geo:Feature
    Facts: geo:hasGeometry vrd:new-plot-point

Individual: vrd:new-plot-point
    Types: geo:Geometry, <http://www.opengis.net/ont/sf#Point>
    Facts: geo:asWKT "POINT (11.355 43.365)"^^geo:wktLiteral, geo:asGML "<gml:Point xmlns:gml=\"http://www.opengis.net/gml\"><gml:coord><gml:X>11.355</gml:X><gml:Y>43.365</gml:Y></gml:coord></gml:Point>"^^geo:gmlLiteral
```

```functional
ClassAssertion( geo:Feature vrd:new-plot )
ClassAssertion( geo:Geometry vrd:new-plot-point )
ClassAssertion( <http://www.opengis.net/ont/sf#Point> vrd:new-plot-point )
ObjectPropertyAssertion( geo:hasGeometry vrd:new-plot vrd:new-plot-point )
DataPropertyAssertion( geo:asWKT vrd:new-plot-point "POINT (11.355 43.365)"^^geo:wktLiteral )
DataPropertyAssertion( geo:asGML vrd:new-plot-point "<gml:Point xmlns:gml=\"http://www.opengis.net/gml\"><gml:coord><gml:X>11.355</gml:X><gml:Y>43.365</gml:Y></gml:coord></gml:Point>"^^geo:gmlLiteral )
```

```xml
<ClassAssertion>
  <Class IRI="http://www.opengis.net/ont/geosparql#Feature" />
  <NamedIndividual IRI="https://vallerosa.example/id/new-plot" />
</ClassAssertion>
<ClassAssertion>
  <Class IRI="http://www.opengis.net/ont/geosparql#Geometry" />
  <NamedIndividual IRI="https://vallerosa.example/id/new-plot-point" />
</ClassAssertion>
<ClassAssertion>
  <Class IRI="http://www.opengis.net/ont/sf#Point" />
  <NamedIndividual IRI="https://vallerosa.example/id/new-plot-point" />
</ClassAssertion>
<ObjectPropertyAssertion>
  <ObjectProperty IRI="http://www.opengis.net/ont/geosparql#hasGeometry" />
  <NamedIndividual IRI="https://vallerosa.example/id/new-plot" />
  <NamedIndividual IRI="https://vallerosa.example/id/new-plot-point" />
</ObjectPropertyAssertion>
<DataPropertyAssertion>
  <DataProperty IRI="http://www.opengis.net/ont/geosparql#asWKT" />
  <NamedIndividual IRI="https://vallerosa.example/id/new-plot-point" />
  <Literal datatypeIRI="http://www.opengis.net/ont/geosparql#wktLiteral">POINT (11.355 43.365)</Literal>
</DataPropertyAssertion>
<DataPropertyAssertion>
  <DataProperty IRI="http://www.opengis.net/ont/geosparql#asGML" />
  <NamedIndividual IRI="https://vallerosa.example/id/new-plot-point" />
  <Literal datatypeIRI="http://www.opengis.net/ont/geosparql#gmlLiteral">&lt;gml:Point xmlns:gml="http://www.opengis.net/gml"&gt;&lt;gml:coord&gt;&lt;gml:X&gt;11.355&lt;/gml:X&gt;&lt;gml:Y&gt;43.365&lt;/gml:Y&gt;&lt;/gml:coord&gt;&lt;/gml:Point&gt;</Literal>
</DataPropertyAssertion>
```

```csharp
GEOPoint farmerPoint = new GEOPoint(new RDFResource(vrd + "new-plot-point"), (longitude: 11.355, latitude: 43.365));

vallerosa.DeclarePointFeature(newPlot, farmerPoint, false);
```

</div>

The plot has 2 geometries now, the area first because it is the default:

```csharp
foreach (GEOEntity geometry in await vallerosa.GetSpatialFeatureAsync(newPlot))
    Console.WriteLine($"{geometry.GetType().Name} {geometry} {geometry.ToWKT()}");
```

<div class="result" markdown="1">

```
GEOArea https://vallerosa.example/id/new-plot-geom POLYGON ((11.352 43.363, 11.358 43.363, 11.358 43.367, 11.352 43.367, 11.352 43.363))
GEOPoint https://vallerosa.example/id/new-plot-point POINT (11.355 43.365)
```

</div>

The helpers of the next chapters use the geometries of a feature in 2 ways. A distance is the shortest one between any 2 of them, a length or an area the largest. A relation, a derived geometry and a search that starts from a feature use its default geometry alone, as the rewrite rules of GeoSPARQL do; a feature with no default falls back to its first other geometry.

## The GPS of the hail assessor

Hail has fallen on Hilltop. The assessor of the insurance walks the Sangiovese vineyard, stops where the vines are hit hardest and reads the position off a handheld GPS: 43.352 north, 11.263 east. The report knows nothing of GeoSPARQL. Like much of the Web it uses [Basic Geo](http://www.w3.org/2003/01/geo/wgs84_pos), the older vocabulary of the W3C, where a `SpatialThing` carries its `lat` and its `long` with no geometry in between:

```csharp
OWLNamedIndividual hailSpot = new RDFResource(vrd + "hail-spot").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual hilltopSangiovese = new RDFResource(vrd + "vigna-poggio-sangiovese").ToEntity<OWLNamedIndividual>();

vallerosa.DeclareEntity(hailSpot);
vallerosa.DeclareAssertionAxiom(new OWLClassAssertion(RDFVocabulary.GEO.SPATIAL_THING.ToEntity<OWLClass>(), hailSpot));
vallerosa.DeclareAssertionAxiom(new OWLDataPropertyAssertion(RDFVocabulary.GEO.LAT.ToEntity<OWLDataProperty>(), hailSpot,
    new OWLLiteral(new RDFTypedLiteral("43.352", RDFModelEnums.RDFDatatypes.XSD_DECIMAL))));
vallerosa.DeclareAssertionAxiom(new OWLDataPropertyAssertion(RDFVocabulary.GEO.LONG.ToEntity<OWLDataProperty>(), hailSpot,
    new OWLLiteral(new RDFTypedLiteral("11.263", RDFModelEnums.RDFDatatypes.XSD_DECIMAL))));

foreach (GEOEntity position in await vallerosa.GetSpatialFeatureAsync(hailSpot))
    Console.WriteLine($"{position.GetType().Name} {position} {position.ToWKT()}");
```

<div class="result" markdown="1">

```
GEOPoint https://vallerosa.example/id/hail-spot POINT (11.263 43.352)
```

</div>

The insurance covers the vineyard, not the track beside it. Is the spot inside? How far does the assessor have to carry the damaged grapes to the cellar?

```csharp
bool insideVineyard = await GEOHelper.CheckIsWithinAsync(vallerosa, hailSpot, hilltopSangiovese);
double? toCellar = await GEOHelper.GetDistanceBetweenFeaturesAsync(vallerosa, hailSpot, cellar);

Console.WriteLine($"inside the Sangiovese vineyard: {insideVineyard}");
Console.WriteLine($"{Math.Round(toCellar.Value)} m from the cellar");
```

<div class="result" markdown="1">

```
inside the Sangiovese vineyard: True
5594 m from the cellar
```

</div>

The spot has no geometry, the vineyard and the cellar have theirs: the helpers compare them all the same.

The helpers take an individual of `SpatialThing` or of its subclass `Point` as a feature; its coordinates become a point named after the individual itself. They are a fallback: a feature with a GeoSPARQL geometry that can be read is measured on that one alone. The numbers are degrees, whatever their datatype. A latitude without its longitude counts as absent, as do degrees out of range.

The W3C publishes the vocabulary without saying what kind of property `lat` and `long` are in OWL2, so the library embeds its own OWL2 version, where they are data properties. An ontology that declares them as annotation properties is read too: an annotated coordinate serves where no asserted one exists.

When the report comes as an RDF file that uses `lat` and `long` without declaring them, OWLSharp would drop them. Read the file as a graph and call `InitializeGEOAsync` on that: it joins the file with the T-BOX, where the terms are declared, then gives back the ontology of both.

<!-- pagecheck: skip -->
```csharp
RDFGraph report = await RDFGraph.FromFileAsync(RDFModelEnums.RDFFormats.Turtle, "hail-report.ttl");
OWLOntology hailReport = await report.InitializeGEOAsync();
```

`InitializeSKOSAsync` and `InitializeTIMEAsync` work on a graph in the same way.

## A shape that is not in the ontology

Most methods of the next chapters that take a feature have an overload that takes a geometry literal instead: an `OWLLiteral` typed `geo:wktLiteral` or `geo:gmlLiteral`. It is how they ask about a shape the ontology does not hold, such as the 100 km around the cellar:

```csharp
OWLLiteral sienaShopPoint = new OWLLiteral(new RDFTypedLiteral("POINT (11.3308 43.3188)", RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT));

double? toSienaShop = await GEOHelper.GetDistanceBetweenFeaturesAsync(vallerosa, cellar, sienaShopPoint);

Console.WriteLine($"{Math.Round(toSienaShop.Value)} m");
```

<div class="result" markdown="1">

```
2356 m
```

</div>

The library works in WGS84 only and does not convert between systems. A geometry literal, whether given to a helper or held by the ontology, may name its system or leave it out: in WKT with the IRI of CRS84 or EPSG:4326 in angle brackets (the form of GeoSPARQL) or with an `SRID=4326;` prefix, in GML with an `srsName` ending in `4326` or `CRS84`. Coordinates are written longitude first, except after the IRI of EPSG:4326 (`<http://www.opengis.net/def/crs/EPSG/0/4326> POINT(43.34 11.33)`), whose axis order puts the latitude first: the library turns them round while reading. A literal given to a helper that names another system throws an `OWLException`, as does one that is not a geometry literal at all. A geometry of the ontology whose literal names another system or cannot be read counts as absent: `OWLEvents.OnWarning` names it, the other geometries of its feature still stand, so one bad record never stops a search over the map.
