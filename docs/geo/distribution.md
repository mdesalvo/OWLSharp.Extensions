---
title: Where grapes grow and wines go
permalink: /geo/distribution/
tagline: The shapes meet the rest of the ontology
lede: A helper of GEO answers with features; the rest of the ontology says what those features are, what they grow, what they bought. Put together, they answer the questions of the cooperative's annual meeting, the hectares of each grape and the bottles sold north and south.
---

> The OWLSharp manual knows which grape each wine is made from, the RDFSharp manual how many bottles each shop bought in 2025. The annual meeting of the cooperative wants both on a map: where each grape grows, how much land it takes, which way the bottles go.
{: .story}

## Where the Sangiovese grows

Sangiovese is the grape of the 2 reds of Poggio Alto and of the rosé of Tre Ulivi. `vr:grows` links each vineyard to its grape; `GetFeaturesWithinAsync` gives the vineyards inside each subzone. Together they place the grape on the map, without reading `vr:partOf`:

```csharp
using OWLSharp;
using OWLSharp.Ontology;
using OWLSharp.Extensions.GEO;
using RDFSharp.Model;

OWLOntology vallerosa = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa-linked.owx");
await vallerosa.InitializeGEOAsync();

RDFNamespace vr = new RDFNamespace("vr", "https://vallerosa.example/vocab#");
RDFNamespace vrd = new RDFNamespace("vrd", "https://vallerosa.example/id/");

OWLObjectProperty grows = new RDFResource(vr + "grows").ToEntity<OWLObjectProperty>();
OWLNamedIndividual sangiovese = new RDFResource(vrd + "sangiovese").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual[] subzones =
{
    new RDFResource(vrd + "poggio").ToEntity<OWLNamedIndividual>(),
    new RDFResource(vrd + "colle-nord").ToEntity<OWLNamedIndividual>(),
    new RDFResource(vrd + "piana").ToEntity<OWLNamedIndividual>()
};

foreach (OWLNamedIndividual subzone in subzones)
    foreach (OWLNamedIndividual vineyard in await GEOHelper.GetFeaturesWithinAsync(vallerosa, subzone))
        if (vallerosa.CheckHasAssertionAxiom(new OWLObjectPropertyAssertion(grows, vineyard, sangiovese)))
            Console.WriteLine($"{subzone.GetIRI()} | {vineyard.GetIRI()}");
```

<div class="result" markdown="1">

```
https://vallerosa.example/id/poggio | https://vallerosa.example/id/vigna-poggio-sangiovese
https://vallerosa.example/id/piana | https://vallerosa.example/id/vigna-piana-sangiovese
```

</div>

Hilltop and The Plain grow it; North Hill, on its Sienese clays, grows the white grapes.

## The hectares of each grape

The meeting votes the replanting plan grape by grape, starting from the land each grape has now. The view of `vr:grows`, one of the [views of OWLSharp](https://mdesalvo.github.io/OWLSharp/modeling/views/), gives every planting at once; `GetAreaOfFeatureAsync` gives the area of each vineyard:

```csharp
using System.Globalization;

List<OWLObjectPropertyAssertion> plantings = await new OWLObjectPropertyView(grows, vallerosa).ObjectAssertionsAsync();

OWLNamedIndividual[] grapes =
{
    sangiovese,
    new RDFResource(vrd + "canaiolo").ToEntity<OWLNamedIndividual>(),
    new RDFResource(vrd + "trebbiano").ToEntity<OWLNamedIndividual>(),
    new RDFResource(vrd + "malvasia").ToEntity<OWLNamedIndividual>(),
    new RDFResource(vrd + "vermentino").ToEntity<OWLNamedIndividual>()
};

foreach (OWLNamedIndividual grape in grapes)
{
    double hectares = 0;
    foreach (OWLObjectPropertyAssertion planting in plantings.Where(planting => planting.TargetIndividualExpression.GetIRI().Equals(grape.GetIRI())))
    {
        OWLNamedIndividual vineyard = planting.SourceIndividualExpression.GetIRI().ToEntity<OWLNamedIndividual>();
        hectares += (await GEOHelper.GetAreaOfFeatureAsync(vallerosa, vineyard)).Value / 10000;
    }
    Console.WriteLine($"{grape.GetIRI()} | {hectares.ToString("0.0", CultureInfo.InvariantCulture)} ha");
}
```

<div class="result" markdown="1">

```
https://vallerosa.example/id/sangiovese | 39.6 ha
https://vallerosa.example/id/canaiolo | 10.8 ha
https://vallerosa.example/id/trebbiano | 21.6 ha
https://vallerosa.example/id/malvasia | 10.8 ha
https://vallerosa.example/id/vermentino | 36.0 ha
```

</div>

Sangiovese takes the most land, in 2 vineyards of 2 subzones; Vermentino comes next, from the single largest vineyard of the cooperative, on the sands of The Plain.

## The bottles sold north and south

The sales office has 2 agents, one for the shops north of the cellar and one for those south of it. `GetFeaturesDirectionAsync` sorts the shops; the sales of 2025, each a `vr:Sale` with its shop in `vr:soldTo` and its bottles in `vr:bottles`, give the bottles:

```csharp
OWLNamedIndividual cellar = new RDFResource(vrd + "vallerosa").ToEntity<OWLNamedIndividual>();
OWLObjectProperty soldTo = new RDFResource(vr + "soldTo").ToEntity<OWLObjectProperty>();
OWLDataProperty bottles = new RDFResource(vr + "bottles").ToEntity<OWLDataProperty>();

List<OWLObjectPropertyAssertion> sales = await new OWLObjectPropertyView(soldTo, vallerosa).ObjectAssertionsAsync();
List<OWLDataPropertyAssertion> bottleCounts = await new OWLDataPropertyView(bottles, vallerosa).DataAssertionsAsync();

GEOEnums.GeoDirections[] agentAreas = { GEOEnums.GeoDirections.North, GEOEnums.GeoDirections.South };

foreach (GEOEnums.GeoDirections agentArea in agentAreas)
{
    List<OWLNamedIndividual> featuresThatWay = await GEOHelper.GetFeaturesDirectionAsync(vallerosa, cellar, agentArea);
    int bottlesThatWay = 0;
    foreach (OWLObjectPropertyAssertion sale in sales.Where(sale => featuresThatWay.Any(feature => feature.GetIRI().Equals(sale.TargetIndividualExpression.GetIRI()))))
        bottlesThatWay += int.Parse(bottleCounts.Single(count => count.IndividualExpression.GetIRI().Equals(sale.SourceIndividualExpression.GetIRI())).Literal.Value);
    Console.WriteLine($"{agentArea}: {bottlesThatWay} bottles");
}
```

<div class="result" markdown="1">

```
North: 444 bottles
South: 222 bottles
```

</div>

The list of a direction holds subzones, vineyards and the van round as well, as the [previous chapter]({{ '/geo/relations/' | relative_url }}) shows; only the shops have sales, so the others drop out on their own. 2 bottles out of 3 go north, to Florence, Pisa, Bologna and Milan; the agent of the south has Siena and Rome.
