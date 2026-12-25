---
title: Labels and notations
permalink: /skos/labels/
tagline: Sangioveto, Morellino and Nielluccio are one grape
lede: A concept has one preferred name per language and as many other names as the trade uses. Some names are only there to be found, others deserve facts of their own. SKOS has a label for each case, plus a code for the barrels.
---

> A customer walks into Enoteca Sette Colli in Rome and asks for "a Morellino". The shop still has bottles of the Vallerosa Reserve from the October delivery and does not know it: Morellino is what Sangiovese is called around Scansano, in the Maremma. In the [Datatypes and facets](https://mdesalvo.github.io/RDFSharp/model/datatypes/) chapter of the RDFSharp manual a label was just a string with a language. The wine list needs every name of a grape, and the shops need to find a grape by any of them.
{: .story}

## The names of a grape

| Property | The name is | How many |
|---|---|---|
| `skos:prefLabel` | the one the wine list prints | one per language (S14) |
| `skos:altLabel` | another name in use: a synonym, a local name, a name abroad | any number |
| `skos:hiddenLabel` | a name to be found but never shown, such as a frequent misspelling | any number |

The 3 are annotation properties (S10), sub-properties of `rdfs:label` (S11) with plain literals as values (S12), and no literal may be the value of 2 of them on the same concept (S13): a name is preferred, alternative or hidden, never 2 of these at once. [SKOS Reference](https://www.w3.org/TR/skos-reference/), section 5.

`DeclareConcept` writes the preferred labels. The other 2 have no helper of their own: they are annotation assertions, written with `DeclareAnnotationAxiom`. The file gives Sangiovese 4 alternative labels:

<div class="pair" markdown="1">

```manchester
Individual: vrd:sangiovese
    Annotations: skos:prefLabel "Sangiovese"@IT, skos:prefLabel "Sangiovese"@EN, skos:altLabel "Sangioveto"@IT, skos:altLabel "Prugnolo Gentile"@IT, skos:altLabel "Morellino"@IT, skos:altLabel "Nielluccio"@FR
```

```functional
AnnotationAssertion( skos:prefLabel vrd:sangiovese "Sangiovese"@IT )
AnnotationAssertion( skos:prefLabel vrd:sangiovese "Sangiovese"@EN )
AnnotationAssertion( skos:altLabel vrd:sangiovese "Sangioveto"@IT )
AnnotationAssertion( skos:altLabel vrd:sangiovese "Prugnolo Gentile"@IT )
AnnotationAssertion( skos:altLabel vrd:sangiovese "Morellino"@IT )
AnnotationAssertion( skos:altLabel vrd:sangiovese "Nielluccio"@FR )
```

```xml
<AnnotationAssertion>
  <AnnotationProperty IRI="http://www.w3.org/2004/02/skos/core#prefLabel" />
  <IRI>https://vallerosa.example/id/sangiovese</IRI>
  <Literal xml:lang="IT">Sangiovese</Literal>
</AnnotationAssertion>
<AnnotationAssertion>
  <AnnotationProperty IRI="http://www.w3.org/2004/02/skos/core#prefLabel" />
  <IRI>https://vallerosa.example/id/sangiovese</IRI>
  <Literal xml:lang="EN">Sangiovese</Literal>
</AnnotationAssertion>
<AnnotationAssertion>
  <AnnotationProperty IRI="http://www.w3.org/2004/02/skos/core#altLabel" />
  <IRI>https://vallerosa.example/id/sangiovese</IRI>
  <Literal xml:lang="IT">Sangioveto</Literal>
</AnnotationAssertion>
<AnnotationAssertion>
  <AnnotationProperty IRI="http://www.w3.org/2004/02/skos/core#altLabel" />
  <IRI>https://vallerosa.example/id/sangiovese</IRI>
  <Literal xml:lang="IT">Prugnolo Gentile</Literal>
</AnnotationAssertion>
<AnnotationAssertion>
  <AnnotationProperty IRI="http://www.w3.org/2004/02/skos/core#altLabel" />
  <IRI>https://vallerosa.example/id/sangiovese</IRI>
  <Literal xml:lang="IT">Morellino</Literal>
</AnnotationAssertion>
<AnnotationAssertion>
  <AnnotationProperty IRI="http://www.w3.org/2004/02/skos/core#altLabel" />
  <IRI>https://vallerosa.example/id/sangiovese</IRI>
  <Literal xml:lang="FR">Nielluccio</Literal>
</AnnotationAssertion>
```

```csharp
using OWLSharp;
using OWLSharp.Ontology;
using OWLSharp.Reasoner;
using OWLSharp.Extensions.SKOS;
using RDFSharp.Model;

OWLOntology vallerosa = await OWLOntology.FromFileAsync(OWLEnums.OWLFormats.OWL2XML, "vallerosa-linked.owx");
await vallerosa.InitializeSKOSAsync();

RDFNamespace vr = new RDFNamespace("vr", "https://vallerosa.example/vocab#");
RDFNamespace vrd = new RDFNamespace("vrd", "https://vallerosa.example/id/");

OWLNamedIndividual grapes = new RDFResource(vrd + "grapes").ToEntity<OWLNamedIndividual>();
OWLNamedIndividual sangiovese = new RDFResource(vrd + "sangiovese").ToEntity<OWLNamedIndividual>();

OWLAnnotationProperty prefLabel = RDFVocabulary.SKOS.PREF_LABEL.ToEntity<OWLAnnotationProperty>();
OWLAnnotationProperty altLabel = RDFVocabulary.SKOS.ALT_LABEL.ToEntity<OWLAnnotationProperty>();
OWLAnnotationProperty hiddenLabel = RDFVocabulary.SKOS.HIDDEN_LABEL.ToEntity<OWLAnnotationProperty>();

OWLLiteral italianName = new OWLLiteral(new RDFPlainLiteral("Sangiovese", "it"));
OWLLiteral englishName = new OWLLiteral(new RDFPlainLiteral("Sangiovese", "en"));
OWLLiteral sangiovetoName = new OWLLiteral(new RDFPlainLiteral("Sangioveto", "it"));
OWLLiteral prugnoloName = new OWLLiteral(new RDFPlainLiteral("Prugnolo Gentile", "it"));
OWLLiteral morellinoName = new OWLLiteral(new RDFPlainLiteral("Morellino", "it"));
OWLLiteral nielluccioName = new OWLLiteral(new RDFPlainLiteral("Nielluccio", "fr"));

vallerosa.DeclareConcept(sangiovese, new[] { italianName, englishName }, grapes);
vallerosa.DeclareAnnotationAxiom(new OWLAnnotationAssertion(altLabel, sangiovese.GetIRI(), sangiovetoName));
vallerosa.DeclareAnnotationAxiom(new OWLAnnotationAssertion(altLabel, sangiovese.GetIRI(), prugnoloName));
vallerosa.DeclareAnnotationAxiom(new OWLAnnotationAssertion(altLabel, sangiovese.GetIRI(), morellinoName));
vallerosa.DeclareAnnotationAxiom(new OWLAnnotationAssertion(altLabel, sangiovese.GetIRI(), nielluccioName));
```

</div>

Prugnolo Gentile is the name of Sangiovese around Montepulciano, Nielluccio its name in Corsica. The calls repeat what the file already holds and add nothing.

## A customer asks for Morellino

The shops get a search box: any name in, the grape out, then the wines made from it. The search reads the 3 label properties of every concept of the wine list:

```csharp
OWLObjectProperty grape = new RDFResource(vr + "grape").ToEntity<OWLObjectProperty>();

List<OWLNamedIndividual> FindGrapes(string name)
{
    List<string> labelProperties = new List<string> { prefLabel.GetIRI().ToString(), altLabel.GetIRI().ToString(), hiddenLabel.GetIRI().ToString() };
    List<string> named = vallerosa.GetAnnotationAxiomsOfType<OWLAnnotationAssertion>()
        .Where(annotation => labelProperties.Contains(annotation.AnnotationProperty.GetIRI().ToString())
                              && string.Equals(annotation.ValueLiteral?.Value, name, StringComparison.OrdinalIgnoreCase))
        .Select(annotation => annotation.SubjectIRI)
        .ToList();
    return vallerosa.GetConceptsInScheme(grapes).Where(concept => named.Contains(concept.GetIRI().ToString())).ToList();
}

void WinesOf(string name)
{
    foreach (OWLNamedIndividual found in FindGrapes(name))
        foreach (OWLObjectPropertyAssertion madeFrom in vallerosa.GetAssertionAxiomsOfType<OWLObjectPropertyAssertion>()
                     .Where(assertion => assertion.ObjectPropertyExpression.GetIRI().Equals(grape.GetIRI())
                                          && assertion.TargetIndividualExpression.GetIRI().Equals(found.GetIRI())))
            Console.WriteLine($"{name}: {madeFrom.SourceIndividualExpression.GetIRI()}");
}

WinesOf("Morellino");
```

<div class="result" markdown="1">

```
Morellino: https://vallerosa.example/id/rosso-2021
Morellino: https://vallerosa.example/id/riserva-2019
Morellino: https://vallerosa.example/id/rosato-2024
```

</div>

3 wines of the cooperative are made from Sangiovese: the Red, the Reserve and the rosé. The shop in Rome offers the Reserve.

## The misspelling on the order forms

The order forms from Milan often say "Sangioveze". The wine list must never print it, but the search should still find Sangiovese. That is a hidden label:

<div class="pair" markdown="1">

```manchester
Individual: vrd:sangiovese
    Annotations: skos:hiddenLabel "Sangioveze"@IT
```

```functional
AnnotationAssertion( skos:hiddenLabel vrd:sangiovese "Sangioveze"@IT )
```

```xml
<AnnotationAssertion>
  <AnnotationProperty IRI="http://www.w3.org/2004/02/skos/core#hiddenLabel" />
  <IRI>https://vallerosa.example/id/sangiovese</IRI>
  <Literal xml:lang="IT">Sangioveze</Literal>
</AnnotationAssertion>
```

```csharp
vallerosa.DeclareAnnotationAxiom(new OWLAnnotationAssertion(hiddenLabel, sangiovese.GetIRI(), new OWLLiteral(new RDFPlainLiteral("Sangioveze", "it"))));

WinesOf("Sangioveze");
```

</div>

<div class="result" markdown="1">

```
Sangioveze: https://vallerosa.example/id/rosso-2021
Sangioveze: https://vallerosa.example/id/riserva-2019
Sangioveze: https://vallerosa.example/id/rosato-2024
```

</div>

## A name with a story

"Morellino" is more than a string: it is the name used around Scansano and the cooperative wants to say so. A plain label cannot carry facts, it is a literal. SKOS-XL (SKOS Reference, appendix B) turns a label into an individual of `skosxl:Label` with its text in `skosxl:literalForm`, exactly one per label (S52); the concept points to it with `skosxl:prefLabel`, `skosxl:altLabel` or `skosxl:hiddenLabel`.

| Method | Writes |
|---|---|
| `DeclareLabel(label, literalForm)` | the label as an individual of `skosxl:Label` and its `skosxl:literalForm` |
| `DeclarePreferredLabel(concept, label)` | `skosxl:prefLabel` from the concept to the label |
| `DeclareAlternativeLabel(concept, label)` | `skosxl:altLabel` from the concept to the label |
| `DeclareHiddenLabel(concept, label)` | `skosxl:hiddenLabel` from the concept to the label |

The 3 relation methods declare the concept as `DeclareConcept` would and the label as a named individual; `DeclareLabel` gives it its class and its text. A null argument throws an `OWLException`.

<div class="pair" markdown="1">

```manchester
Individual: vrd:sangiovese
    Facts: skosxl:altLabel vrd:label-morellino

Individual: vrd:label-morellino
    Types: skosxl:Label
    Facts: skosxl:literalForm "Morellino"@IT
    Annotations: rdfs:comment "The name of Sangiovese around Scansano, in the Maremma."@EN
```

```functional
ClassAssertion( skosxl:Label vrd:label-morellino )
DataPropertyAssertion( skosxl:literalForm vrd:label-morellino "Morellino"@IT )
ObjectPropertyAssertion( skosxl:altLabel vrd:sangiovese vrd:label-morellino )
AnnotationAssertion( rdfs:comment vrd:label-morellino "The name of Sangiovese around Scansano, in the Maremma."@EN )
```

```xml
<ClassAssertion>
  <Class IRI="http://www.w3.org/2008/05/skos-xl#Label" />
  <NamedIndividual IRI="https://vallerosa.example/id/label-morellino" />
</ClassAssertion>
<DataPropertyAssertion>
  <DataProperty IRI="http://www.w3.org/2008/05/skos-xl#literalForm" />
  <NamedIndividual IRI="https://vallerosa.example/id/label-morellino" />
  <Literal xml:lang="IT">Morellino</Literal>
</DataPropertyAssertion>
<ObjectPropertyAssertion>
  <ObjectProperty IRI="http://www.w3.org/2008/05/skos-xl#altLabel" />
  <NamedIndividual IRI="https://vallerosa.example/id/sangiovese" />
  <NamedIndividual IRI="https://vallerosa.example/id/label-morellino" />
</ObjectPropertyAssertion>
<AnnotationAssertion>
  <AnnotationProperty IRI="http://www.w3.org/2000/01/rdf-schema#comment" />
  <IRI>https://vallerosa.example/id/label-morellino</IRI>
  <Literal xml:lang="EN">The name of Sangiovese around Scansano, in the Maremma.</Literal>
</AnnotationAssertion>
```

```csharp
OWLNamedIndividual morellinoLabel = new RDFResource(vrd + "label-morellino").ToEntity<OWLNamedIndividual>();

OWLAnnotationProperty comment = RDFVocabulary.RDFS.COMMENT.ToEntity<OWLAnnotationProperty>();

vallerosa.DeclareLabel(morellinoLabel, new OWLLiteral(new RDFPlainLiteral("Morellino", "it")));
vallerosa.DeclareAlternativeLabel(sangiovese, morellinoLabel);
vallerosa.DeclareAnnotationAxiom(new OWLAnnotationAssertion(comment, morellinoLabel.GetIRI(), new OWLLiteral(new RDFPlainLiteral("The name of Sangiovese around Scansano, in the Maremma.", "en"))));
```

</div>

Sangiovese keeps both forms of the name: the plain label for the search box, the SKOS-XL one for its story.

## A Brunello at the counter

In Siena the customers of Enoteca del Campo ask for "a Brunello", the name of Sangiovese around Montalcino. The cooperative adds it with its story, as it did with Morellino, but forgets the plain label. The search box finds nothing:

```csharp
OWLNamedIndividual brunelloLabel = new RDFResource(vrd + "label-brunello").ToEntity<OWLNamedIndividual>();

vallerosa.DeclareLabel(brunelloLabel, new OWLLiteral(new RDFPlainLiteral("Brunello", "it")));
vallerosa.DeclareAlternativeLabel(sangiovese, brunelloLabel);
vallerosa.DeclareAnnotationAxiom(new OWLAnnotationAssertion(comment, brunelloLabel.GetIRI(), new OWLLiteral(new RDFPlainLiteral("The name of Sangiovese around Montalcino.", "en"))));

Console.WriteLine($"{FindGrapes("Brunello").Count} grapes");
```

<div class="result" markdown="1">

```
0 grapes
```

</div>

For SKOS-XL the name is there already: a concept with a `skosxl:altLabel` has the text of that label as a plain `skos:altLabel`. The reasoner of OWLSharp cannot tell. The rule is a chain of 2 properties that ends on a literal, while the chains of OWL2 link individuals only; the SKOS-XL ontology itself leaves it in a comment. `SKOSReasoner` has it, with one rule per kind of label in `SKOSEnums.SKOSReasonerRules`:

| Rule | From the literal form of a | Deduces a | SKOS Reference |
|---|---|---|---|
| `PreferredLabelEntailment` | `skosxl:prefLabel` | `skos:prefLabel` | S55 |
| `AlternativeLabelEntailment` | `skosxl:altLabel` | `skos:altLabel` | S56 |
| `HiddenLabelEntailment` | `skosxl:hiddenLabel` | `skos:hiddenLabel` | S57 |

`SKOSReasoner.Default` has all 3, while `AddRule` builds a reasoner with only the ones you choose. `ApplyToOntologyAsync` adds the plain labels to the ontology and returns them as a list of `OWLInference`:

```csharp
List<OWLInference> plainLabels = await SKOSReasoner.Default.ApplyToOntologyAsync(vallerosa);
foreach (OWLInference inference in plainLabels)
{
    OWLAnnotationAssertion plainLabel = (OWLAnnotationAssertion)inference.Axiom;
    Console.WriteLine($"{inference.RuleName}: {plainLabel.SubjectIRI} {plainLabel.ValueLiteral.Value}");
}

WinesOf("Brunello");
```

<div class="result" markdown="1">

```
SKOSAlternativeLabelEntailmentRule: https://vallerosa.example/id/sangiovese Brunello
Brunello: https://vallerosa.example/id/rosso-2021
Brunello: https://vallerosa.example/id/riserva-2019
Brunello: https://vallerosa.example/id/rosato-2024
```

</div>

One label only: a plain label that is already there, as Morellino is, is not deduced again. The shop in Siena can now offer the Reserve to whoever asks for a Brunello, with a word on where the name comes from.

## The codes on the barrels

The cellar marks every barrel with a short code for its grape. A code that identifies a concept within a scheme is a notation, `skos:notation`: a data property (S15) whose value is a typed literal, the datatype naming the system of codes (SKOS Reference, section 6).

<!-- pagecheck: skip -->
```csharp
public static OWLOntology DeclareNotation(this OWLOntology ontology, OWLNamedIndividual concept, OWLLiteral notation)
```

`DeclareNotation` declares the concept and asserts the notation. The cellar codes are plain strings, so their datatype is `xsd:string`:

<div class="pair" markdown="1">

```manchester
Individual: vrd:sangiovese
    Facts: skos:notation "SAN"^^xsd:string
```

```functional
DataPropertyAssertion( skos:notation vrd:sangiovese "SAN"^^xsd:string )
```

```xml
<DataPropertyAssertion>
  <DataProperty IRI="http://www.w3.org/2004/02/skos/core#notation" />
  <NamedIndividual IRI="https://vallerosa.example/id/sangiovese" />
  <Literal datatypeIRI="http://www.w3.org/2001/XMLSchema#string">SAN</Literal>
</DataPropertyAssertion>
```

```csharp
vallerosa.DeclareNotation(sangiovese, new OWLLiteral(new RDFTypedLiteral("SAN", RDFModelEnums.RDFDatatypes.XSD_STRING)));

OWLNamedIndividualView sangioveseView = new OWLNamedIndividualView(sangiovese, vallerosa);
foreach (OWLDataPropertyAssertion code in await sangioveseView.DataAssertionsAsync())
    Console.WriteLine($"{code.DataProperty.GetIRI()} {code.Literal.Value}");
```

</div>

<div class="result" markdown="1">

```
http://www.w3.org/2004/02/skos/core#notation SAN
```

</div>

2 concepts of the same scheme should not share a notation, or a barrel code would stand for 2 grapes: the [validator]({{ '/skos/validator/' | relative_url }}) checks it, together with the names that clash.
