---
title: Allen relations
permalink: /time/allen-relations/
tagline: One season after another
lede: Between 2 intervals there are 13 ways to stand, no more and no less, from one well before the other to both on the same days. James Allen listed them in 1983 and OWL-TIME names each one. The library checks them on the dates. It also finds the beginning or the end of an interval through them when no date is given.
---

> The Vin Santo of the OWLSharp manual is made by `vrd:appassimento`, the drying of the grapes. Its year at Le Crete is a sequence: the harvest ends, the grapes are laid on mats to dry, the dried grapes are pressed and the wine goes into small casks for 5 years. The winemaker of Le Crete wants the ontology to know the order, not only the dates.
{: .story}

## 13 ways for 2 intervals

For 2 intervals `a` and `b`, each with a beginning and an end, exactly one of 13 relations holds. `TIMEIntervalHelper` checks each one on the coordinates of the 4 instants:

| `a` ... `b` | OWL-TIME | Method | When |
|---|---|---|---|
| before | `time:intervalBefore` | `CheckBefore` | `a` ends before `b` begins |
| after | `time:intervalAfter` | `CheckAfter` | `a` begins after `b` ends |
| meets | `time:intervalMeets` | `CheckMeets` | `a` ends when `b` begins |
| is met by | `time:intervalMetBy` | `CheckMetBy` | `a` begins when `b` ends |
| overlaps | `time:intervalOverlaps` | `CheckOverlaps` | `a` begins first and ends inside `b` |
| is overlapped by | `time:intervalOverlappedBy` | `CheckOverlappedBy` | `a` begins inside `b` and ends after it |
| starts | `time:intervalStarts` | `CheckStarts` | they begin together, `a` ends first |
| is started by | `time:intervalStartedBy` | `CheckStartedBy` | they begin together, `a` ends later |
| is during | `time:intervalDuring` | `CheckDuring` | `a` begins after `b` and ends before it |
| contains | `time:intervalContains` | `CheckContains` | `a` begins before `b` and ends after it |
| finishes | `time:intervalFinishes` | `CheckFinishes` | they end together, `a` begins later |
| is finished by | `time:intervalFinishedBy` | `CheckFinishedBy` | they end together, `a` begins first |
| equals | `time:intervalEquals` | `CheckEquals` | they begin and end together |

4 more methods group them:

| `a` ... `b` | OWL-TIME | Method | When |
|---|---|---|---|
| is in | `time:intervalIn` | `CheckIn` | `a` is during `b`, starts it or finishes it |
| has inside | | `CheckHasInside` | `b` is in `a` |
| is disjoint from | `time:intervalDisjoint` | `CheckDisjoint` | `a` is before or after `b` |
| is not disjoint from | | `CheckNotDisjoint` | any other relation: they share at least one instant |

The methods are static, as those of `TIMEInstantHelper`. They take the ontology, the IRIs of the 2 intervals and an optional calendar. They read each beginning and end with `GetBeginningOfInterval` and `GetEndOfInterval`, so every way of placing an interval of the [previous chapter]({{ '/time/calendars/' | relative_url }}) works. When an interval has no beginning or no end the library can find, every check is false, `CheckNotDisjoint` included: nothing in the ontology says whether the 2 intervals share time.

## The Vin Santo, season by season

The grapes went to dry on the day the harvest ended, into the casks on the day the drying ended: the 3 intervals meet one another.

```csharp
using OWLSharp;
using OWLSharp.Ontology;
using OWLSharp.Extensions.TIME;
using RDFSharp.Model;

OWLOntology vallerosa = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa-linked.owx");
await vallerosa.InitializeTIMEAsync();

RDFNamespace vrd = new RDFNamespace("vrd", "https://vallerosa.example/id/");

RDFResource vinSantoHarvest = new RDFResource(vrd + "vinsanto-2015-harvest");
RDFResource vinSantoDrying = new RDFResource(vrd + "vinsanto-2015-drying");
RDFResource vinSantoAgeing = new RDFResource(vrd + "vinsanto-2015-ageing");

Console.WriteLine($"the harvest meets the drying: {TIMEIntervalHelper.CheckMeets(vallerosa, vinSantoHarvest, vinSantoDrying)}");
Console.WriteLine($"the drying meets the ageing: {TIMEIntervalHelper.CheckMeets(vallerosa, vinSantoDrying, vinSantoAgeing)}");
Console.WriteLine($"the harvest is before the ageing: {TIMEIntervalHelper.CheckBefore(vallerosa, vinSantoHarvest, vinSantoAgeing)}");
Console.WriteLine($"the harvest is disjoint from the drying: {TIMEIntervalHelper.CheckDisjoint(vallerosa, vinSantoHarvest, vinSantoDrying)}");
```

<div class="result" markdown="1">

```
the harvest meets the drying: True
the drying meets the ageing: True
the harvest is before the ageing: True
the harvest is disjoint from the drying: False
```

</div>

The harvest and the drying share 30 September 2015, the last day of one and the first of the other, so they are not disjoint: meeting is a relation of its own, between before and overlapping.

## While the Reserve was in barrel

The relations hold between any 2 intervals, of one wine or of 2. The sales office prepares a page on the cellar for the website and looks for what happened at the same time:

```csharp
RDFResource reserveAgeing = new RDFResource(vrd + "riserva-2019-ageing");
RDFResource redHarvest = new RDFResource(vrd + "rosso-2021-harvest");
RDFResource vermentinoHarvest = new RDFResource(vrd + "vermentino-2023-harvest");
RDFResource whiteHarvest = new RDFResource(vrd + "bianco-2023-harvest");

Console.WriteLine($"the harvest of the Red is during the ageing of the Reserve: {TIMEIntervalHelper.CheckDuring(vallerosa, redHarvest, reserveAgeing)}");
Console.WriteLine($"the harvest of the Vermentino overlaps the one of the White: {TIMEIntervalHelper.CheckOverlaps(vallerosa, vermentinoHarvest, whiteHarvest)}");
Console.WriteLine($"the harvest of the White is in the one of the Vermentino: {TIMEIntervalHelper.CheckIn(vallerosa, whiteHarvest, vermentinoHarvest)}");
```

<div class="result" markdown="1">

```
the harvest of the Red is during the ageing of the Reserve: True
the harvest of the Vermentino overlaps the one of the White: True
the harvest of the White is in the one of the Vermentino: False
```

</div>

In autumn 2021 Poggio Alto picked the grapes of the Red while the Reserve rested in its barrels. In September 2023 the Plain began with the Vermentino on the 4th, North Hill with the White on the 11th; both harvests went on together until the 12th: the Vermentino overlaps the White, which is not in it, because it ends later.

## A season with no first day

The Vin Santo rests in bottle before it goes on sale; the cellar book of Le Crete gives the end of that rest, 20 July 2021. It says that the rest began when the cask ageing ended. That is a relation, not a date: the rest in bottle is met by the ageing. There is no helper for the relations; each one is an object property assertion of OWLSharp:

<div class="pair" markdown="1">

```manchester
Individual: vrd:vinsanto-2015
    Facts: time:hasTime vrd:vinsanto-2015-bottle-rest
Individual: vrd:vinsanto-2015-bottle-rest
    Types: time:Interval
    Facts: time:hasEnd vrd:vinsanto-2015-bottle-rest-end, time:intervalMetBy vrd:vinsanto-2015-ageing
Individual: vrd:vinsanto-2015-bottle-rest-end
    Types: time:Instant
    Facts: time:inXSDDateTimeStamp "2021-07-20T00:00:00Z"^^xsd:dateTimeStamp
```

```functional
ObjectPropertyAssertion( time:hasTime vrd:vinsanto-2015 vrd:vinsanto-2015-bottle-rest )
ClassAssertion( time:Interval vrd:vinsanto-2015-bottle-rest )
ObjectPropertyAssertion( time:hasEnd vrd:vinsanto-2015-bottle-rest vrd:vinsanto-2015-bottle-rest-end )
ClassAssertion( time:Instant vrd:vinsanto-2015-bottle-rest-end )
DataPropertyAssertion( time:inXSDDateTimeStamp vrd:vinsanto-2015-bottle-rest-end "2021-07-20T00:00:00Z"^^xsd:dateTimeStamp )
ObjectPropertyAssertion( time:intervalMetBy vrd:vinsanto-2015-bottle-rest vrd:vinsanto-2015-ageing )
```

```xml
<ObjectPropertyAssertion>
  <ObjectProperty IRI="http://www.w3.org/2006/time#hasTime" />
  <NamedIndividual IRI="https://vallerosa.example/id/vinsanto-2015" />
  <NamedIndividual IRI="https://vallerosa.example/id/vinsanto-2015-bottle-rest" />
</ObjectPropertyAssertion>
<ClassAssertion>
  <Class IRI="http://www.w3.org/2006/time#Interval" />
  <NamedIndividual IRI="https://vallerosa.example/id/vinsanto-2015-bottle-rest" />
</ClassAssertion>
<ObjectPropertyAssertion>
  <ObjectProperty IRI="http://www.w3.org/2006/time#hasEnd" />
  <NamedIndividual IRI="https://vallerosa.example/id/vinsanto-2015-bottle-rest" />
  <NamedIndividual IRI="https://vallerosa.example/id/vinsanto-2015-bottle-rest-end" />
</ObjectPropertyAssertion>
<ClassAssertion>
  <Class IRI="http://www.w3.org/2006/time#Instant" />
  <NamedIndividual IRI="https://vallerosa.example/id/vinsanto-2015-bottle-rest-end" />
</ClassAssertion>
<DataPropertyAssertion>
  <DataProperty IRI="http://www.w3.org/2006/time#inXSDDateTimeStamp" />
  <NamedIndividual IRI="https://vallerosa.example/id/vinsanto-2015-bottle-rest-end" />
  <Literal datatypeIRI="http://www.w3.org/2001/XMLSchema#dateTimeStamp">2021-07-20T00:00:00Z</Literal>
</DataPropertyAssertion>
<ObjectPropertyAssertion>
  <ObjectProperty IRI="http://www.w3.org/2006/time#intervalMetBy" />
  <NamedIndividual IRI="https://vallerosa.example/id/vinsanto-2015-bottle-rest" />
  <NamedIndividual IRI="https://vallerosa.example/id/vinsanto-2015-ageing" />
</ObjectPropertyAssertion>
```

```csharp
RDFResource vinSanto = new RDFResource(vrd + "vinsanto-2015");
TIMEInstant bottleRestEnd = new TIMEInstant(new RDFResource(vrd + "vinsanto-2015-bottle-rest-end"), new DateTime(2021, 7, 20, 0, 0, 0, DateTimeKind.Utc));
TIMEInterval bottleRest = new TIMEInterval(new RDFResource(vrd + "vinsanto-2015-bottle-rest"), null, bottleRestEnd);

OWLObjectProperty intervalMetBy = RDFVocabulary.TIME.INTERVAL_MET_BY.ToEntity<OWLObjectProperty>();

vallerosa.DeclareIntervalFeature(vinSanto, bottleRest);
vallerosa.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(intervalMetBy, new OWLNamedIndividual(bottleRest), new OWLNamedIndividual(vinSantoAgeing)));
```

</div>

The constructor of `TIMEInterval` takes a null beginning or a null end, not both. The rest in bottle has no first day in the ontology, yet `GetBeginningOfInterval` finds one: it looks for `time:hasBeginning` first, then for the date-time description of a `time:DateTimeInterval`, then for an interval it equals, starts or is started by and takes that one's beginning, then for an interval it is met by and takes that one's end. Each relation counts whichever of the 2 intervals the ontology writes it on: the cask ageing meeting the rest in bottle says as much as the rest met by the ageing. `GetEndOfInterval` does the same with equals, finishes, finished by and meets.

```csharp
TIMECoordinate bottleRestStart = vallerosa.GetBeginningOfInterval(bottleRest);

Console.WriteLine(bottleRestStart);
Console.WriteLine($"the ageing meets the rest in bottle: {TIMEIntervalHelper.CheckMeets(vallerosa, vinSantoAgeing, bottleRest)}");
```

<div class="result" markdown="1">

```
2021_1_20_0_0_0
the ageing meets the rest in bottle: True
```

</div>

The search follows the relations the ontology asserts, these 7 of the 13, from the interval it is asked about. An ontology that said only that the ageing meets the rest in bottle, the same fact seen from the other side, would leave the rest with no beginning. The relations that follow from other relations are written by the [temporal reasoner]({{ '/time/reasoner/' | relative_url }}).
