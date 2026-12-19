---
title: Space at a glance
permalink: /geo/
eyebrow: Space
tagline: Where things are and how they stand to each other
lede: "The GEO part of OWLSharp.Extensions speaks GeoSPARQL, the OGC standard for spatial data on the Web: it gives the cellar, the subzones, the vineyards, the shops and the van round their shapes, measures them, draws new shapes from them and tells how they stand to each other."
---

## What you find here

Everything lives in the `OWLSharp.Extensions.GEO` namespace, next to the ontology namespace of OWLSharp it works with.

<!-- pagecheck: skip -->
```csharp
using OWLSharp.Ontology;
using OWLSharp.Extensions.GEO;
```

The first chapter turns a place into a feature with a geometry and reads the geometry back. The second measures distances, lengths and areas, then draws the geometries that follow from a shape: a buffer, a centroid, an envelope, a hull, a boundary. The third asks how 2 features stand to each other: near, north of, within, touching, crossing. The fourth deduces how regions stand from the relations the ontology states, with no geometry. The fifth checks the shapes and the relations before anyone relies on them. The last one joins the shapes with the rest of the ontology: the hectares of each grape, the bottles sold in each direction.

{% include layer-cards.html group="Space" %}

## Where the shapes come from

Every example loads [vallerosa-linked.owx]({{ '/assets/data/vallerosa-linked.owx' | relative_url }}) and calls `InitializeGEOAsync`. The file holds 18 features, as listed in [Meet Vallerosa]({{ '/vallerosa/' | relative_url }}): the cellar of the cooperative is a point, the 3 subzones are areas sharing their borders, the 6 vineyards are small areas inside them, each of the 6 shops is a point in its city, the van round is a line from the cellar to the shops of Siena, Florence and Pisa. Each feature has one geometry, written both in WKT and in GML, with its coordinates in WGS84, longitude first.

The declarers, `InitializeGEOAsync` and `GetSpatialFeatureAsync` extend `OWLOntology`. Every other method of `GEOHelper` is static and takes the ontology as its first argument: `GEOHelper.GetDistanceBetweenFeaturesAsync(vallerosa, cellar, shop)`.
