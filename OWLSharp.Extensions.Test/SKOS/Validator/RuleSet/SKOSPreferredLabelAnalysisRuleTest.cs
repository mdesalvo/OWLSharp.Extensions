/*
  Copyright 2014-2026 Marco De Salvo
  Licensed under the Apache License, Version 2.0 (the "License");
  you may not use this file except in compliance with the License.
  You may obtain a copy of the License at
    http://www.apache.org/licenses/LICENSE-2.0
  Unless required by applicable law or agreed to in writing, software
  distributed under the License is distributed on an "AS IS" BASIS,
  WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
  See the License for the specific language governing permissions and
  limitations under the License.
*/

using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OWLSharp.Extensions.SKOS;
using OWLSharp.Ontology;
using OWLSharp.Validator;
using RDFSharp.Model;

namespace OWLSharp.Extensions.Test.SKOS;

[TestClass]
public class SKOSPreferredLabelAnalysisRuleTest
{
    #region Tests
    [TestMethod]
    public async Task ShouldAnalyzePreferredLabel()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>()),
                new OWLDeclaration(new OWLAnnotationProperty(RDFVocabulary.SKOS.PREF_LABEL)),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptA"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptB"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptC")))
            ],
            AnnotationAxioms = [
                new OWLAnnotationAssertion(
                    new OWLAnnotationProperty(RDFVocabulary.SKOS.PREF_LABEL),
                    new RDFResource("ex:ConceptA"),
                    new OWLLiteral(new RDFPlainLiteral("This is concept A", "en-US"))),
                new OWLAnnotationAssertion(
                    new OWLAnnotationProperty(RDFVocabulary.SKOS.PREF_LABEL),
                    new RDFResource("ex:ConceptA"),
                    new OWLLiteral(new RDFPlainLiteral("This is concept A again", "en-US"))), //clash on EN-US
                new OWLAnnotationAssertion(
                    new OWLAnnotationProperty(RDFVocabulary.SKOS.PREF_LABEL),
                    new RDFResource("ex:ConceptA"),
                    new OWLLiteral(new RDFPlainLiteral("This is concept A"))),
                new OWLAnnotationAssertion(
                    new OWLAnnotationProperty(RDFVocabulary.SKOS.PREF_LABEL),
                    new RDFResource("ex:ConceptB"),
                    new OWLLiteral(new RDFPlainLiteral("This is concept B", "en-US"))),
                new OWLAnnotationAssertion(
                    new OWLAnnotationProperty(RDFVocabulary.SKOS.PREF_LABEL),
                    new RDFResource("ex:ConceptB"),
                    new OWLLiteral(new RDFPlainLiteral("Questo e' il concetto B", "it-IT")))
            ],
            AssertionAxioms = [
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptC")))
            ]
        };
        List<OWLIssue> issues = await SKOSPreferredLabelAnalysisRule.ExecuteRuleAsync(ontology);

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Error));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, SKOSPreferredLabelAnalysisRule.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Description, SKOSPreferredLabelAnalysisRule.rulesugg1)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, "SKOS concept 'ex:ConceptA' should be adjusted to not have more than one occurrence of the same language tag (EN-US) in skos:prefLabel values")));
    }

    [TestMethod]
    public async Task ShouldAnalyzePreferredLabelOncePerLanguageTag()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>()),
                new OWLDeclaration(new OWLAnnotationProperty(RDFVocabulary.SKOS.PREF_LABEL)),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:Sangiovese")))
            ],
            AnnotationAxioms = [
                new OWLAnnotationAssertion(
                    new OWLAnnotationProperty(RDFVocabulary.SKOS.PREF_LABEL),
                    new RDFResource("ex:Sangiovese"),
                    new OWLLiteral(new RDFPlainLiteral("Sangiovese", "en"))),
                new OWLAnnotationAssertion(
                    new OWLAnnotationProperty(RDFVocabulary.SKOS.PREF_LABEL),
                    new RDFResource("ex:Sangiovese"),
                    new OWLLiteral(new RDFPlainLiteral("Sangioveto", "en"))),
                new OWLAnnotationAssertion(
                    new OWLAnnotationProperty(RDFVocabulary.SKOS.PREF_LABEL),
                    new RDFResource("ex:Sangiovese"),
                    new OWLLiteral(new RDFPlainLiteral("Morellino", "en"))), //3 labels clash on EN: one issue
                new OWLAnnotationAssertion(
                    new OWLAnnotationProperty(RDFVocabulary.SKOS.PREF_LABEL),
                    new RDFResource("ex:Sangiovese"),
                    new OWLLiteral(new RDFPlainLiteral("Sangiovese", "it"))),
                new OWLAnnotationAssertion(
                    new OWLAnnotationProperty(RDFVocabulary.SKOS.PREF_LABEL),
                    new RDFResource("ex:Sangiovese"),
                    new OWLLiteral(new RDFPlainLiteral("Prugnolo Gentile", "it"))), //clash on IT: a second issue
                new OWLAnnotationAssertion(
                    new OWLAnnotationProperty(RDFVocabulary.SKOS.PREF_LABEL),
                    new RDFResource("ex:Sangiovese"),
                    new OWLLiteral(new RDFPlainLiteral("Nielluccio", "fr"))),
                new OWLAnnotationAssertion(
                    new OWLAnnotationProperty(RDFVocabulary.SKOS.PREF_LABEL),
                    new RDFResource("ex:Sangiovese"),
                    new OWLLiteral(new RDFPlainLiteral("Nielluccio", "fr"))) //same text twice on FR: no clash
            ],
            AssertionAxioms = [
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:Sangiovese")))
            ]
        };
        List<OWLIssue> issues = await SKOSPreferredLabelAnalysisRule.ExecuteRuleAsync(ontology);

        Assert.IsNotNull(issues);
        Assert.HasCount(2, issues);
        Assert.IsTrue(issues.Exists(iss => string.Equals(iss.Suggestion, "SKOS concept 'ex:Sangiovese' should be adjusted to not have more than one occurrence of the same language tag (EN) in skos:prefLabel values")));
        Assert.IsTrue(issues.Exists(iss => string.Equals(iss.Suggestion, "SKOS concept 'ex:Sangiovese' should be adjusted to not have more than one occurrence of the same language tag (IT) in skos:prefLabel values")));
    }

    [TestMethod]
    public async Task ShouldAnalyzePreferredXLabel()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>()),
                new OWLDeclaration(RDFVocabulary.SKOS.SKOSXL.LABEL.ToEntity<OWLClass>()),
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.SKOS.SKOSXL.PREF_LABEL)),
                new OWLDeclaration(new OWLDataProperty(RDFVocabulary.SKOS.SKOSXL.LITERAL_FORM)),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptA"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptB"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptC"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:LabelA"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:LabelA2"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:LabelB"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:LabelB2"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:LabelC")))
            ],
            AssertionAxioms = [
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.SKOSXL.LABEL.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:LabelA"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.SKOSXL.LABEL.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:LabelA2"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.SKOSXL.LABEL.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:LabelB"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.SKOSXL.LABEL.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:LabelB2"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptC"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.SKOSXL.LABEL.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:LabelC"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.SKOSXL.PREF_LABEL),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:LabelA"))),
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(RDFVocabulary.SKOS.SKOSXL.LITERAL_FORM),
                    new OWLNamedIndividual(new RDFResource("ex:LabelA")),
                    new OWLLiteral(new RDFPlainLiteral("This is concept A", "en-US"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.SKOSXL.PREF_LABEL),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:LabelA2"))),
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(RDFVocabulary.SKOS.SKOSXL.LITERAL_FORM),
                    new OWLNamedIndividual(new RDFResource("ex:LabelA2")),
                    new OWLLiteral(new RDFPlainLiteral("This is concept A again", "en-US"))), //clash on EN-US
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.SKOSXL.PREF_LABEL),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB")),
                    new OWLNamedIndividual(new RDFResource("ex:LabelB"))),
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(RDFVocabulary.SKOS.SKOSXL.LITERAL_FORM),
                    new OWLNamedIndividual(new RDFResource("ex:LabelB")),
                    new OWLLiteral(new RDFPlainLiteral("This is concept B"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.SKOSXL.PREF_LABEL),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB")),
                    new OWLNamedIndividual(new RDFResource("ex:LabelB2"))),
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(RDFVocabulary.SKOS.SKOSXL.LITERAL_FORM),
                    new OWLNamedIndividual(new RDFResource("ex:LabelB2")),
                    new OWLLiteral(new RDFPlainLiteral("This is concept B", "en-US"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.SKOSXL.PREF_LABEL),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptC")),
                    new OWLNamedIndividual(new RDFResource("ex:LabelC"))),
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(RDFVocabulary.SKOS.SKOSXL.LITERAL_FORM),
                    new OWLNamedIndividual(new RDFResource("ex:LabelC")),
                    new OWLLiteral(new RDFPlainLiteral("This is concept C")))
            ]
        };
        List<OWLIssue> issues = await SKOSPreferredLabelAnalysisRule.ExecuteRuleAsync(ontology);

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(issues.TrueForAll(iss => iss.Severity == OWLEnums.OWLIssueSeverity.Error));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.RuleName, SKOSPreferredLabelAnalysisRule.rulename)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Description, SKOSPreferredLabelAnalysisRule.rulesugg2)));
        Assert.IsTrue(issues.TrueForAll(iss => string.Equals(iss.Suggestion, "SKOS concept 'ex:ConceptA' should be adjusted to not have more than one occurrence of the same language tag (EN-US) in skosxl:prefLabel values")));
    }
    [TestMethod]
    public async Task ShouldAnalyzePreferredXLabelAssertedThroughInverse()
    {
        OWLObjectPropertyAssertion inverseXLPrefLabelAsn = new OWLObjectPropertyAssertion(
            new OWLObjectInverseOf(new OWLObjectProperty(RDFVocabulary.SKOS.SKOSXL.PREF_LABEL)),
            new OWLNamedIndividual(new RDFResource("ex:LabelA2")),
            new OWLNamedIndividual(new RDFResource("ex:ConceptA")));
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>()),
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.SKOS.SKOSXL.PREF_LABEL)),
                new OWLDeclaration(new OWLDataProperty(RDFVocabulary.SKOS.SKOSXL.LITERAL_FORM)),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptA"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:LabelA"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:LabelA2")))
            ],
            AssertionAxioms = [
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.SKOSXL.PREF_LABEL),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:LabelA"))),
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(RDFVocabulary.SKOS.SKOSXL.LITERAL_FORM),
                    new OWLNamedIndividual(new RDFResource("ex:LabelA")),
                    new OWLLiteral(new RDFPlainLiteral("This is concept A", "en-US"))),
                inverseXLPrefLabelAsn, //LabelA2 is a preferred label of ConceptA, written from the side of the label
                new OWLDataPropertyAssertion(
                    new OWLDataProperty(RDFVocabulary.SKOS.SKOSXL.LITERAL_FORM),
                    new OWLNamedIndividual(new RDFResource("ex:LabelA2")),
                    new OWLLiteral(new RDFPlainLiteral("This is concept A again", "en-US"))) //clash on EN-US
            ]
        };
        List<OWLIssue> issues = await SKOSPreferredLabelAnalysisRule.ExecuteRuleAsync(ontology);

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.IsTrue(string.Equals(issues[0].Suggestion, "SKOS concept 'ex:ConceptA' should be adjusted to not have more than one occurrence of the same language tag (EN-US) in skosxl:prefLabel values"));
        Assert.IsInstanceOfType<OWLObjectInverseOf>(inverseXLPrefLabelAsn.ObjectPropertyExpression); //the validation leaves the ontology as it was
        Assert.IsTrue(inverseXLPrefLabelAsn.SourceIndividualExpression.GetIRI().Equals(new RDFResource("ex:LabelA2")));
    }
    #endregion
}