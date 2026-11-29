---
title: Time at a glance
permalink: /time/
eyebrow: Time
tagline: When things happen and how long they last
lede: "The TIME part of OWLSharp.Extensions speaks OWL-TIME, the W3C ontology of temporal entities: it places the harvests, the ageing and the sales of the cooperative in time, compares them, deduces how they follow one another and finds the relations that contradict each other."
---

## What you find here

Everything lives in the `OWLSharp.Extensions.TIME` namespace, next to the ontology, reasoner and validator namespaces of OWLSharp it works with.

<!-- pagecheck: skip -->
```csharp
using OWLSharp.Ontology;
using OWLSharp.Extensions.TIME;
```

The first chapter gives a feature its instants and intervals and reads them back. The second shows the other ways of saying when: a year with no month, a number of seconds, millions of years, a length with no dates, an ordinal scale of geologic eras. The third compares 2 intervals in the 13 relations of Allen. The last 2 work on the relations the ontology asserts: the reasoner deduces the ones that follow, the validator finds the ones that clash.

{% include layer-cards.html group="Time" %}

## Where the times come from

Every example loads [vallerosa-linked.owx]({{ '/assets/data/vallerosa-linked.owx' | relative_url }}) and calls `InitializeTIMEAsync`. The file gives each wine its harvest, the Reserve its barrel ageing, the Vin Santo its drying and its ageing in the cask, each sale of 2025 its day, as listed in [Meet Vallerosa]({{ '/vallerosa/' | relative_url }}). Every interval has a beginning and an end with a date; no relation between intervals is written, so the reasoner and the validator start from the ones each chapter adds.
