---
title: Meet Vallerosa
permalink: /vallerosa/
tagline: The same cooperative, now in vocabularies, in time and in space
lede: Every example of this manual works on one ontology, the one of the OWLSharp manual grown with what the LinkedData ontologies can say. Its wines, wineries and prices are the same; what is new is how its grapes, wines and soils are classified, when its wines were made and sold, where its vineyards and its shops lie.
---

Vallerosa is a cooperative of 3 family wineries in a Tuscan valley, the running example of the [RDFSharp manual](https://mdesalvo.github.io/RDFSharp/vallerosa/) and of the [OWLSharp manual](https://mdesalvo.github.io/OWLSharp/vallerosa/). The cooperative, its wineries, its wines, its shops and the 2 wine guides are fictional; the grapes, their synonyms, the soils, the regions and the cities are real. Every IRI of the cooperative lives under `vallerosa.example`, a domain reserved for examples.

The OWLSharp manual ends with 3 things left untold on purpose: how things fall into families, when the wines are made and sold, where the places and the shops are. This manual tells them, with [SKOS](https://www.w3.org/TR/skos-reference/), [OWL-TIME](https://www.w3.org/TR/owl-time/) and [GeoSPARQL](https://www.ogc.org/standard/geosparql/).

## The files

<div class="cards">
  <a class="card" href="{{ '/assets/data/vallerosa-linked.owx' | relative_url }}"><span class="kind">OWL2/XML · 976 axioms</span><h3>vallerosa-linked.owx</h3><p>The ontology every example loads: the one of the OWLSharp manual with its concept schemes, its temporal features and its spatial features.</p></a>
  <a class="card" href="{{ '/assets/data/vallerosa-linked.omn' | relative_url }}"><span class="kind">Manchester · 976 axioms</span><h3>vallerosa-linked.omn</h3><p>The same ontology in Manchester syntax, the easiest to read.</p></a>
  <a class="card" href="{{ '/assets/data/vallerosa.owx' | relative_url }}"><span class="kind">OWL2/XML · 268 axioms</span><h3>vallerosa.owx</h3><p>The ontology of the OWLSharp manual, as it was.</p></a>
  <a class="card" href="{{ '/assets/data/vallerosa-sales.ttl' | relative_url }}"><span class="kind">Turtle · RDF</span><h3>vallerosa-sales.ttl</h3><p>The map and the 2025 sales of the RDFSharp manual, as they were.</p></a>
</div>

The 2 linked files are written by the helpers of OWLSharp.Extensions from the 2 files below them and carry the same 976 axioms. They import nothing: the T-BOX of SKOS, OWL-TIME and GeoSPARQL comes from the library, which every example asks for after loading the file.

<!-- pagecheck: skip -->
```csharp
OWLOntology vallerosa = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa-linked.owx");
await vallerosa.InitializeSKOSAsync();
```

| Prefix | Namespace | Holds |
|---|---|---|
| `vr:` | `https://vallerosa.example/vocab#` | the vocabulary |
| `vrd:` | `https://vallerosa.example/id/` | the individuals |
| `gc:` | `https://guidacalici.example/categorie/` | the categories of *Guida ai Calici*, the Italian guide |
| `ws:` | `https://winescope.example/styles/` | the styles of *WineScope*, the international guide |
| `skos:`, `skosxl:` | `http://www.w3.org/2004/02/skos/core#`, `http://www.w3.org/2008/05/skos-xl#` | SKOS and SKOS-XL |
| `time:` | `http://www.w3.org/2006/time#` | OWL-TIME |
| `geo:` | `http://www.opengis.net/ont/geosparql#` | GeoSPARQL |

## Grapes, styles and soils

The 5 grapes of the catalog were `vr:Grape` individuals; they stay so and become concepts too, in the scheme `vrd:grapes`, under 2 broader concepts: black grapes and white grapes. Each one carries the names it goes by elsewhere, as alternative labels.

| Grape | Broader | Also known as | Related |
|---|---|---|---|
| `vrd:sangiovese` | `vrd:black-grapes` | Sangioveto, Prugnolo Gentile, Morellino, Nielluccio | `vrd:canaiolo` |
| `vrd:canaiolo` | `vrd:black-grapes` | Canaiolo Nero | `vrd:sangiovese` |
| `vrd:trebbiano` | `vrd:white-grapes` | Trebbiano Toscano, Ugni Blanc | `vrd:malvasia` |
| `vrd:malvasia` | `vrd:white-grapes` | Malvasia Bianca Lunga, Malvasia del Chianti | `vrd:trebbiano` |
| `vrd:vermentino` | `vrd:white-grapes` | Rolle, Pigato, Favorita | |

The scheme `vrd:styles` holds the styles the cooperative files its wines under, and `vr:style` links each wine to its own:

| Style | Broader | Wines |
|---|---|---|
| `vrd:still-wines` Still wines | | |
| `vrd:style-red` Reds | `vrd:still-wines` | `vrd:rosso-2021` |
| `vrd:style-riserva` Reserve | `vrd:style-red` | `vrd:riserva-2019` |
| `vrd:style-white` Whites | `vrd:still-wines` | `vrd:bianco-2023`, `vrd:vermentino-2023` |
| `vrd:style-rose` Rosés | `vrd:still-wines` | `vrd:rosato-2024` |
| `vrd:sweet-wines` Sweet wines | | |
| `vrd:style-passito` Wines from dried grapes | `vrd:sweet-wines` | |
| `vrd:style-vinsanto` Vin Santo | `vrd:style-passito` | `vrd:vinsanto-2015` |

The scheme `vrd:soils` holds the soils of the valley, and `vr:soil` links each subzone and each vineyard to the ground it lies on:

| Soil | Broader | Under |
|---|---|---|
| `vrd:crete` Sienese clays, the Pliocene clays that gave Tenuta Le Crete its name | `vrd:clay-soils` | North Hill |
| `vrd:galestro` Galestro, a crumbly schistous clay | `vrd:clay-soils` | Hilltop |
| `vrd:alberese` Alberese, a compact limestone | `vrd:limestone-soils` | Hilltop |
| `vrd:alluvial-sands` Alluvial sands | `vrd:sandy-soils` | The Plain |

The blend of a wine, an `rdf:List` that the OWLSharp manual left in RDF, comes back as an ordered collection of grapes: `vr:blend` links the Vallerosa Red, the Le Crete White and the Vin Santo to theirs.

## The 2 guides

The RDFSharp manual keeps the scores of 2 guides in 2 named graphs. Each guide also files wines under its own categories, in a scheme of its own. The 2 schemes are mapped onto each other, and the styles of the cooperative onto the categories of *Guida ai Calici*: the Reds, the Whites and the Rosés are exact matches of Rossi, Bianchi and Rosati, the Vin Santo has Vini dolci e passiti as a broad match.

| *Guida ai Calici* (`gc:categorie`) | Mapping | *WineScope* (`ws:styles`) |
|---|---|---|
| `gc:rossi` Rossi | exact match | `ws:red` Red wines |
| `gc:rossi-toscani` Rossi di Toscana, narrower than `gc:rossi` | broad match | `ws:red` Red wines |
| `gc:bianchi` Bianchi | exact match | `ws:white` White wines |
| `gc:rosati` Rosati | exact match | `ws:rose` Rosé wines |
| `gc:dolci` Vini dolci e passiti | close match | `ws:dessert` Dessert and fortified wines |

## Vintages and sales

The OWLSharp manual turned the vintages into integers and left the dates of the sales out: OWL2 has no datatype for a year or for a day. OWL-TIME gives them back as instants and intervals:

| Feature | Interval | From | To |
|---|---|---|---|
| `vrd:rosso-2021` | harvest | 2021-09-27 | 2021-10-08 |
| `vrd:riserva-2019` | harvest | 2019-10-01 | 2019-10-12 |
| `vrd:riserva-2019` | barrel ageing | 2019-11-04 | 2022-03-01 |
| `vrd:bianco-2023` | harvest | 2023-09-11 | 2023-09-20 |
| `vrd:vinsanto-2015` | harvest | 2015-09-21 | 2015-09-30 |
| `vrd:vinsanto-2015` | drying of the grapes | 2015-09-30 | 2016-01-20 |
| `vrd:vinsanto-2015` | cask ageing | 2016-01-20 | 2021-01-20 |
| `vrd:vermentino-2023` | harvest | 2023-09-04 | 2023-09-12 |
| `vrd:rosato-2024` | harvest | 2024-09-09 | 2024-09-16 |

The drying is the `vrd:appassimento` of the OWLSharp manual, the method that makes the Vin Santo sweet. The 14 sales of 2025 are in the ontology now, each one an instant:

| Shop | City | Sales | Bottles |
|---|---|---|---|
| Enoteca del Campo (`vrd:enoteca-del-campo`) | Siena | 3 | 180 |
| Bottega Arno (`vrd:bottega-arno`) | Florence | 3 | 198 |
| Cantinetta della Torre (`vrd:cantinetta-torre`) | Pisa | 2 | 132 |
| Vineria Due Torri (`vrd:due-torri`) | Bologna | 2 | 72 |
| Enoteca Sette Colli (`vrd:sette-colli`) | Rome | 2 | 42 |
| Enoteca dei Navigli (`vrd:navigli`) | Milan | 2 | 42 |

## Places, vineyards and shops

The map of the RDFSharp manual becomes spatial features: the cellar of the cooperative (`vrd:vallerosa`) is a point, the 3 subzones are areas sharing their borders, each shop is a point in its city. New are the 6 vineyards of the cooperative, each a `vr:Vineyard` (a kind of `vr:Area`) that is `vr:partOf` its subzone, `vr:grows` one grape and has a `vr:soil`, and the round of the van, a line from the cellar to the shops of Siena, Florence and Pisa.

| Vineyard | Subzone | Grows | Soil |
|---|---|---|---|
| `vrd:vigna-poggio-sangiovese` | Hilltop | Sangiovese | galestro |
| `vrd:vigna-poggio-canaiolo` | Hilltop | Canaiolo | alberese |
| `vrd:vigna-colle-trebbiano` | North Hill | Trebbiano | Sienese clays |
| `vrd:vigna-colle-malvasia` | North Hill | Malvasia | Sienese clays |
| `vrd:vigna-piana-vermentino` | The Plain | Vermentino | alluvial sands |
| `vrd:vigna-piana-sangiovese` | The Plain | Sangiovese | alluvial sands |

Sangiovese is the only grape grown in 2 subzones: it makes the 2 reds of Poggio Alto and the rosé of Tre Ulivi.
