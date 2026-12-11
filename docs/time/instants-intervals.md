---
title: Instants and intervals
permalink: /time/instants-intervals/
tagline: The day a wine was sold, the weeks it was picked, the years it rested
lede: A sale happens on a day, a harvest lasts a couple of weeks, an ageing a few years. OWL-TIME calls the first an instant and the others intervals; one property links them to what they are the time of. A wine, a sale or a vineyard becomes a temporal feature and stays what it was.
---

> In [From RDF to OWL](https://mdesalvo.github.io/OWLSharp/modeling/from-rdf/) of the OWLSharp manual the vintages became integers and the sales stayed behind in the stores of the RDFSharp manual: their `xsd:date` is outside the datatype map of OWL2. The sales office wants them back in the ontology, with their days, next to the harvests and the ageing of the wines they sold.
{: .story}

## A sale has a day, a harvest has weeks

OWL-TIME names 2 kinds of temporal entity. An instant (`time:Instant`) is a point in time with no length: the day Enoteca del Campo bought 120 bottles of the Vallerosa Red. An interval (`time:Interval`) has a length, usually with a beginning and an end that are instants: the harvest of the Reserve, from 1 to 12 October 2019. Anything that happens or lasts is linked to its time by `time:hasTime`; the library calls it a temporal feature.

| | An instant | An interval |
|---|---|---|
| is | a `time:Instant` | a `time:Interval` |
| has | a position: a date, a set of calendar fields, a number on a scale | a length, a beginning, an end |
| in C# | `TIMEInstant` | `TIMEInterval` |
| at Vallerosa | the day of each sale | the harvest of each wine, the barrel ageing of the Reserve, the drying of the Vin Santo grapes |

A feature may have more than one time: the Reserve has its harvest and its barrel ageing, the Vin Santo its harvest, its drying and its ageing in the cask. The feature stays an individual of its own classes; `vrd:sale-2025-001` is a `vr:Sale` with its shop, its wine and its bottles; `time:hasTime` adds only when.

## Before the first date

The T-BOX of OWL-TIME, the classes and properties that say what an instant or a beginning is, comes with the library. `InitializeTIMEAsync` imports it from copies embedded in the assembly, together with the Gregorian months and days of the week and THORS, the ontology of the geologic timescale that the [next chapter]({{ '/time/calendars/' | relative_url }}) needs:

<!-- pagecheck: skip -->
```csharp
public static async Task InitializeTIMEAsync(this OWLOntology ontology)
```

It adds the 3 imports, the prefixes the ontology has not bound yet and the imported axioms, marked as imported; an ontology that already imports one of the 3 does not get it twice.

```csharp
using OWLSharp;
using OWLSharp.Ontology;
using OWLSharp.Extensions.TIME;
using RDFSharp.Model;

OWLOntology vallerosa = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa-linked.owx");
await vallerosa.InitializeTIMEAsync();

RDFNamespace vrd = new RDFNamespace("vrd", "https://vallerosa.example/id/");

Console.WriteLine(string.Join(Environment.NewLine, vallerosa.Imports.Select(import => import.IRI)));
```

<div class="result" markdown="1">

```
http://www.w3.org/2006/time#
http://www.w3.org/ns/time/gregorian#
http://resource.geosciml.org/ontology/timescale/thors#
```

</div>

## When the Reserve was made

The sommelier Giulia Neri writes the card of the Vallerosa Reserve for a restaurant in Florence and asks the office when it was picked and how long it stayed in wood. `GetTemporalFeature` gives every time of a feature:

<!-- pagecheck: skip -->
```csharp
public static List<TIMEEntity> GetTemporalFeature(this OWLOntology ontology, RDFResource featureURI)
```

It follows `time:hasTime` from the feature, with its subproperties and equivalent properties, to each individual asserted a `time:Instant` or a `time:Interval`, then rebuilds it as a `TIMEInstant` or a `TIMEInterval` with all the ontology says about it. A feature with no time gives an empty list; a null IRI throws an `OWLException`.

```csharp
RDFResource reserve = new RDFResource(vrd + "riserva-2019");

foreach (TIMEInterval interval in vallerosa.GetTemporalFeature(reserve).OfType<TIMEInterval>())
    Console.WriteLine($"{interval} | {interval.Beginning.DateTime:yyyy-MM-dd} | {interval.End.DateTime:yyyy-MM-dd}");
```

<div class="result" markdown="1">

```
https://vallerosa.example/id/riserva-2019-harvest | 2019-10-01 | 2019-10-12
https://vallerosa.example/id/riserva-2019-ageing | 2019-11-04 | 2022-03-01
```

</div>

A `TIMEInstant` holds its position in one of 3 ways, a `TIMEInterval` its length in one of 4; `GetTemporalFeature` fills every property it finds:

| Class | Property | Read from |
|---|---|---|
| `TIMEInstant` | `DateTime` | `time:inXSDDateTimeStamp`, or else `time:inXSDDateTime`, `time:inXSDDate`, `time:inXSDgYearMonth`, `time:inXSDgYear` |
| | `Description` | `time:inDateTime`, a description by calendar fields |
| | `Position` | `time:inTimePosition`, a number or a name on a scale |
| `TIMEInterval` | `TimeSpan` | `time:hasXSDDuration` |
| | `Description` | `time:hasDurationDescription`, a length by calendar fields |
| | `Duration` | `time:hasDuration`, a number of units |
| | `Beginning`, `End` | `time:hasBeginning`, `time:hasEnd`, 2 instants |

The intervals of Vallerosa have a beginning and an end, each an instant with a `time:inXSDDateTimeStamp`: a date and a time with its time zone, the one datatype for a moment that OWL2 allows. The other ways are the subject of [Calendars, positions and durations]({{ '/time/calendars/' | relative_url }}).

## A new order from Siena

On 10 February 2026 Enoteca del Campo orders again. The sale is written as in the OWLSharp manual, with its shop, its wine and its bottles; its day is an instant:

<!-- pagecheck: skip -->
```csharp
public static OWLOntology DeclareInstantFeature(this OWLOntology ontology, RDFResource featureUri, TIMEInstant timeInstant)
```

`DeclareInstantFeature` declares the feature and the instant as named individuals, asserts `time:hasTime` between them, asserts the instant a `time:Instant` and writes every position the `TIMEInstant` holds. A null feature or a null instant throws an `OWLException`. An instant built on a `DateTime` gets a `time:inXSDDateTimeStamp` in UTC:

<div class="pair" markdown="1">

```manchester
Individual: vrd:sale-2026-001
    Facts: time:hasTime vrd:sale-2026-001-day
Individual: vrd:sale-2026-001-day
    Types: time:Instant
    Facts: time:inXSDDateTimeStamp "2026-02-10T00:00:00Z"^^xsd:dateTimeStamp
```

```functional
ObjectPropertyAssertion( time:hasTime vrd:sale-2026-001 vrd:sale-2026-001-day )
ClassAssertion( time:Instant vrd:sale-2026-001-day )
DataPropertyAssertion( time:inXSDDateTimeStamp vrd:sale-2026-001-day "2026-02-10T00:00:00Z"^^xsd:dateTimeStamp )
```

```xml
<ObjectPropertyAssertion>
  <ObjectProperty IRI="http://www.w3.org/2006/time#hasTime" />
  <NamedIndividual IRI="https://vallerosa.example/id/sale-2026-001" />
  <NamedIndividual IRI="https://vallerosa.example/id/sale-2026-001-day" />
</ObjectPropertyAssertion>
<ClassAssertion>
  <Class IRI="http://www.w3.org/2006/time#Instant" />
  <NamedIndividual IRI="https://vallerosa.example/id/sale-2026-001-day" />
</ClassAssertion>
<DataPropertyAssertion>
  <DataProperty IRI="http://www.w3.org/2006/time#inXSDDateTimeStamp" />
  <NamedIndividual IRI="https://vallerosa.example/id/sale-2026-001-day" />
  <Literal datatypeIRI="http://www.w3.org/2001/XMLSchema#dateTimeStamp">2026-02-10T00:00:00Z</Literal>
</DataPropertyAssertion>
```

```csharp
RDFResource sale = new RDFResource(vrd + "sale-2026-001");
TIMEInstant saleDay = new TIMEInstant(new RDFResource(vrd + "sale-2026-001-day"), new DateTime(2026, 2, 10, 0, 0, 0, DateTimeKind.Utc));

vallerosa.DeclareInstantFeature(sale, saleDay);
```

</div>

The `TIMEInstant` turns its `DateTime` to UTC as soon as it is built. A `DateTime` of kind `Utc` stays as it is; one of kind `Local`, or with no kind, as `new DateTime(2026, 2, 10)` is, is taken for the local time of the computer. On the office computer, in Italy, midnight of 10 February is still 9 February in UTC:

```csharp
TIMEInstant localDay = new TIMEInstant(new RDFResource(vrd + "sale-2026-001-day"), new DateTime(2026, 2, 10));

Console.WriteLine($"{localDay.DateTime:yyyy-MM-ddTHH:mm:ssZ}");
```

<div class="result" markdown="1">

```
2026-02-09T23:00:00Z
```

</div>

A day of the calendar is best given in UTC, as every date of the file is.

## The 2025 harvest at Poggio Alto

Poggio Alto picked the Sangiovese of its hilltop vineyard from 22 September to 3 October 2025. The wine is still in the tanks and has no IRI yet, but the harvest has happened: it becomes a time of the vineyard.

<!-- pagecheck: skip -->
```csharp
public static OWLOntology DeclareIntervalFeature(this OWLOntology ontology, RDFResource featureUri, TIMEInterval timeInterval)
```

`DeclareIntervalFeature` declares the feature and the interval, asserts `time:hasTime` between them and the interval a `time:Interval`, then writes what the `TIMEInterval` holds: its beginning and its end with `time:hasBeginning` and `time:hasEnd`, each as `DeclareInstantFeature` writes an instant, or its length. A null feature or a null interval throws an `OWLException`.

<div class="pair" markdown="1">

```manchester
Individual: vrd:vigna-poggio-sangiovese
    Facts: time:hasTime vrd:vigna-poggio-sangiovese-harvest-2025
Individual: vrd:vigna-poggio-sangiovese-harvest-2025
    Types: time:Interval
    Facts: time:hasBeginning vrd:vigna-poggio-sangiovese-harvest-2025-start, time:hasEnd vrd:vigna-poggio-sangiovese-harvest-2025-end
Individual: vrd:vigna-poggio-sangiovese-harvest-2025-start
    Types: time:Instant
    Facts: time:inXSDDateTimeStamp "2025-09-22T00:00:00Z"^^xsd:dateTimeStamp
Individual: vrd:vigna-poggio-sangiovese-harvest-2025-end
    Types: time:Instant
    Facts: time:inXSDDateTimeStamp "2025-10-03T00:00:00Z"^^xsd:dateTimeStamp
```

```functional
ObjectPropertyAssertion( time:hasTime vrd:vigna-poggio-sangiovese vrd:vigna-poggio-sangiovese-harvest-2025 )
ClassAssertion( time:Interval vrd:vigna-poggio-sangiovese-harvest-2025 )
ObjectPropertyAssertion( time:hasBeginning vrd:vigna-poggio-sangiovese-harvest-2025 vrd:vigna-poggio-sangiovese-harvest-2025-start )
ClassAssertion( time:Instant vrd:vigna-poggio-sangiovese-harvest-2025-start )
DataPropertyAssertion( time:inXSDDateTimeStamp vrd:vigna-poggio-sangiovese-harvest-2025-start "2025-09-22T00:00:00Z"^^xsd:dateTimeStamp )
ObjectPropertyAssertion( time:hasEnd vrd:vigna-poggio-sangiovese-harvest-2025 vrd:vigna-poggio-sangiovese-harvest-2025-end )
ClassAssertion( time:Instant vrd:vigna-poggio-sangiovese-harvest-2025-end )
DataPropertyAssertion( time:inXSDDateTimeStamp vrd:vigna-poggio-sangiovese-harvest-2025-end "2025-10-03T00:00:00Z"^^xsd:dateTimeStamp )
```

```xml
<ObjectPropertyAssertion>
  <ObjectProperty IRI="http://www.w3.org/2006/time#hasTime" />
  <NamedIndividual IRI="https://vallerosa.example/id/vigna-poggio-sangiovese" />
  <NamedIndividual IRI="https://vallerosa.example/id/vigna-poggio-sangiovese-harvest-2025" />
</ObjectPropertyAssertion>
<ClassAssertion>
  <Class IRI="http://www.w3.org/2006/time#Interval" />
  <NamedIndividual IRI="https://vallerosa.example/id/vigna-poggio-sangiovese-harvest-2025" />
</ClassAssertion>
<ObjectPropertyAssertion>
  <ObjectProperty IRI="http://www.w3.org/2006/time#hasBeginning" />
  <NamedIndividual IRI="https://vallerosa.example/id/vigna-poggio-sangiovese-harvest-2025" />
  <NamedIndividual IRI="https://vallerosa.example/id/vigna-poggio-sangiovese-harvest-2025-start" />
</ObjectPropertyAssertion>
<ClassAssertion>
  <Class IRI="http://www.w3.org/2006/time#Instant" />
  <NamedIndividual IRI="https://vallerosa.example/id/vigna-poggio-sangiovese-harvest-2025-start" />
</ClassAssertion>
<DataPropertyAssertion>
  <DataProperty IRI="http://www.w3.org/2006/time#inXSDDateTimeStamp" />
  <NamedIndividual IRI="https://vallerosa.example/id/vigna-poggio-sangiovese-harvest-2025-start" />
  <Literal datatypeIRI="http://www.w3.org/2001/XMLSchema#dateTimeStamp">2025-09-22T00:00:00Z</Literal>
</DataPropertyAssertion>
<ObjectPropertyAssertion>
  <ObjectProperty IRI="http://www.w3.org/2006/time#hasEnd" />
  <NamedIndividual IRI="https://vallerosa.example/id/vigna-poggio-sangiovese-harvest-2025" />
  <NamedIndividual IRI="https://vallerosa.example/id/vigna-poggio-sangiovese-harvest-2025-end" />
</ObjectPropertyAssertion>
<ClassAssertion>
  <Class IRI="http://www.w3.org/2006/time#Instant" />
  <NamedIndividual IRI="https://vallerosa.example/id/vigna-poggio-sangiovese-harvest-2025-end" />
</ClassAssertion>
<DataPropertyAssertion>
  <DataProperty IRI="http://www.w3.org/2006/time#inXSDDateTimeStamp" />
  <NamedIndividual IRI="https://vallerosa.example/id/vigna-poggio-sangiovese-harvest-2025-end" />
  <Literal datatypeIRI="http://www.w3.org/2001/XMLSchema#dateTimeStamp">2025-10-03T00:00:00Z</Literal>
</DataPropertyAssertion>
```

```csharp
RDFResource hilltopSangiovese = new RDFResource(vrd + "vigna-poggio-sangiovese");
TIMEInstant harvestStart = new TIMEInstant(new RDFResource(vrd + "vigna-poggio-sangiovese-harvest-2025-start"), new DateTime(2025, 9, 22, 0, 0, 0, DateTimeKind.Utc));
TIMEInstant harvestEnd = new TIMEInstant(new RDFResource(vrd + "vigna-poggio-sangiovese-harvest-2025-end"), new DateTime(2025, 10, 3, 0, 0, 0, DateTimeKind.Utc));
TIMEInterval harvest2025 = new TIMEInterval(new RDFResource(vrd + "vigna-poggio-sangiovese-harvest-2025"), harvestStart, harvestEnd);

vallerosa.DeclareIntervalFeature(hilltopSangiovese, harvest2025);
```

</div>

The vineyard is still a `vr:Vineyard` that is `vr:partOf` Hilltop and grows Sangiovese; the harvest is one more thing the ontology knows about it. The constructor of `TIMEInterval` takes a beginning and an end without comparing them: an end before its beginning is written as given: it is the [temporal validator]({{ '/time/validator/' | relative_url }}) that finds such mistakes.

## How long in wood

The card of the Reserve needs a number of months, not 2 dates. 4 methods read the position of an instant and the length of an interval, whichever way the ontology holds them:

| Method | Gives |
|---|---|
| `GetCoordinateOfInstant(instant)` | the `TIMECoordinate` of the instant: year, month, day, hour, minute, second |
| `GetBeginningOfInterval(interval)` | the coordinate of the beginning of the interval |
| `GetEndOfInterval(interval)` | the coordinate of its end |
| `GetExtentOfInterval(interval)` | the `TIMEExtent` of the interval: years, months, weeks, days, hours, minutes, seconds |

They take the IRI of the instant or of the interval, not of the feature, with an optional calendar, the Gregorian one if none is given. Each returns null when the ontology holds no position or length it can use; a null IRI throws an `OWLException`. `GetExtentOfInterval` reads the length of the interval if one is stated; otherwise it computes it from the beginning and the end, in days:

```csharp
RDFResource reserveAgeing = new RDFResource(vrd + "riserva-2019-ageing");

TIMECoordinate ageingStart = vallerosa.GetBeginningOfInterval(reserveAgeing);
TIMECoordinate ageingEnd = vallerosa.GetEndOfInterval(reserveAgeing);
TIMEExtent ageingLength = vallerosa.GetExtentOfInterval(reserveAgeing);

Console.WriteLine($"from {ageingStart.Year}-{ageingStart.Month:00}-{ageingStart.Day:00} to {ageingEnd.Year}-{ageingEnd.Month:00}-{ageingEnd.Day:00}: {ageingLength.Days} days");
Console.WriteLine($"2025 harvest: {vallerosa.GetExtentOfInterval(harvest2025).Days} days");
```

<div class="result" markdown="1">

```
from 2019-11-04 to 2022-03-01: 848 days
2025 harvest: 11 days
```

</div>

848 days, almost 28 months: the card says "28 months in oak barrels". `GetBeginningOfInterval` and `GetEndOfInterval` find a beginning or an end the ontology does not state too, through the relations between intervals: an interval that starts with another begins where that one does, one met by another begins where that one ends. [Allen relations]({{ '/time/allen-relations/' | relative_url }}) shows them at work. A `time:DateTimeInterval` begins and ends at the limits of its `time:hasDateTimeDescription`: July 2021, described to the month, runs from 1 July to 1 August. An instant whose position carries a `PositionalUncertainty` widens the interval it bounds: the beginning moves earlier by the uncertainty, the end later, so that the interval holds every instant it may span.

## No Reserve before its time

The Reserve may leave the cellar only after its ageing. The office checks the 4 sales of 2025 that carried it against the end of its barrel ageing. `TIMEInstantHelper` compares an instant with another instant or with an interval:

| Method | True when the instant is |
|---|---|
| `CheckBefore(ontology, a, b)` | before the instant `b` |
| `CheckAfter(ontology, a, b)` | after the instant `b` |
| `CheckBeforeInterval(ontology, instant, interval)` | before the beginning of the interval |
| `CheckAfterInterval(ontology, instant, interval)` | after the end of the interval |
| `CheckInsideInterval(ontology, instant, interval)` | after the beginning and before the end |

They are static methods, not extensions of `OWLOntology`: they take the IRIs of instants and intervals. Every comparison is strict: an instant on the last day of an interval is neither inside it nor after it. When an instant or an interval has no position the library can read, the answer is false.

```csharp
RDFResource[] reserveSaleDays =
{
    new RDFResource(vrd + "sale-2025-002-day"),
    new RDFResource(vrd + "sale-2025-009-day"),
    new RDFResource(vrd + "sale-2025-011-day"),
    new RDFResource(vrd + "sale-2025-013-day")
};

foreach (RDFResource saleDayOfReserve in reserveSaleDays)
    Console.WriteLine($"{saleDayOfReserve} | after the ageing: {TIMEInstantHelper.CheckAfterInterval(vallerosa, saleDayOfReserve, reserveAgeing)}");
```

<div class="result" markdown="1">

```
https://vallerosa.example/id/sale-2025-002-day | after the ageing: True
https://vallerosa.example/id/sale-2025-009-day | after the ageing: True
https://vallerosa.example/id/sale-2025-011-day | after the ageing: True
https://vallerosa.example/id/sale-2025-013-day | after the ageing: True
```

</div>

Every bottle went out after March 2022. How 2 intervals stand to each other, the harvest and the drying of the Vin Santo, the drying and the ageing in the cask, takes the 13 relations of [Allen relations]({{ '/time/allen-relations/' | relative_url }}).
