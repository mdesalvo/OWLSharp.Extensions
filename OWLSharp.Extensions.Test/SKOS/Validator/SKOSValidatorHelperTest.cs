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
public class SKOSValidatorHelperTest
{
    #region Tests
    [TestMethod]
    public async Task ShouldFindClashOfSymmetricRelationAssertedFromOtherConcept()
    {
        OWLOntology ontology = BuildConceptsOntology(["A", "B"],
            Link(RDFVocabulary.SKOS.BROADER, "A", "B"),
            Link(RDFVocabulary.SKOS.RELATED, "B", "A"));
        List<OWLIssue> issues = await SKOSRelatedConceptAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.HasCount(1, issues);
        Assert.AreEqual(SKOSRelatedConceptAnalysisRule.rulesugg1A, issues[0].Description);
    }

    [TestMethod]
    public async Task ShouldFindClashAlongBroaderTransitiveChain()
    {
        OWLOntology ontology = BuildConceptsOntology(["A", "B", "C"],
            Link(RDFVocabulary.SKOS.BROADER_TRANSITIVE, "A", "B"),
            Link(RDFVocabulary.SKOS.BROADER_TRANSITIVE, "B", "C"),
            Link(RDFVocabulary.SKOS.RELATED, "A", "C"));
        List<OWLIssue> issues = await SKOSBroaderConceptAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.HasCount(1, issues);
        Assert.AreEqual(SKOSBroaderConceptAnalysisRule.rulesugg2B, issues[0].Description);
        Assert.AreEqual("SKOS concepts 'ex:A' and 'ex:C' should be adjusted to not clash on hierarchical/associative relations (skos:broaderTransitive VS skos:related)", issues[0].Suggestion);
    }

    [TestMethod]
    public async Task ShouldNotFindClashAlongPlainBroaderChain()
    {
        //A chain of skos:broader links becomes skos:broaderTransitive only through the reasoner
        OWLOntology ontology = BuildConceptsOntology(["A", "B", "C"],
            Link(RDFVocabulary.SKOS.BROADER, "A", "B"),
            Link(RDFVocabulary.SKOS.BROADER, "B", "C"),
            Link(RDFVocabulary.SKOS.RELATED, "A", "C"));
        List<OWLIssue> issues = await SKOSBroaderConceptAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.IsEmpty(issues);
    }

    [TestMethod]
    public async Task ShouldFindEveryPairOfLongBroaderTransitiveCycleOnce()
    {
        OWLOntology ontology = BuildConceptsOntology(["A", "B", "C"],
            Link(RDFVocabulary.SKOS.BROADER_TRANSITIVE, "A", "B"),
            Link(RDFVocabulary.SKOS.BROADER_TRANSITIVE, "B", "C"),
            Link(RDFVocabulary.SKOS.BROADER_TRANSITIVE, "C", "A"));
        List<OWLIssue> issues = await SKOSHierarchyCycleAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.HasCount(3, issues);
        Assert.IsTrue(issues.TrueForAll(issue => string.Equals(issue.Description, SKOSHierarchyCycleAnalysisRule.rulesugg1B)));
        Assert.IsTrue(issues.TrueForAll(issue => issue.Severity == OWLEnums.OWLIssueSeverity.Warning));
    }

    [TestMethod]
    public async Task ShouldFindCycleOfHierarchicalMappings()
    {
        OWLOntology ontology = BuildConceptsOntology(["A", "B"],
            Link(RDFVocabulary.SKOS.BROAD_MATCH, "A", "B"),
            Link(RDFVocabulary.SKOS.NARROW_MATCH, "A", "B"));
        List<OWLIssue> issues = await SKOSHierarchyCycleAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.HasCount(1, issues);
        Assert.AreEqual(SKOSHierarchyCycleAnalysisRule.rulesugg2, issues[0].Description);
    }

    [TestMethod]
    public async Task ShouldFindClashOfExactMatchAssertedFromOtherConcept()
    {
        OWLOntology ontology = BuildConceptsOntology(["A", "B"],
            Link(RDFVocabulary.SKOS.EXACT_MATCH, "A", "B"),
            Link(RDFVocabulary.SKOS.BROAD_MATCH, "B", "A"));
        List<OWLIssue> issues = await SKOSCloseOrExactMatchConceptAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.HasCount(1, issues);
        Assert.AreEqual(SKOSCloseOrExactMatchConceptAnalysisRule.rulesugg3, issues[0].Description);
        Assert.AreEqual(OWLEnums.OWLIssueSeverity.Error, issues[0].Severity);
    }

    [TestMethod]
    public async Task ShouldFindClashAlongExactMatchChain()
    {
        OWLOntology ontology = BuildConceptsOntology(["A", "B", "C"],
            Link(RDFVocabulary.SKOS.EXACT_MATCH, "A", "B"),
            Link(RDFVocabulary.SKOS.EXACT_MATCH, "B", "C"),
            Link(RDFVocabulary.SKOS.BROAD_MATCH, "A", "C"));
        List<OWLIssue> issues = await SKOSCloseOrExactMatchConceptAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.HasCount(1, issues);
        Assert.AreEqual("SKOS concepts 'ex:A' and 'ex:C' should be adjusted to not clash on mapping relations (skos:exactMatch VS skos:broadMatch)", issues[0].Suggestion);
    }

    [TestMethod]
    public async Task ShouldFindClashFromBothBroaderAndNarrowerRules()
    {
        //The client choosing either rule gets the clash, whichever way its links are asserted
        OWLOntology ontology = BuildConceptsOntology(["A", "B"],
            Link(RDFVocabulary.SKOS.BROADER, "A", "B"),
            Link(RDFVocabulary.SKOS.RELATED, "A", "B"));
        List<OWLIssue> broaderIssues = await SKOSBroaderConceptAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));
        List<OWLIssue> narrowerIssues = await SKOSNarrowerConceptAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.HasCount(1, broaderIssues);
        Assert.AreEqual(SKOSBroaderConceptAnalysisRule.rulesugg2A, broaderIssues[0].Description);
        Assert.HasCount(1, narrowerIssues);
        Assert.AreEqual(SKOSNarrowerConceptAnalysisRule.rulesugg2A, narrowerIssues[0].Description);
        Assert.AreEqual("SKOS concepts 'ex:B' and 'ex:A' should be adjusted to not clash on hierarchical/associative relations (skos:narrower VS skos:related)", narrowerIssues[0].Suggestion);
    }

    [TestMethod]
    public async Task ShouldNotFindClashOnIndividualNotTypedAsConcept()
    {
        //ex:B is the object of skos:broader, whose range would make it a concept: the validator wants it typed
        OWLOntology ontology = BuildConceptsOntology(["A"],
            Link(RDFVocabulary.SKOS.BROADER, "A", "B"),
            Link(RDFVocabulary.SKOS.RELATED, "B", "A"));
        List<OWLIssue> issues = await SKOSRelatedConceptAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.IsEmpty(issues);
    }
    #endregion

    #region Utilities
    //Builds an ontology typing the given individuals as skos:Concept and asserting the given SKOS links between them
    private static OWLOntology BuildConceptsOntology(string[] concepts, params OWLObjectPropertyAssertion[] links)
    {
        OWLOntology ontology = new OWLOntology();
        foreach (string concept in concepts)
            ontology.DeclareAssertionAxiom(new OWLClassAssertion(RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(), new OWLNamedIndividual(new RDFResource($"ex:{concept}"))));
        foreach (OWLObjectPropertyAssertion link in links)
            ontology.DeclareAssertionAxiom(link);
        return ontology;
    }

    //Links the first individual to the second with the given SKOS relation
    private static OWLObjectPropertyAssertion Link(RDFResource relation, string fromConcept, string toConcept)
        => new OWLObjectPropertyAssertion(new OWLObjectProperty(relation), new OWLNamedIndividual(new RDFResource($"ex:{fromConcept}")), new OWLNamedIndividual(new RDFResource($"ex:{toConcept}")));
    #endregion
}