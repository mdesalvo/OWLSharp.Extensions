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
public class SKOSRelatedConceptAnalysisRuleTest
{
    #region Tests
    [TestMethod]
    public async Task ShouldAnalyzeRelatedConceptAndViolateRule1A()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(RDFVocabulary.SKOS.CONCEPT_SCHEME.ToEntity<OWLClass>()),
                new OWLDeclaration(RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>()),
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME)),
                new OWLDeclaration(RDFVocabulary.SKOS.RELATED.ToEntity<OWLObjectProperty>()),
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.SKOS.BROADER)),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptA"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptB"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptC")))
            ],
            AssertionAxioms = [
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT_SCHEME.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptC"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptC")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLObjectPropertyAssertion(
                    RDFVocabulary.SKOS.RELATED.ToEntity<OWLObjectProperty>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.BROADER),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB"))), //clash
                new OWLObjectPropertyAssertion(
                    RDFVocabulary.SKOS.RELATED.ToEntity<OWLObjectProperty>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptC")))
            ]
        };
        List<OWLIssue> issues = await SKOSRelatedConceptAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.AreEqual(OWLEnums.OWLIssueSeverity.Error, issues[0].Severity);
        Assert.IsTrue(string.Equals(issues[0].RuleName, SKOSRelatedConceptAnalysisRule.rulename));
        Assert.IsTrue(string.Equals(issues[0].Description, SKOSRelatedConceptAnalysisRule.rulesugg1A));
        Assert.IsTrue(string.Equals(issues[0].Suggestion, "SKOS concepts 'ex:ConceptA' and 'ex:ConceptB' should be adjusted to not clash on associative VS hierarchical relations (skos:related VS skos:broader)"));
    }

    [TestMethod]
    public async Task ShouldAnalyzeRelatedConceptAndViolateRule1B()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(RDFVocabulary.SKOS.CONCEPT_SCHEME.ToEntity<OWLClass>()),
                new OWLDeclaration(RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>()),
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME)),
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.SKOS.RELATED_MATCH)),
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.SKOS.BROADER)),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptA"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptB"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptC")))
            ],
            AssertionAxioms = [
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT_SCHEME.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptC"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptC")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.RELATED_MATCH),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.BROADER),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB"))), //clash
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.RELATED_MATCH),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptC")))
            ]
        };
        List<OWLIssue> issues = await SKOSRelatedConceptAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.AreEqual(OWLEnums.OWLIssueSeverity.Error, issues[0].Severity);
        Assert.IsTrue(string.Equals(issues[0].RuleName, SKOSRelatedConceptAnalysisRule.rulename));
        Assert.IsTrue(string.Equals(issues[0].Description, SKOSRelatedConceptAnalysisRule.rulesugg1B));
        Assert.IsTrue(string.Equals(issues[0].Suggestion, "SKOS concepts 'ex:ConceptA' and 'ex:ConceptB' should be adjusted to not clash on associative VS hierarchical relations (skos:relatedMatch VS skos:broader)"));
    }

    [TestMethod]
    public async Task ShouldAnalyzeRelatedConceptAndViolateRule1AThroughNarrower()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(RDFVocabulary.SKOS.CONCEPT_SCHEME.ToEntity<OWLClass>()),
                new OWLDeclaration(RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>()),
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME)),
                new OWLDeclaration(RDFVocabulary.SKOS.RELATED.ToEntity<OWLObjectProperty>()),
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.SKOS.NARROWER)),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptA"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptB"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptC")))
            ],
            AssertionAxioms = [
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT_SCHEME.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptC"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptC")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLObjectPropertyAssertion(
                    RDFVocabulary.SKOS.RELATED.ToEntity<OWLObjectProperty>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.NARROWER),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB"))), //clash
                new OWLObjectPropertyAssertion(
                    RDFVocabulary.SKOS.RELATED.ToEntity<OWLObjectProperty>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptC")))
            ]
        };
        List<OWLIssue> issues = await SKOSRelatedConceptAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.AreEqual(OWLEnums.OWLIssueSeverity.Error, issues[0].Severity);
        Assert.IsTrue(string.Equals(issues[0].RuleName, SKOSRelatedConceptAnalysisRule.rulename));
        Assert.IsTrue(string.Equals(issues[0].Description, SKOSRelatedConceptAnalysisRule.rulesugg1A));
        Assert.IsTrue(string.Equals(issues[0].Suggestion, "SKOS concepts 'ex:ConceptB' and 'ex:ConceptA' should be adjusted to not clash on associative VS hierarchical relations (skos:related VS skos:broader)"));
    }

    [TestMethod]
    public async Task ShouldAnalyzeRelatedConceptAndViolateRule1BThroughNarrower()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(RDFVocabulary.SKOS.CONCEPT_SCHEME.ToEntity<OWLClass>()),
                new OWLDeclaration(RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>()),
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME)),
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.SKOS.RELATED_MATCH)),
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.SKOS.NARROWER)),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptA"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptB"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptC")))
            ],
            AssertionAxioms = [
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT_SCHEME.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptC"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptC")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.RELATED_MATCH),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.NARROWER),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB"))), //clash
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.RELATED_MATCH),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptC")))
            ]
        };
        List<OWLIssue> issues = await SKOSRelatedConceptAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.AreEqual(OWLEnums.OWLIssueSeverity.Error, issues[0].Severity);
        Assert.IsTrue(string.Equals(issues[0].RuleName, SKOSRelatedConceptAnalysisRule.rulename));
        Assert.IsTrue(string.Equals(issues[0].Description, SKOSRelatedConceptAnalysisRule.rulesugg1B));
        Assert.IsTrue(string.Equals(issues[0].Suggestion, "SKOS concepts 'ex:ConceptB' and 'ex:ConceptA' should be adjusted to not clash on associative VS hierarchical relations (skos:relatedMatch VS skos:broader)"));
    }

    [TestMethod]
    public async Task ShouldAnalyzeRelatedConceptAndViolateRule2A()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(RDFVocabulary.SKOS.CONCEPT_SCHEME.ToEntity<OWLClass>()),
                new OWLDeclaration(RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>()),
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME)),
                new OWLDeclaration(RDFVocabulary.SKOS.RELATED.ToEntity<OWLObjectProperty>()),
                new OWLDeclaration(RDFVocabulary.SKOS.BROAD_MATCH.ToEntity<OWLObjectProperty>()),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptA"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptB"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptC")))
            ],
            AssertionAxioms = [
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT_SCHEME.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptC"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptC")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLObjectPropertyAssertion(
                    RDFVocabulary.SKOS.RELATED.ToEntity<OWLObjectProperty>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB"))),
                new OWLObjectPropertyAssertion(
                    RDFVocabulary.SKOS.BROAD_MATCH.ToEntity<OWLObjectProperty>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB"))), //clash
                new OWLObjectPropertyAssertion(
                    RDFVocabulary.SKOS.RELATED.ToEntity<OWLObjectProperty>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptC")))
            ]
        };
        List<OWLIssue> issues = await SKOSRelatedConceptAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.AreEqual(OWLEnums.OWLIssueSeverity.Error, issues[0].Severity);
        Assert.IsTrue(string.Equals(issues[0].RuleName, SKOSRelatedConceptAnalysisRule.rulename));
        Assert.IsTrue(string.Equals(issues[0].Description, SKOSRelatedConceptAnalysisRule.rulesugg2A));
        Assert.IsTrue(string.Equals(issues[0].Suggestion, "SKOS concepts 'ex:ConceptA' and 'ex:ConceptB' should be adjusted to not clash on associative VS mapping relations (skos:related VS skos:broadMatch)"));
    }

    [TestMethod]
    public async Task ShouldAnalyzeRelatedConceptAndViolateRule2B()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(RDFVocabulary.SKOS.CONCEPT_SCHEME.ToEntity<OWLClass>()),
                new OWLDeclaration(RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>()),
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME)),
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.SKOS.RELATED_MATCH)),
                new OWLDeclaration(RDFVocabulary.SKOS.BROAD_MATCH.ToEntity<OWLObjectProperty>()),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptA"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptB"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptC")))
            ],
            AssertionAxioms = [
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT_SCHEME.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptC"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptC")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.RELATED_MATCH),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB"))),
                new OWLObjectPropertyAssertion(
                    RDFVocabulary.SKOS.BROAD_MATCH.ToEntity<OWLObjectProperty>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB"))), //clash
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.RELATED_MATCH),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptC")))
            ]
        };
        List<OWLIssue> issues = await SKOSRelatedConceptAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.AreEqual(OWLEnums.OWLIssueSeverity.Error, issues[0].Severity);
        Assert.IsTrue(string.Equals(issues[0].RuleName, SKOSRelatedConceptAnalysisRule.rulename));
        Assert.IsTrue(string.Equals(issues[0].Description, SKOSRelatedConceptAnalysisRule.rulesugg2B));
        Assert.IsTrue(string.Equals(issues[0].Suggestion, "SKOS concepts 'ex:ConceptA' and 'ex:ConceptB' should be adjusted to not clash on associative VS mapping relations (skos:relatedMatch VS skos:broadMatch)"));
    }

    [TestMethod]
    public async Task ShouldAnalyzeRelatedConceptAndViolateRule2AThroughNarrowMatch()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(RDFVocabulary.SKOS.CONCEPT_SCHEME.ToEntity<OWLClass>()),
                new OWLDeclaration(RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>()),
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME)),
                new OWLDeclaration(RDFVocabulary.SKOS.RELATED.ToEntity<OWLObjectProperty>()),
                new OWLDeclaration(RDFVocabulary.SKOS.NARROW_MATCH.ToEntity<OWLObjectProperty>()),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptA"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptB"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptC")))
            ],
            AssertionAxioms = [
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT_SCHEME.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptC"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptC")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLObjectPropertyAssertion(
                    RDFVocabulary.SKOS.RELATED.ToEntity<OWLObjectProperty>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB"))),
                new OWLObjectPropertyAssertion(
                    RDFVocabulary.SKOS.NARROW_MATCH.ToEntity<OWLObjectProperty>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB"))), //clash
                new OWLObjectPropertyAssertion(
                    RDFVocabulary.SKOS.RELATED.ToEntity<OWLObjectProperty>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptC")))
            ]
        };
        List<OWLIssue> issues = await SKOSRelatedConceptAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.AreEqual(OWLEnums.OWLIssueSeverity.Error, issues[0].Severity);
        Assert.IsTrue(string.Equals(issues[0].RuleName, SKOSRelatedConceptAnalysisRule.rulename));
        Assert.IsTrue(string.Equals(issues[0].Description, SKOSRelatedConceptAnalysisRule.rulesugg2A));
        Assert.IsTrue(string.Equals(issues[0].Suggestion, "SKOS concepts 'ex:ConceptB' and 'ex:ConceptA' should be adjusted to not clash on associative VS mapping relations (skos:related VS skos:broadMatch)"));
    }

    [TestMethod]
    public async Task ShouldAnalyzeRelatedConceptAndViolateRule2BThroughNarrowMatch()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(RDFVocabulary.SKOS.CONCEPT_SCHEME.ToEntity<OWLClass>()),
                new OWLDeclaration(RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>()),
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME)),
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.SKOS.RELATED_MATCH)),
                new OWLDeclaration(RDFVocabulary.SKOS.NARROW_MATCH.ToEntity<OWLObjectProperty>()),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptA"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptB"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptC")))
            ],
            AssertionAxioms = [
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT_SCHEME.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptC"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptC")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.RELATED_MATCH),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB"))),
                new OWLObjectPropertyAssertion(
                    RDFVocabulary.SKOS.NARROW_MATCH.ToEntity<OWLObjectProperty>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB"))), //clash
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.RELATED_MATCH),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptC")))
            ]
        };
        List<OWLIssue> issues = await SKOSRelatedConceptAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.AreEqual(OWLEnums.OWLIssueSeverity.Error, issues[0].Severity);
        Assert.IsTrue(string.Equals(issues[0].RuleName, SKOSRelatedConceptAnalysisRule.rulename));
        Assert.IsTrue(string.Equals(issues[0].Description, SKOSRelatedConceptAnalysisRule.rulesugg2B));
        Assert.IsTrue(string.Equals(issues[0].Suggestion, "SKOS concepts 'ex:ConceptB' and 'ex:ConceptA' should be adjusted to not clash on associative VS mapping relations (skos:relatedMatch VS skos:broadMatch)"));
    }

    [TestMethod]
    public async Task ShouldAnalyzeRelatedConceptAndWarnOnRule3A()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(RDFVocabulary.SKOS.CONCEPT_SCHEME.ToEntity<OWLClass>()),
                new OWLDeclaration(RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>()),
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME)),
                new OWLDeclaration(RDFVocabulary.SKOS.RELATED.ToEntity<OWLObjectProperty>()),
                new OWLDeclaration(RDFVocabulary.SKOS.CLOSE_MATCH.ToEntity<OWLObjectProperty>()),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptA"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptB"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptC")))
            ],
            AssertionAxioms = [
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT_SCHEME.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptC"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptC")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLObjectPropertyAssertion(
                    RDFVocabulary.SKOS.RELATED.ToEntity<OWLObjectProperty>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB"))),
                new OWLObjectPropertyAssertion(
                    RDFVocabulary.SKOS.CLOSE_MATCH.ToEntity<OWLObjectProperty>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB"))), //clash
                new OWLObjectPropertyAssertion(
                    RDFVocabulary.SKOS.RELATED.ToEntity<OWLObjectProperty>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptC")))
            ]
        };
        List<OWLIssue> issues = await SKOSRelatedConceptAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.AreEqual(OWLEnums.OWLIssueSeverity.Warning, issues[0].Severity);
        Assert.IsTrue(string.Equals(issues[0].RuleName, SKOSRelatedConceptAnalysisRule.rulename));
        Assert.IsTrue(string.Equals(issues[0].Description, SKOSRelatedConceptAnalysisRule.rulesugg3A));
        Assert.IsTrue(string.Equals(issues[0].Suggestion, "SKOS concepts 'ex:ConceptA' and 'ex:ConceptB' should be adjusted to not clash on associative VS mapping relations (skos:related VS skos:closeMatch)"));
    }

    [TestMethod]
    public async Task ShouldAnalyzeRelatedConceptAndWarnOnRule3B()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(RDFVocabulary.SKOS.CONCEPT_SCHEME.ToEntity<OWLClass>()),
                new OWLDeclaration(RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>()),
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME)),
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.SKOS.RELATED_MATCH)),
                new OWLDeclaration(RDFVocabulary.SKOS.CLOSE_MATCH.ToEntity<OWLObjectProperty>()),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptA"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptB"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptC")))
            ],
            AssertionAxioms = [
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT_SCHEME.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptC"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptC")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.RELATED_MATCH),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB"))),
                new OWLObjectPropertyAssertion(
                    RDFVocabulary.SKOS.CLOSE_MATCH.ToEntity<OWLObjectProperty>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB"))), //clash
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.RELATED_MATCH),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptC")))
            ]
        };
        List<OWLIssue> issues = await SKOSRelatedConceptAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.AreEqual(OWLEnums.OWLIssueSeverity.Warning, issues[0].Severity);
        Assert.IsTrue(string.Equals(issues[0].RuleName, SKOSRelatedConceptAnalysisRule.rulename));
        Assert.IsTrue(string.Equals(issues[0].Description, SKOSRelatedConceptAnalysisRule.rulesugg3B));
        Assert.IsTrue(string.Equals(issues[0].Suggestion, "SKOS concepts 'ex:ConceptA' and 'ex:ConceptB' should be adjusted to not clash on associative VS mapping relations (skos:relatedMatch VS skos:closeMatch)"));
    }

    [TestMethod]
    public async Task ShouldAnalyzeRelatedConceptAndWarnOnRule4A()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(RDFVocabulary.SKOS.CONCEPT_SCHEME.ToEntity<OWLClass>()),
                new OWLDeclaration(RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>()),
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME)),
                new OWLDeclaration(RDFVocabulary.SKOS.RELATED.ToEntity<OWLObjectProperty>()),
                new OWLDeclaration(RDFVocabulary.SKOS.EXACT_MATCH.ToEntity<OWLObjectProperty>()),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptA"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptB"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptC")))
            ],
            AssertionAxioms = [
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT_SCHEME.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptC"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptC")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLObjectPropertyAssertion(
                    RDFVocabulary.SKOS.RELATED.ToEntity<OWLObjectProperty>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB"))),
                new OWLObjectPropertyAssertion(
                    RDFVocabulary.SKOS.EXACT_MATCH.ToEntity<OWLObjectProperty>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB"))), //clash
                new OWLObjectPropertyAssertion(
                    RDFVocabulary.SKOS.RELATED.ToEntity<OWLObjectProperty>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptC")))
            ]
        };
        List<OWLIssue> issues = await SKOSRelatedConceptAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.AreEqual(OWLEnums.OWLIssueSeverity.Warning, issues[0].Severity);
        Assert.IsTrue(string.Equals(issues[0].RuleName, SKOSRelatedConceptAnalysisRule.rulename));
        Assert.IsTrue(string.Equals(issues[0].Description, SKOSRelatedConceptAnalysisRule.rulesugg4A));
        Assert.IsTrue(string.Equals(issues[0].Suggestion, "SKOS concepts 'ex:ConceptA' and 'ex:ConceptB' should be adjusted to not clash on associative VS mapping relations (skos:related VS skos:exactMatch)"));
    }

    [TestMethod]
    public async Task ShouldAnalyzeRelatedConceptAndViolateRule4B()
    {
        OWLOntology ontology = new OWLOntology
        {
            DeclarationAxioms = [
                new OWLDeclaration(RDFVocabulary.SKOS.CONCEPT_SCHEME.ToEntity<OWLClass>()),
                new OWLDeclaration(RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>()),
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME)),
                new OWLDeclaration(new OWLObjectProperty(RDFVocabulary.SKOS.RELATED_MATCH)),
                new OWLDeclaration(RDFVocabulary.SKOS.EXACT_MATCH.ToEntity<OWLObjectProperty>()),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptA"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptB"))),
                new OWLDeclaration(new OWLNamedIndividual(new RDFResource("ex:ConceptC")))
            ],
            AssertionAxioms = [
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT_SCHEME.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB"))),
                new OWLClassAssertion(
                    RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptC"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptC")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptScheme"))),
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.RELATED_MATCH),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB"))),
                new OWLObjectPropertyAssertion(
                    RDFVocabulary.SKOS.EXACT_MATCH.ToEntity<OWLObjectProperty>(),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptB"))), //clash
                new OWLObjectPropertyAssertion(
                    new OWLObjectProperty(RDFVocabulary.SKOS.RELATED_MATCH),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptA")),
                    new OWLNamedIndividual(new RDFResource("ex:ConceptC")))
            ]
        };
        List<OWLIssue> issues = await SKOSRelatedConceptAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(issues);
        Assert.HasCount(1, issues);
        Assert.AreEqual(OWLEnums.OWLIssueSeverity.Error, issues[0].Severity);
        Assert.IsTrue(string.Equals(issues[0].RuleName, SKOSRelatedConceptAnalysisRule.rulename));
        Assert.IsTrue(string.Equals(issues[0].Description, SKOSRelatedConceptAnalysisRule.rulesugg4B));
        Assert.IsTrue(string.Equals(issues[0].Suggestion, "SKOS concepts 'ex:ConceptA' and 'ex:ConceptB' should be adjusted to not clash on associative VS mapping relations (skos:relatedMatch VS skos:exactMatch)"));
    }
    #endregion
}