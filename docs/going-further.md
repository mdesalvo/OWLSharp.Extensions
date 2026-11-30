---
title: Going further
permalink: /going-further/
tagline: Where the story continues
lede: The Vallerosa ontology now knows how its grapes and styles fall into families, when its wines were made and sold, where its vineyards and its shops lie. Here is where to go next.
---

## The ontology underneath: OWLSharp

Everything the helpers of this library write is OWL2: concepts and geometries are named individuals, the links between them object property assertions, the dates and the coordinates literals. Everything the [OWLSharp manual](https://mdesalvo.github.io/OWLSharp/) shows applies to it. The reasoner of OWLSharp deduces from it, together with the T-BOX of SKOS, OWL-TIME and GeoSPARQL that the `Initialize...` methods add; the profiler and the validator of OWLSharp read it; the 3 syntaxes write it. [RDFSharp](https://mdesalvo.github.io/RDFSharp/) is one step further down: an ontology turned into an RDF graph answers SPARQL, the GeoSPARQL functions included.

## The standards

The library implements W3C and OGC standards; when in doubt about what something means, they are the final word. Its embedded copies of their ontologies, with their sources and licenses, are listed in the `THIRD-PARTY-NOTICES.md` file of the package.

| Standard | What it defines |
|---|---|
| [SKOS Reference](https://www.w3.org/TR/skos-reference/) | concepts, schemes, labels, notations, semantic and mapping relations, collections; SKOS-XL labels in its appendix |
| [SKOS Primer](https://www.w3.org/TR/skos-primer/) | how SKOS is meant to be used, with examples |
| [Time Ontology in OWL](https://www.w3.org/TR/owl-time/) | instants and intervals, positions and durations, temporal reference systems, the relations of Allen |
| [GeoSPARQL 1.1](https://docs.ogc.org/is/22-047r1/22-047r1.html) | features and geometries, their WKT and GML literals, the topological relations and functions |
| [Simple Features](https://www.ogc.org/standard/sfa/) (ISO 19125) | points, lines and polygons with the relations between them that the GEO helpers check |

## Help and contributions

Questions, bugs and ideas are welcome as [GitHub issues](https://github.com/mdesalvo/OWLSharp.Extensions/issues).
