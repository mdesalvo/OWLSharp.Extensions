# The OWLSharp.Extensions manual

This folder is the source of https://mdesalvo.github.io/OWLSharp.Extensions/, built by GitHub Pages with Jekyll from the `master` branch. It is not part of the NuGet package. It shares its look, its building blocks and its running example with the manuals of [RDFSharp](https://mdesalvo.github.io/RDFSharp/) and [OWLSharp](https://mdesalvo.github.io/OWLSharp/): this one starts where the OWLSharp manual ends.

## Preview it locally

```shell
cd docs
docker run --rm -p 4000:4000 -v "$PWD":/srv/jekyll jekyll/jekyll:pages jekyll serve --host 0.0.0.0 --baseurl /OWLSharp.Extensions --force_polling
```

Then open http://localhost:4000/OWLSharp.Extensions/. The `jekyll/jekyll:pages` image carries the same Jekyll, kramdown and Rouge that GitHub Pages uses.

## How it is organized

| Path | Holds |
|---|---|
| `_data/nav.yml` | the index: groups, pages and their order. The order is the reading order, which the pager at the foot of every page follows |
| `_layouts/default.html` | the only layout: top bar, index, page header, pager |
| `_includes/` | the logo and the cards that list the pages of a group on its overview |
| `assets/css/site.css`, `assets/js/site.js` | the whole look and behaviour, no framework |
| `assets/data/` | the Vallerosa files every example works on |
| `index.md`, `getting-started.md`, `vallerosa.md`, `going-further.md` | the pages outside the 3 groups |
| `skos/`, `time/`, `geo/` | one Markdown file per page of each group |

A new page needs a file and a line in `nav.yml`. Its front matter:

```yaml
---
title: Hierarchies and associations            # as in nav.yml
permalink: /skos/hierarchies/                  # as in nav.yml
tagline: What a concept is a kind of, what it goes with   # one line, shown in italics under the title
lede: Say once that Sangiovese is a black grape: every query for black grapes then finds it.   # one or two sentences
---
```

The eyebrow above the title (the name of the group, such as "Vocabularies") is computed from `nav.yml`.

## The running example

Every example works on the Vallerosa case, described in `vallerosa.md`. The ontology is `assets/data/vallerosa-linked.owx` (OWL2/XML), with the same content in `vallerosa-linked.omn` (Manchester): both are written by the helpers of this library from the ontology of the OWLSharp manual (`assets/data/vallerosa.owx`) and the map and sales of the RDFSharp manual (`assets/data/vallerosa-sales.ttl`), by a generator outside the repository. They carry no import: every example loads the file, then calls `InitializeSKOSAsync`, `InitializeTIMEAsync` or `InitializeGEOAsync`. Use the IRIs of that page, its prefixes (`vr:` for the vocabulary, `vrd:` for the data, `gc:` and `ws:` for the 2 wine guides), its wines and its numbers. Do not invent new wines, producers or prices; when a chapter needs something new (a hidden label, a geologic era, a new plot), give it a `vr:` or `vrd:` IRI and keep it inside that chapter.

**Continuity.** Every chapter picks up an example of the RDFSharp or OWLSharp manual and carries it to what only the LinkedData ontologies can say: the 100 km query of the RDFSharp GeoSPARQL chapter becomes a buffer geometry, the `owl:sameAs` of the grapes meets `skos:exactMatch`, the dates of the sales, which OWL2 has no datatype for, become OWL-TIME instants. The story block names the chapter it continues, with a link.

## Building blocks

**The story.** Each chapter opens with one or 2 sentences on what happens at Vallerosa, in a story block:

```markdown
> The [GeoSPARQL chapter](https://mdesalvo.github.io/RDFSharp/query/geosparql/) of the RDFSharp manual draws the 100 km of the van with a query. Here the delivery area becomes a geometry of the ontology.
{: .story}
```

**Pairs.** When an example has a standard form and a C# form, put them in a pair, the standard forms first. Readers switch between them with tabs; a pair of 2 short blocks appears side by side. The reader's choice of language is remembered across pages. An axiom is given in the 3 syntaxes of OWL2, in this order: Manchester, Functional, OWL2/XML, then C#. The Functional and OWL2/XML text is the one the library writes for the axioms of the Manchester block (OWL2/XML is the native format of OWLSharp). When a helper writes several axioms, the pair shows them all; where Manchester has no form for an axiom, the pair starts with Functional.

````markdown
<div class="pair" markdown="1">

```manchester
Individual: vrd:sangiovese
    Facts: skos:broader vrd:black-grapes
```

```functional
ObjectPropertyAssertion( skos:broader vrd:sangiovese vrd:black-grapes )
```

```xml
<ObjectPropertyAssertion>
  <ObjectProperty IRI="http://www.w3.org/2004/02/skos/core#broader" />
  <NamedIndividual IRI="https://vallerosa.example/id/sangiovese" />
  <NamedIndividual IRI="https://vallerosa.example/id/black-grapes" />
</ObjectPropertyAssertion>
```

```csharp
vallerosa.DeclareBroaderConcept(sangiovese, blackGrapes);
```

</div>
````

Tab labels come from the fence language (`manchester`, `functional`, `xml` as OWL2/XML, `turtle`, `sparql`, `csharp`, `json`, `shell`). For anything else, or to rename them, add `data-labels="RDF/XML,C#"` to the div.

**Results.** What a program prints goes in a result block right after the code that produced it. It must be copied from a real run, never written by hand:

````markdown
<div class="result" markdown="1">

```
https://vallerosa.example/id/black-grapes
```

</div>
````

Add `data-label="vallerosa-linked.omn"` to name it after a file instead of "Result".

**Checking the pages.** The C# blocks of a page run in order as one program, so a later block uses what an earlier one declared; every result block is compared with what its block prints. 2 HTML comments, invisible on the site, steer that check: `<!-- pagecheck: skip -->` on the line before a fence leaves that block out (a signature, a fragment) while a comment opened by `<!-- pagecheck: prelude` holds code run before the first block, for a page that shows only part of what it needs.

**Diagrams.** A fenced `mermaid` block becomes a diagram, in the notation of the RDFSharp manual: individuals and classes are stadiums with the class `res`, literals are boxes with the class `lit`, anonymous individuals are stadiums with the class `blank`, properties are labelled arrows. Write quotes inside labels as `#quot;`. A diagram earns its place when it shows a shape the text cannot, such as the 2 schemes of the wine guides and the mappings between them. One per page at most, usually none.

**Notes.** A blockquote followed by `{: .tip}` or `{: .warn}` becomes a tip or a warning. Keep them rare.

## Writing rules

- English, second person, present tense. Plain words first, the term of art right after: "a defined class, one whose members the reasoner finds by itself".
- The API first: what a member does, its exact semantics and its edge cases, in tables where they help. Vallerosa comes in small doses, in the story and in the examples.
- Never a comma before "and", never a sentence that opens with "And" or "Or".
- Numbers in digits: 42 rules, 30 checks, 2 phases. A quotation of another document stays as it was written.
- C# uses the helpers of the library rather than the axiom lists: the `Declare...` methods of `SKOSHelper`, `TIMEHelper` and `GEOHelper` first, then those of OWLSharp (`DeclareEntity`, the `Declare...Axiom` methods) for what they do not cover; the `Get...` and `Check...` methods of the 3 helpers, `TIMEInstantHelper`, `TIMEIntervalHelper` and the views of OWLSharp to read. A list is touched directly only where no helper does the job (`RemoveAll`, counts).
- C# follows the library: explicit types, entities made with `ToEntity<T>()` (`OWLClass redWine = new RDFResource(vr + "RedWine").ToEntity<OWLClass>();`), descriptive names, entities declared as locals before the axioms that use them, the `Async` methods. No `var`.
- Every claim about SKOS, OWL-TIME, GeoSPARQL or OWL2 is checked against the W3C or OGC standard and against the source of the library.
- Every example must compile and run against the current source of the library, not against older documentation. Every output shown must come from running it.

**Mermaid gotchas.** Never use `graph`, `end` or `subgraph` as a node id. Inside a label, write quotes as `#quot;` and the colon of an IRI scheme as `#58;` (`https#58;//...`): Mermaid otherwise takes an IRI for a Markdown link and refuses it.
