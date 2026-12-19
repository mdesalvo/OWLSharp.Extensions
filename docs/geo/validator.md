---
title: Spatial validation
permalink: /geo/validator/
tagline: A drawing, a deed and whether they agree
lede: A border that crosses itself, coordinates in another system, a plot drawn outside the vineyard the deed puts it in. The spatial validator finds the geometries no query can trust and the relations that contradict each other or the map.
---

> In [Spatial reasoning]({{ '/geo/reasoner/' | relative_url }}) the new plot of North Hill had no shape: the deed said in words that it lies inside the Trebbiano vineyard, the surveyor was due in spring. Spring has come. The surveyor sends a drawing, then another; the sales office wants to know whether the map can take them.
{: .story}

## 8 rules on shapes and relations

`GEOValidator` holds a list of rules, `GEOEnums.GEOValidatorRules`; `GEOValidator.Default` has all 8, while `AddRule` builds a validator with only the ones you choose. `ApplyToOntologyAsync` runs them in parallel and returns the list of `OWLIssue` they found, each with its `Severity`, its `RuleName`, a `Description` that says what should not be there and a `Suggestion` that names the features or the geometry to adjust.

4 rules look at the geometries:

| Rule | Reports | Severity |
|---|---|---|
| `DefaultGeometryAnalysis` | a feature with more than one default geometry: the helpers use one and ignore the others | `Warning` |
| `GeometrySerializationAnalysis` | a WKT or GML literal that cannot be read or declares a system other than WGS84, a W3C `lat` or `long` that gives no position: the helpers count it as absent | `Warning` |
| `GeometryValidityAnalysis` | a shape that is not topologically valid, such as an area whose border crosses itself or a hole outside its area | `Error` |
| `GeometryMismatchAnalysis` | a geometry whose literals describe different shapes, more than a millionth of a degree apart (about 11 centimetres) | `Error` |

The other 4 look at the relations between 2 features, the 3 families of properties of GeoSPARQL:

| Rule | Reports | Severity |
|---|---|---|
| `RCC8RelationAnalysis` | 2 different `geo:rcc8...` relations between the same 2 features | `Error` |
| `EgenhoferRelationAnalysis` | 2 different `geo:eh...` relations between the same 2 features | `Error` |
| `SimpleFeaturesRelationAnalysis` | 2 `geo:sf...` relations between the same 2 features that exclude each other | `Error` |
| `GeometryRelationAnalysis` | a relation of any family that the geometries of its 2 features contradict | `Warning` |

In RCC8 and Egenhofer each relation excludes all the others. Simple Features is looser: `geo:sfIntersects` goes with every relation but `geo:sfDisjoint`, while `geo:sfEquals`, `geo:sfWithin` and `geo:sfContains` go together, since 2 equal features are each within the other. Every other couple is a clash. A relation counts from both its features: "the vineyard is within the subzone" and "the subzone is disjoint from the vineyard" clash, whichever feature each starts from.

```csharp
using OWLSharp;
using OWLSharp.Ontology;
using OWLSharp.Validator;
using OWLSharp.Extensions.GEO;
using RDFSharp.Model;

OWLOntology vallerosa = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa-linked.owx");
await vallerosa.InitializeGEOAsync();

RDFNamespace vrd = new RDFNamespace("vrd", "https://vallerosa.example/id/");

List<OWLIssue> fromTheFile = await GEOValidator.Default.ApplyToOntologyAsync(vallerosa);
Console.WriteLine($"{GEOValidator.Default.Rules.Count} rules, {fromTheFile.Count} issues");
```

<div class="result" markdown="1">

```
8 rules, 0 issues
```

</div>

The 18 features of the file have one geometry each, with the same coordinates in WKT and in GML.

## The first drawing of the surveyor

The deed comes first, as the sales office wrote it before the winter: the new plot lies inside the Trebbiano vineyard, away from its edges. Then comes the drawing. The surveyor typed the 4 corners in WKT, the third before the second; the GML comes out of the instrument, which works in metres on the UTM grid (EPSG:32632):

```csharp
OWLNamedIndividual newPlot = new RDFResource(vrd + "vigna-colle-nuova").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual northHillTrebbiano = new RDFResource(vrd + "vigna-colle-trebbiano").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual firstDrawing = new RDFResource(vrd + "vigna-colle-nuova-drawing-1").ToEntity<OWLNamedIndividual>();

OWLClass feature = RDFVocabulary.GEOSPARQL.FEATURE.ToEntity<OWLClass>();
OWLObjectProperty insideAwayFromBorder = RDFVocabulary.GEOSPARQL.RCC8NTPP.ToEntity<OWLObjectProperty>();
OWLObjectProperty defaultGeometry = RDFVocabulary.GEOSPARQL.DEFAULT_GEOMETRY.ToEntity<OWLObjectProperty>();
OWLDataProperty asWKT = RDFVocabulary.GEOSPARQL.AS_WKT.ToEntity<OWLDataProperty>();
OWLDataProperty asGML = RDFVocabulary.GEOSPARQL.AS_GML.ToEntity<OWLDataProperty>();

vallerosa.DeclareEntity(newPlot);
vallerosa.DeclareEntity(firstDrawing);
vallerosa.DeclareAssertionAxiom(new OWLClassAssertion(feature, newPlot));
vallerosa.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(insideAwayFromBorder, newPlot, northHillTrebbiano));

vallerosa.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(defaultGeometry, newPlot, firstDrawing));
vallerosa.DeclareAssertionAxiom(new OWLDataPropertyAssertion(asWKT, firstDrawing, new OWLLiteral(new RDFTypedLiteral(
    "POLYGON((11.321 43.363, 11.323 43.364, 11.323 43.363, 11.321 43.364, 11.321 43.363))", RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT))));
vallerosa.DeclareAssertionAxiom(new OWLDataPropertyAssertion(asGML, firstDrawing, new OWLLiteral(new RDFTypedLiteral(
    "<gml:Polygon xmlns:gml=\"http://www.opengis.net/gml\" srsName=\"EPSG:32632\"><gml:exterior><gml:LinearRing><gml:posList>688066 4803743 688229 4803747 688225 4803858 688063 4803854 688066 4803743</gml:posList></gml:LinearRing></gml:exterior></gml:Polygon>", RDFModelEnums.RDFDatatypes.GEOSPARQL_GML))));

foreach (OWLIssue issue in await GEOValidator.Default.ApplyToOntologyAsync(vallerosa))
    Console.WriteLine($"{issue.Severity} | {issue.RuleName} | {issue.Description}");
```

<div class="result" markdown="1">

```
Warning | GeometrySerializationAnalysis | There should not be GeoSPARQL geometries with a serialization in a reference system other than WGS84
Error | GeometryValidityAnalysis | There should not be GeoSPARQL geometries that are not topologically valid
```

</div>

With 2 corners swapped the border crosses itself and the plot is a bow tie: it has no area to speak of, which is an error. The `Suggestion` of that issue ends with the point where the border crosses. The GML may well be right, yet the helpers read degrees and would skip it, hence the warning.

Nothing is said about the deed. A shape that is not valid has no defined inside, so it cannot contradict anyone. `GeometryRelationAnalysis` speaks only when both features have a default geometry it can compare; the [W3C coordinates]({{ '/geo/features/#the-gps-of-the-hail-assessor' | relative_url }}) of a feature without one stand for it as a point. It leaves the RCC8 relations alone unless both shapes are areas.

> A WKT literal that starts with the IRI of its reference system, as GeoSPARQL 1.1 allows, cannot be read by the library yet. Such a literal is reported by `GeometrySerializationAnalysis` even when it is right: take the IRI away if it is the one of CRS84, whose coordinates are already longitude first.
{: .warn}

## The second drawing lands next to the first

The surveyor apologizes and sends 4 corners in the right order. The sales office declares them with the helper of [Features and geometries]({{ '/geo/features/' | relative_url }}), which writes the WKT and the GML by itself:

```csharp
GEOArea secondDrawing = new GEOArea(new RDFResource(vrd + "vigna-colle-nuova-drawing-2"),
    [(11.321, 43.363), (11.328, 43.363), (11.328, 43.364), (11.321, 43.364)]);
vallerosa.DeclareAreaFeature(newPlot, secondDrawing);

foreach (OWLIssue issue in await GEOValidator.Default.ApplyToOntologyAsync(vallerosa))
    Console.WriteLine($"{issue.Severity} | {issue.RuleName}");
```

<div class="result" markdown="1">

```
Warning | DefaultGeometryAnalysis
Warning | GeometrySerializationAnalysis
Error | GeometryValidityAnalysis
```

</div>

Declaring a geometry adds it, it does not replace the one before: the plot now has 2 default geometries. Which one the helpers measure is a matter of order. The old drawing has to go, with everything said about it:

```csharp
vallerosa.AssertionAxioms.RemoveAll(assertion =>
    (assertion is OWLObjectPropertyAssertion link && link.TargetIndividualExpression.GetIRI().Equals(firstDrawing.GetIRI()))
     || (assertion is OWLDataPropertyAssertion literal && literal.IndividualExpression.GetIRI().Equals(firstDrawing.GetIRI())));

foreach (OWLIssue issue in await GEOValidator.Default.ApplyToOntologyAsync(vallerosa))
    Console.WriteLine($"{issue.Severity} | {issue.RuleName} | {issue.Suggestion}");
```

<div class="result" markdown="1">

```
Warning | GeometryRelationAnalysis | GEO features 'https://vallerosa.example/id/vigna-colle-nuova' and 'https://vallerosa.example/id/vigna-colle-trebbiano' should be adjusted to have their geometries agree with the spatial relation between them (geo:rcc8ntpp)
```

</div>

## The deed or the drawing

The drawing is now a proper shape in a proper place, so it can be held against the deed. They disagree: the Trebbiano vineyard ends at 11.326 degrees of longitude, the plot at 11.328. The validator cannot tell which of the 2 is wrong, so this is a warning. [Spatial relations]({{ '/geo/relations/' | relative_url }}) gives the rest of the picture:

```csharp
Console.WriteLine($"the plot is within the Trebbiano vineyard: {await GEOHelper.CheckIsWithinAsync(vallerosa, newPlot, northHillTrebbiano)}");
Console.WriteLine($"the plot overlaps the Trebbiano vineyard: {await GEOHelper.CheckIsOverlappedByAsync(vallerosa, newPlot, northHillTrebbiano)}");
```

<div class="result" markdown="1">

```
the plot is within the Trebbiano vineyard: False
the plot overlaps the Trebbiano vineyard: True
```

</div>

A phone call settles it: the drawing is right, the plot takes in a strip beyond the vines. The sales office corrects the deed from `geo:rcc8ntpp` to `geo:rcc8po`, partially overlaps:

```csharp
OWLObjectProperty partiallyOverlaps = RDFVocabulary.GEOSPARQL.RCC8PO.ToEntity<OWLObjectProperty>();

vallerosa.AssertionAxioms.RemoveAll(assertion =>
    assertion is OWLObjectPropertyAssertion relation
     && relation.ObjectPropertyExpression.GetIRI().Equals(insideAwayFromBorder.GetIRI())
     && relation.SourceIndividualExpression.GetIRI().Equals(newPlot.GetIRI()));
vallerosa.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(partiallyOverlaps, newPlot, northHillTrebbiano));

Console.WriteLine($"{(await GEOValidator.Default.ApplyToOntologyAsync(vallerosa)).Count} issues");
```

<div class="result" markdown="1">

```
0 issues
```

</div>

The comparison gives the same answers as the checks of `GEOHelper`. Contact and equality are the delicate ones: 2 borders that should coincide but were rounded in different ways no longer touch. Before correcting a `geo:sfTouches` or a `geo:rcc8ec` look at the last decimals of the 2 shapes.

## Reason first, then validate

No drawing is needed to find words that contradict each other. In the notes of an assistant the new plot lies inside the vineyard, the vineyard inside North Hill, both away from the borders; a line further down says that the plot lies inside North Hill along its border. Each line is fine by itself:

```csharp
OWLNamedIndividual northHill = new RDFResource(vrd + "colle-nord").ToEntity<OWLNamedIndividual>();
OWLObjectProperty insideAlongBorder = RDFVocabulary.GEOSPARQL.RCC8TPP.ToEntity<OWLObjectProperty>();

OWLOntology assistantNotes = new OWLOntology();
assistantNotes.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(insideAwayFromBorder, newPlot, northHillTrebbiano));
assistantNotes.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(insideAwayFromBorder, northHillTrebbiano, northHill));
assistantNotes.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(insideAlongBorder, newPlot, northHill));

GEOValidator relationsOnly = new GEOValidator().AddRule(GEOEnums.GEOValidatorRules.RCC8RelationAnalysis);
Console.WriteLine($"before reasoning: {(await relationsOnly.ApplyToOntologyAsync(assistantNotes)).Count} issues");

await GEOReasoner.Default.ApplyToOntologyAsync(assistantNotes);
foreach (OWLIssue issue in await relationsOnly.ApplyToOntologyAsync(assistantNotes))
    Console.WriteLine($"after reasoning: {issue.Suggestion}");
```

<div class="result" markdown="1">

```
before reasoning: 0 issues
after reasoning: GEO features 'https://vallerosa.example/id/vigna-colle-nuova' and 'https://vallerosa.example/id/colle-nord' should be adjusted to not clash on spatial relations (geo:rcc8ntpp VS geo:rcc8tpp)
```

</div>

The [reasoner]({{ '/geo/reasoner/' | relative_url }}) composes the first 2 lines and finds the plot inside North Hill away from its border; the third line says along the border. A region cannot lie both ways, so the validator reports the pair, once, although the reasoner wrote the relations from both sides. The assistant strikes the third line. With the map in order, the [last chapter]({{ '/geo/distribution/' | relative_url }}) can count on it.