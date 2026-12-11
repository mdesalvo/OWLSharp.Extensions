---
title: Calendars, positions and durations
permalink: /time/calendars/
tagline: A vintage, a timestamp, 3 million years
lede: A date is not the only way to say when. A vintage is a year with no month, the bottling line counts seconds from 1970, a geologist counts millions of years back from 1950. OWL-TIME has a form for each; the library turns them into one another.
---

> In [SWRL built-ins](https://mdesalvo.github.io/OWLSharp/reasoning/swrl-builtins/) of the OWLSharp manual the age of a wine was a subtraction between 2 integers, because a vintage was an integer. A vintage is a year of the calendar. The cooperative has other clocks too: the bottling line, the cellar book, the soil under Le Crete.
{: .story}

## A vintage is a year

A date by calendar fields is a coordinate, `TIMECoordinate`: year, month, day, hour, minute, second, each of them optional, with metadata that say which calendar the fields belong to and how precise they are.

| Member | Holds |
|---|---|
| `Year`, `Month`, `Day`, `Hour`, `Minute`, `Second` | the fields, as `double?` |
| `Metadata.TRS` | the calendar, a `TIMECalendarReferenceSystem`: `Gregorian` or `Julian`, or one of yours |
| `Metadata.UnitType` | the precision, a `TIMEUnit` such as `TIMEUnit.Year` or `TIMEUnit.Second` |
| `Metadata.MonthOfYear`, `Metadata.DayOfWeek`, `Metadata.DayOfYear` | the month and the weekday as individuals of the Gregorian vocabulary, the day of the year as a number |

The vintage of the Vallerosa Red is a coordinate with a year and nothing else, in the Gregorian calendar, precise to the year. An instant holds it through a description, `TIMEInstantDescription`, which `DeclareInstantFeature` writes as a `time:GeneralDateTimeDescription` linked by `time:inDateTime`:

<div class="pair" markdown="1">

```manchester
Individual: vrd:rosso-2021
    Facts: time:hasTime vrd:rosso-2021-vintage
Individual: vrd:rosso-2021-vintage
    Types: time:Instant
    Facts: time:inDateTime vrd:rosso-2021-vintage-description
Individual: vrd:rosso-2021-vintage-description
    Types: time:GeneralDateTimeDescription
    Facts: time:unitType time:unitYear, time:hasTRS <http://www.opengis.net/def/uom/ISO-8601/0/Gregorian>, time:year "2021"^^xsd:decimal
```

```functional
ObjectPropertyAssertion( time:hasTime vrd:rosso-2021 vrd:rosso-2021-vintage )
ClassAssertion( time:Instant vrd:rosso-2021-vintage )
ObjectPropertyAssertion( time:inDateTime vrd:rosso-2021-vintage vrd:rosso-2021-vintage-description )
ClassAssertion( time:GeneralDateTimeDescription vrd:rosso-2021-vintage-description )
ObjectPropertyAssertion( time:unitType vrd:rosso-2021-vintage-description time:unitYear )
ObjectPropertyAssertion( time:hasTRS vrd:rosso-2021-vintage-description <http://www.opengis.net/def/uom/ISO-8601/0/Gregorian> )
DataPropertyAssertion( time:year vrd:rosso-2021-vintage-description "2021"^^xsd:decimal )
```

```xml
<ObjectPropertyAssertion>
  <ObjectProperty IRI="http://www.w3.org/2006/time#hasTime" />
  <NamedIndividual IRI="https://vallerosa.example/id/rosso-2021" />
  <NamedIndividual IRI="https://vallerosa.example/id/rosso-2021-vintage" />
</ObjectPropertyAssertion>
<ClassAssertion>
  <Class IRI="http://www.w3.org/2006/time#Instant" />
  <NamedIndividual IRI="https://vallerosa.example/id/rosso-2021-vintage" />
</ClassAssertion>
<ObjectPropertyAssertion>
  <ObjectProperty IRI="http://www.w3.org/2006/time#inDateTime" />
  <NamedIndividual IRI="https://vallerosa.example/id/rosso-2021-vintage" />
  <NamedIndividual IRI="https://vallerosa.example/id/rosso-2021-vintage-description" />
</ObjectPropertyAssertion>
<ClassAssertion>
  <Class IRI="http://www.w3.org/2006/time#GeneralDateTimeDescription" />
  <NamedIndividual IRI="https://vallerosa.example/id/rosso-2021-vintage-description" />
</ClassAssertion>
<ObjectPropertyAssertion>
  <ObjectProperty IRI="http://www.w3.org/2006/time#unitType" />
  <NamedIndividual IRI="https://vallerosa.example/id/rosso-2021-vintage-description" />
  <NamedIndividual IRI="http://www.w3.org/2006/time#unitYear" />
</ObjectPropertyAssertion>
<ObjectPropertyAssertion>
  <ObjectProperty IRI="http://www.w3.org/2006/time#hasTRS" />
  <NamedIndividual IRI="https://vallerosa.example/id/rosso-2021-vintage-description" />
  <NamedIndividual IRI="http://www.opengis.net/def/uom/ISO-8601/0/Gregorian" />
</ObjectPropertyAssertion>
<DataPropertyAssertion>
  <DataProperty IRI="http://www.w3.org/2006/time#year" />
  <NamedIndividual IRI="https://vallerosa.example/id/rosso-2021-vintage-description" />
  <Literal datatypeIRI="http://www.w3.org/2001/XMLSchema#decimal">2021</Literal>
</DataPropertyAssertion>
```

```csharp
using OWLSharp;
using OWLSharp.Ontology;
using OWLSharp.Extensions.TIME;
using RDFSharp.Model;

OWLOntology vallerosa = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa-linked.owx");
await vallerosa.InitializeTIMEAsync();

RDFNamespace vrd = new RDFNamespace("vrd", "https://vallerosa.example/id/");

RDFResource red = new RDFResource(vrd + "rosso-2021");
TIMECoordinate year2021 = new TIMECoordinate(2021, null, null, null, null, null, new TIMECoordinateMetadata(TIMECalendarReferenceSystem.Gregorian, TIMEUnit.Year));
TIMEInstant redVintage = new TIMEInstant(new RDFResource(vrd + "rosso-2021-vintage"), new TIMEInstantDescription(new RDFResource(vrd + "rosso-2021-vintage-description"), year2021));

vallerosa.DeclareInstantFeature(red, redVintage);
```

</div>

The Red has 2 times now, its harvest and its vintage. The writer leaves out the fields that are null; the reader does not, because a coordinate it gives back is normalized: the missing fields start from the first month, the first day, midnight. A field over its limit is carried into the next one, as 14 months would be one year and 2 months.

```csharp
Console.WriteLine(vallerosa.GetCoordinateOfInstant(redVintage));
```

<div class="result" markdown="1">

```
2021_1_1_0_0_0
```

</div>

The text of a coordinate is its 6 fields, joined by `_`. A coordinate built from a `DateTime` fills the metadata too. The first sale of 2025 fell on a Friday, the 73rd day of the year:

```csharp
TIMECoordinate firstSaleDay = new TIMECoordinate(new DateTime(2025, 3, 14, 0, 0, 0, DateTimeKind.Utc));

Console.WriteLine($"{firstSaleDay} | {firstSaleDay.Metadata.MonthOfYear} | {firstSaleDay.Metadata.DayOfWeek} | {firstSaleDay.Metadata.DayOfYear}");
```

<div class="result" markdown="1">

```
2025_3_14_0_0_0 | http://www.w3.org/ns/time/gregorian#March | http://www.w3.org/2006/time#Friday | 73
```

</div>

## The bottling line counts seconds

The bottling line of Poggio Alto stamps each pallet with the seconds elapsed since 1 January 1970, Unix time. A number on a scale with an origin and a unit is a position, `TIMEInstantPosition`, on a scale that is a `TIMEPositionReferenceSystem`. The library knows 5:

| Scale | Origin | Unit |
|---|---|---|
| `TIMEPositionReferenceSystem.Unix` | 1970-01-01 | second |
| `TIMEPositionReferenceSystem.GPS` | 1980-01-06 | second, without the leap seconds of UTC |
| `TIMEPositionReferenceSystem.TAI` | 1972-01-01 | second of atomic time |
| `TIMEPositionReferenceSystem.JulianDate` | noon of 24 November 4714 BC, Gregorian | day, the count of astronomers |
| `TIMEPositionReferenceSystem.Geologic` | 1950-01-01 | million years, counted backwards |

The last pallet of the Valley Rosé left the line at 1739871000:

<div class="pair" markdown="1">

```manchester
Individual: vrd:rosato-2024
    Facts: time:hasTime vrd:rosato-2024-bottling
Individual: vrd:rosato-2024-bottling
    Types: time:Instant
    Facts: time:inTimePosition vrd:rosato-2024-bottling-position
Individual: vrd:rosato-2024-bottling-position
    Types: time:TimePosition
    Facts: time:hasTRS <http://www.opengis.net/def/crs/OGC/0/UnixTime>, time:numericPosition "1739871000"^^xsd:double
```

```functional
ObjectPropertyAssertion( time:hasTime vrd:rosato-2024 vrd:rosato-2024-bottling )
ClassAssertion( time:Instant vrd:rosato-2024-bottling )
ObjectPropertyAssertion( time:inTimePosition vrd:rosato-2024-bottling vrd:rosato-2024-bottling-position )
ClassAssertion( time:TimePosition vrd:rosato-2024-bottling-position )
ObjectPropertyAssertion( time:hasTRS vrd:rosato-2024-bottling-position <http://www.opengis.net/def/crs/OGC/0/UnixTime> )
DataPropertyAssertion( time:numericPosition vrd:rosato-2024-bottling-position "1739871000"^^xsd:double )
```

```xml
<ObjectPropertyAssertion>
  <ObjectProperty IRI="http://www.w3.org/2006/time#hasTime" />
  <NamedIndividual IRI="https://vallerosa.example/id/rosato-2024" />
  <NamedIndividual IRI="https://vallerosa.example/id/rosato-2024-bottling" />
</ObjectPropertyAssertion>
<ClassAssertion>
  <Class IRI="http://www.w3.org/2006/time#Instant" />
  <NamedIndividual IRI="https://vallerosa.example/id/rosato-2024-bottling" />
</ClassAssertion>
<ObjectPropertyAssertion>
  <ObjectProperty IRI="http://www.w3.org/2006/time#inTimePosition" />
  <NamedIndividual IRI="https://vallerosa.example/id/rosato-2024-bottling" />
  <NamedIndividual IRI="https://vallerosa.example/id/rosato-2024-bottling-position" />
</ObjectPropertyAssertion>
<ClassAssertion>
  <Class IRI="http://www.w3.org/2006/time#TimePosition" />
  <NamedIndividual IRI="https://vallerosa.example/id/rosato-2024-bottling-position" />
</ClassAssertion>
<ObjectPropertyAssertion>
  <ObjectProperty IRI="http://www.w3.org/2006/time#hasTRS" />
  <NamedIndividual IRI="https://vallerosa.example/id/rosato-2024-bottling-position" />
  <NamedIndividual IRI="http://www.opengis.net/def/crs/OGC/0/UnixTime" />
</ObjectPropertyAssertion>
<DataPropertyAssertion>
  <DataProperty IRI="http://www.w3.org/2006/time#numericPosition" />
  <NamedIndividual IRI="https://vallerosa.example/id/rosato-2024-bottling-position" />
  <Literal datatypeIRI="http://www.w3.org/2001/XMLSchema#double">1739871000</Literal>
</DataPropertyAssertion>
```

```csharp
RDFResource rose = new RDFResource(vrd + "rosato-2024");
TIMEInstantPosition palletStamp = new TIMEInstantPosition(new RDFResource(vrd + "rosato-2024-bottling-position"), TIMEPositionReferenceSystem.Unix, 1739871000);
TIMEInstant roseBottling = new TIMEInstant(new RDFResource(vrd + "rosato-2024-bottling"), palletStamp);

vallerosa.DeclareInstantFeature(rose, roseBottling);
```

</div>

`GetCoordinateOfInstant` reads the position on its scale and gives the date in the calendar asked for. A date written in another calendar is converted through the Julian Date: an xsd value is a Gregorian date, a description is in the calendar of its `time:hasTRS`. `TIMEConverter` does the same outside the ontology, both ways:

| Method | Turns |
|---|---|
| `TIMEConverter.PositionToCoordinate(position, scale, calendar)` | a number on a scale into a coordinate |
| `TIMEConverter.CoordinateToPosition(coordinate, scale, calendar)` | a coordinate into a number on a scale |
| `TIMEConverter.DurationToExtent(value, unit, calendar)` | a number of units into an extent |
| `TIMEConverter.ExtentToDuration(extent, unit, calendar)` | an extent into a number of units |
| `TIMEConverter.ExtentBetweenCoordinates(start, end, calendar)` | 2 coordinates into the extent between them |
| `TIMEConverter.NormalizeCoordinate(coordinate, calendar)`, `NormalizeExtent(extent, calendar)` | fields over their limits into the next field |

The calendar is optional everywhere, Gregorian if none is given.

```csharp
Console.WriteLine(vallerosa.GetCoordinateOfInstant(roseBottling));

TIMECoordinate firstPalletOfTheRed = new TIMECoordinate(2022, 4, 5, 7, 0, 0);
Console.WriteLine(TIMEConverter.CoordinateToPosition(firstPalletOfTheRed, TIMEPositionReferenceSystem.Unix));
```

<div class="result" markdown="1">

```
2025_2_18_9_30_0
1649142000
```

</div>

The Rosé was bottled on 18 February 2025 at 9:30 in UTC, the first pallet of the Red on 5 April 2022 at 1649142000 seconds. A time position may also be nominal, the name of an interval of an ordinal scale instead of a number (`time:nominalPosition`, a string holding the IRI of that interval): `GetCoordinateOfInstant` reads it as the beginning of that interval, when the ontology describes it.

## At least 3 years in the cask

The cellar book of Le Crete says that a Vin Santo rests at least 3 years in its small casks. That rule is a length with no beginning and no end, an interval that holds only a duration: a number and a unit, `TIMEIntervalDuration`, written with `time:hasDuration`.

<div class="pair" markdown="1">

```manchester
Individual: vrd:vinsanto-2015
    Facts: time:hasTime vrd:vinsanto-2015-minimum-ageing
Individual: vrd:vinsanto-2015-minimum-ageing
    Types: time:Interval
    Facts: time:hasDuration vrd:vinsanto-2015-minimum-ageing-duration
Individual: vrd:vinsanto-2015-minimum-ageing-duration
    Types: time:Duration
    Facts: time:unitType time:unitYear, time:numericDuration "3"^^xsd:double
```

```functional
ObjectPropertyAssertion( time:hasTime vrd:vinsanto-2015 vrd:vinsanto-2015-minimum-ageing )
ClassAssertion( time:Interval vrd:vinsanto-2015-minimum-ageing )
ClassAssertion( time:Duration vrd:vinsanto-2015-minimum-ageing-duration )
ObjectPropertyAssertion( time:hasDuration vrd:vinsanto-2015-minimum-ageing vrd:vinsanto-2015-minimum-ageing-duration )
ObjectPropertyAssertion( time:unitType vrd:vinsanto-2015-minimum-ageing-duration time:unitYear )
DataPropertyAssertion( time:numericDuration vrd:vinsanto-2015-minimum-ageing-duration "3"^^xsd:double )
```

```xml
<ObjectPropertyAssertion>
  <ObjectProperty IRI="http://www.w3.org/2006/time#hasTime" />
  <NamedIndividual IRI="https://vallerosa.example/id/vinsanto-2015" />
  <NamedIndividual IRI="https://vallerosa.example/id/vinsanto-2015-minimum-ageing" />
</ObjectPropertyAssertion>
<ClassAssertion>
  <Class IRI="http://www.w3.org/2006/time#Interval" />
  <NamedIndividual IRI="https://vallerosa.example/id/vinsanto-2015-minimum-ageing" />
</ClassAssertion>
<ClassAssertion>
  <Class IRI="http://www.w3.org/2006/time#Duration" />
  <NamedIndividual IRI="https://vallerosa.example/id/vinsanto-2015-minimum-ageing-duration" />
</ClassAssertion>
<ObjectPropertyAssertion>
  <ObjectProperty IRI="http://www.w3.org/2006/time#hasDuration" />
  <NamedIndividual IRI="https://vallerosa.example/id/vinsanto-2015-minimum-ageing" />
  <NamedIndividual IRI="https://vallerosa.example/id/vinsanto-2015-minimum-ageing-duration" />
</ObjectPropertyAssertion>
<ObjectPropertyAssertion>
  <ObjectProperty IRI="http://www.w3.org/2006/time#unitType" />
  <NamedIndividual IRI="https://vallerosa.example/id/vinsanto-2015-minimum-ageing-duration" />
  <NamedIndividual IRI="http://www.w3.org/2006/time#unitYear" />
</ObjectPropertyAssertion>
<DataPropertyAssertion>
  <DataProperty IRI="http://www.w3.org/2006/time#numericDuration" />
  <NamedIndividual IRI="https://vallerosa.example/id/vinsanto-2015-minimum-ageing-duration" />
  <Literal datatypeIRI="http://www.w3.org/2001/XMLSchema#double">3</Literal>
</DataPropertyAssertion>
```

```csharp
RDFResource vinSanto = new RDFResource(vrd + "vinsanto-2015");
TIMEIntervalDuration threeYears = new TIMEIntervalDuration(new RDFResource(vrd + "vinsanto-2015-minimum-ageing-duration"), TIMEUnit.Year, 3);
TIMEInterval minimumAgeing = new TIMEInterval(new RDFResource(vrd + "vinsanto-2015-minimum-ageing"), threeYears);

vallerosa.DeclareIntervalFeature(vinSanto, minimumAgeing);
```

</div>

A length takes one of 3 forms besides the beginning and the end, each with its constructor of `TIMEInterval`:

| Built on | Written as | Example |
|---|---|---|
| `TimeSpan` | `time:hasXSDDuration`, an `xsd:duration` | `"P110D"^^xsd:duration` |
| `TIMEIntervalDescription`, with a `TIMEExtent` | `time:hasDurationDescription`, a `time:GeneralDurationDescription` with `time:years`, `time:months`, `time:weeks`, `time:days`, `time:hours`, `time:minutes`, `time:seconds` | 5 years in the Gregorian calendar |
| `TIMEIntervalDuration`, a value and a `TIMEUnit` | `time:hasDuration`, a `time:Duration` with `time:numericDuration` and `time:unitType` | 3 years |

The units are the ones of OWL-TIME, `TIMEUnit.Millennium`, `Century`, `Decade`, `Year`, `Month`, `Week`, `Day`, `Hour`, `Minute` and `Second`, plus 3 more: `MillionYearsAgo` and `BillionYearsAgo` for geology, `MarsSol` for the day of Mars. `GetExtentOfInterval` reads the first of the 4 forms it finds, in the order of the table and then the beginning and the end. The extent it gives is in days: for a duration it counts a year as 365 days and a month as a twelfth of that.

Did the Vin Santo rest long enough? A `TIMEExtent` compares with another:

```csharp
TIMEExtent requiredAgeing = vallerosa.GetExtentOfInterval(minimumAgeing);
TIMEExtent actualAgeing = vallerosa.GetExtentOfInterval(new RDFResource(vrd + "vinsanto-2015-ageing"));

Console.WriteLine($"required {requiredAgeing.Days} days, actual {actualAgeing.Days} days: {actualAgeing.CompareTo(requiredAgeing) >= 0}");
```

<div class="result" markdown="1">

```
required 1095 days, actual 1827 days: True
```

</div>

5 years, with the 29 February of 2016 and of 2020. The card of the Reserve wanted months: `ExtentToDuration` gives them.

```csharp
TIMEExtent reserveAgeing = vallerosa.GetExtentOfInterval(new RDFResource(vrd + "riserva-2019-ageing"));

Console.WriteLine($"{Math.Round(TIMEConverter.ExtentToDuration(reserveAgeing, TIMEUnit.Month))} months");
```

<div class="result" markdown="1">

```
28 months
```

</div>

## 3 million years under Le Crete

Tenuta Le Crete takes its name from the Sienese clays, a sea floor of the Pliocene. A wine shop in Milan wants that on the label of the Le Crete White, so the soil `vrd:crete` gets a time: a position on the geologic scale, in millions of years before 1950.

```csharp
RDFResource sieneseClays = new RDFResource(vrd + "crete");
TIMEInstantPosition claysAge = new TIMEInstantPosition(new RDFResource(vrd + "crete-deposition-position"), TIMEPositionReferenceSystem.Geologic, 3.6);
TIMEInstant claysDeposition = new TIMEInstant(new RDFResource(vrd + "crete-deposition"), claysAge);

vallerosa.DeclareInstantFeature(sieneseClays, claysDeposition);

Console.WriteLine(vallerosa.GetCoordinateOfInstant(claysDeposition));
```

<div class="result" markdown="1">

```
-3598050_1_1_0_0_0
```

</div>

Year -3598050 of the Gregorian calendar, which says nothing to a customer. The label wants the name of the epoch. Names in order are an ordinal scale: a sequence of eras, each with a beginning and an end, some inside others. OWL-TIME has a class for reference systems, `time:TRS`, but no words for the eras of one: [THORS](http://resource.geosciml.org/ontology/timescale/thors), the ontology of the geologic timescale that `InitializeTIMEAsync` imports, adds them. The library builds such a scale with `TIMEOrdinalReferenceSystem`:

| Method | Does |
|---|---|
| `DeclareEra(era, beginning, end)` | adds a `thors:Era` with its 2 boundaries, each a `TIMEInstant` and a `thors:EraBoundary` |
| `DeclareSubEra(subEra, superEra)` | puts an era inside another (`thors:member`); an era cannot go inside one of its own sub-eras |
| `DeclareReferencePoints(instants)` | adds at least 2 boundaries as reference points of the scale |
| `GetEras()`, `GetSubErasOf(era)`, `GetSuperErasOf(era)` | the eras of the scale, the ones inside an era, the ones around it |
| `GetNextEras(era)`, `GetPreviousEras(era)` | the eras that begin where the era ends, that end where it begins |
| `GetEraCoordinates(era)`, `GetEraExtent(era)` | the coordinates of its boundaries, its length |
| `FindErasAt(position, scale)` | the eras that contain a position |

An era follows another when they share a boundary, the same instant: the end of the Pliocene is the beginning of the Pleistocene. The scale keeps its eras in an ontology of its own, its `Ontology` property, apart from the one of Vallerosa. The 4 epochs around the clays, with the boundaries of the International Chronostratigraphic Chart of 2020:

```csharp
TIMEOrdinalReferenceSystem geologicScale = new TIMEOrdinalReferenceSystem(new RDFResource(vrd + "geologic-scale"));

TIMEInstant baseOfMiocene = new TIMEInstant(new RDFResource(vrd + "base-of-miocene"), new TIMEInstantPosition(new RDFResource(vrd + "base-of-miocene-position"), TIMEPositionReferenceSystem.Geologic, 23.03));
TIMEInstant baseOfPliocene = new TIMEInstant(new RDFResource(vrd + "base-of-pliocene"), new TIMEInstantPosition(new RDFResource(vrd + "base-of-pliocene-position"), TIMEPositionReferenceSystem.Geologic, 5.333));
TIMEInstant baseOfPleistocene = new TIMEInstant(new RDFResource(vrd + "base-of-pleistocene"), new TIMEInstantPosition(new RDFResource(vrd + "base-of-pleistocene-position"), TIMEPositionReferenceSystem.Geologic, 2.58));
TIMEInstant baseOfHolocene = new TIMEInstant(new RDFResource(vrd + "base-of-holocene"), new TIMEInstantPosition(new RDFResource(vrd + "base-of-holocene-position"), TIMEPositionReferenceSystem.Geologic, 0.0117));
TIMEInstant present = new TIMEInstant(new RDFResource(vrd + "present"), new TIMEInstantPosition(new RDFResource(vrd + "present-position"), TIMEPositionReferenceSystem.Geologic, 0));

RDFResource neogene = new RDFResource(vrd + "neogene");
RDFResource miocene = new RDFResource(vrd + "miocene");
RDFResource pliocene = new RDFResource(vrd + "pliocene");
RDFResource quaternary = new RDFResource(vrd + "quaternary");
RDFResource pleistocene = new RDFResource(vrd + "pleistocene");
RDFResource holocene = new RDFResource(vrd + "holocene");

geologicScale.DeclareEra(neogene, baseOfMiocene, baseOfPleistocene)
             .DeclareEra(miocene, baseOfMiocene, baseOfPliocene)
             .DeclareEra(pliocene, baseOfPliocene, baseOfPleistocene)
             .DeclareEra(quaternary, baseOfPleistocene, present)
             .DeclareEra(pleistocene, baseOfPleistocene, baseOfHolocene)
             .DeclareEra(holocene, baseOfHolocene, present)
             .DeclareSubEra(miocene, neogene)
             .DeclareSubEra(pliocene, neogene)
             .DeclareSubEra(pleistocene, quaternary)
             .DeclareSubEra(holocene, quaternary);

Console.WriteLine($"at 3.6 million years: {string.Join(", ", geologicScale.FindErasAt(3.6, TIMEPositionReferenceSystem.Geologic))}");
Console.WriteLine($"after the Pliocene: {string.Join(", ", geologicScale.GetNextEras(pliocene))}");
```

<div class="result" markdown="1">

```
at 3.6 million years: https://vallerosa.example/id/neogene, https://vallerosa.example/id/pliocene
after the Pliocene: https://vallerosa.example/id/quaternary, https://vallerosa.example/id/pleistocene
```

</div>

`FindErasAt` gives every era that contains the position, at every level: the label says "Pliocene clays, Neogene". Boundaries known only within some thousands of years carry an uncertainty, the `PositionalUncertainty` of their position: `FindErasAt` with `considerUncertainty: true` also gives the eras whose uncertain boundaries reach the position.
