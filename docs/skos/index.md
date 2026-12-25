---
title: Vocabularies at a glance
permalink: /skos/
eyebrow: Vocabularies
tagline: How grapes, styles and soils fall into families
lede: "The SKOS part of OWLSharp.Extensions speaks SKOS, the W3C vocabulary for thesauri and classification schemes: it files the grapes, the styles and the soils of the cooperative under headings, gives them the names they go by, maps the categories of the 2 wine guides onto each other and finds the mistakes of a scheme."
---

## What you find here

Everything lives in the `OWLSharp.Extensions.SKOS` namespace, next to the ontology, reasoner and validator namespaces of OWLSharp it works with.

<!-- pagecheck: skip -->
```csharp
using OWLSharp.Ontology;
using OWLSharp.Reasoner;
using OWLSharp.Validator;
using OWLSharp.Extensions.SKOS;
```

The first chapter makes a grape a concept of a scheme and shows how a concept differs from a class. The second files concepts under broader ones and links the ones that go together, then reads the whole hierarchy back. The third gives a concept its names: preferred, alternative and hidden labels, SKOS-XL labels with facts of their own, codes; the SKOS reasoner turns the SKOS-XL labels into plain ones. The fourth maps the categories of *Guida ai Calici* onto those of *WineScope* and gathers the grapes of a blend in a collection. The last runs the 14 checks of the SKOS validator on a scheme written in a hurry.

{% include layer-cards.html group="Vocabularies" %}

## Where the concepts come from

Every example loads [vallerosa-linked.owx]({{ '/assets/data/vallerosa-linked.owx' | relative_url }}) and calls `InitializeSKOSAsync`. The file holds 5 concept schemes, as listed in [Meet Vallerosa]({{ '/vallerosa/' | relative_url }}): the grapes of the wine list, the styles of the cooperative, the soils of the valley and the categories of the 2 guides. The grapes stay `vr:Grape` individuals while being concepts; the styles are linked to the wines by `vr:style`, the soils to the subzones and the vineyards by `vr:soil`. Each chapter adds what it needs (a new grape, a name, a mapping) and keeps it to itself.

The helpers of `SKOSHelper` extend `OWLOntology` and take the concepts as `OWLNamedIndividual`s: `vallerosa.DeclareBroaderConcept(sangiovese, blackGrapes)`.
