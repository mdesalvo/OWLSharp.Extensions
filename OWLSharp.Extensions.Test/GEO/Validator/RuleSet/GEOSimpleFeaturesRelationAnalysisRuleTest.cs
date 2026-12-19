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

using Microsoft.VisualStudio.TestTools.UnitTesting;
using OWLSharp.Extensions.GEO;
using OWLSharp.Ontology;
using OWLSharp.Validator;
using RDFSharp.Model;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace OWLSharp.Extensions.Test.GEO;

[TestClass]
public class GEOSimpleFeaturesRelationAnalysisRuleTest
{
    [TestMethod]
    public async Task ShouldFlagClashingRelations()
    {
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.SF_DISJOINT),
            new OWLNamedIndividual(new RDFResource("ex:A")),
            new OWLNamedIndividual(new RDFResource("ex:B"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.SF_TOUCHES),
            new OWLNamedIndividual(new RDFResource("ex:A")),
            new OWLNamedIndividual(new RDFResource("ex:B"))));

        List<OWLIssue> issues = await GEOSimpleFeaturesRelationAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.HasCount(1, issues);
        Assert.AreEqual(OWLEnums.OWLIssueSeverity.Error, issues[0].Severity);
        Assert.AreEqual(GEOSimpleFeaturesRelationAnalysisRule.rulename, issues[0].RuleName);
        Assert.AreEqual(GEOSimpleFeaturesRelationAnalysisRule.rulesugg, issues[0].Description);
        Assert.AreEqual("GEO features 'ex:A' and 'ex:B' should be adjusted to not clash on spatial relations (geo:sfDisjoint VS geo:sfTouches)", issues[0].Suggestion);
    }

    [TestMethod]
    [DataRow("sfDisjoint", "sfIntersects")]
    [DataRow("sfDisjoint", "sfEquals")]
    [DataRow("sfDisjoint", "sfTouches")]
    [DataRow("sfDisjoint", "sfCrosses")]
    [DataRow("sfDisjoint", "sfWithin")]
    [DataRow("sfDisjoint", "sfContains")]
    [DataRow("sfDisjoint", "sfOverlaps")]
    [DataRow("sfTouches", "sfEquals")]
    [DataRow("sfTouches", "sfWithin")]
    [DataRow("sfTouches", "sfContains")]
    [DataRow("sfTouches", "sfCrosses")]
    [DataRow("sfTouches", "sfOverlaps")]
    [DataRow("sfCrosses", "sfEquals")]
    [DataRow("sfCrosses", "sfWithin")]
    [DataRow("sfCrosses", "sfContains")]
    [DataRow("sfCrosses", "sfOverlaps")]
    [DataRow("sfOverlaps", "sfEquals")]
    [DataRow("sfOverlaps", "sfWithin")]
    [DataRow("sfOverlaps", "sfContains")]
    public async Task ShouldFlagExclusiveRelations(string relation, string otherRelation)
    {
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(new RDFResource($"{RDFVocabulary.GEOSPARQL.BASE_URI}{relation}")),
            new OWLNamedIndividual(new RDFResource("ex:A")),
            new OWLNamedIndividual(new RDFResource("ex:B"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(new RDFResource($"{RDFVocabulary.GEOSPARQL.BASE_URI}{otherRelation}")),
            new OWLNamedIndividual(new RDFResource("ex:A")),
            new OWLNamedIndividual(new RDFResource("ex:B"))));

        Assert.HasCount(1, await GEOSimpleFeaturesRelationAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology)));
    }

    [TestMethod]
    [DataRow("sfIntersects", "sfEquals")]
    [DataRow("sfIntersects", "sfTouches")]
    [DataRow("sfIntersects", "sfCrosses")]
    [DataRow("sfIntersects", "sfWithin")]
    [DataRow("sfIntersects", "sfContains")]
    [DataRow("sfIntersects", "sfOverlaps")]
    [DataRow("sfEquals", "sfWithin")]
    [DataRow("sfEquals", "sfContains")]
    [DataRow("sfWithin", "sfContains")]
    public async Task ShouldNotFlagCompatibleRelations(string relation, string otherRelation)
    {
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(new RDFResource($"{RDFVocabulary.GEOSPARQL.BASE_URI}{relation}")),
            new OWLNamedIndividual(new RDFResource("ex:A")),
            new OWLNamedIndividual(new RDFResource("ex:B"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(new RDFResource($"{RDFVocabulary.GEOSPARQL.BASE_URI}{otherRelation}")),
            new OWLNamedIndividual(new RDFResource("ex:A")),
            new OWLNamedIndividual(new RDFResource("ex:B"))));

        Assert.IsEmpty(await GEOSimpleFeaturesRelationAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology)));
    }

    [TestMethod]
    public async Task ShouldFlagClashAssertedFromTheOtherFeature()
    {
        //A feature that contains another cannot be overlapped by it
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.SF_CONTAINS),
            new OWLNamedIndividual(new RDFResource("ex:A")),
            new OWLNamedIndividual(new RDFResource("ex:B"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.SF_OVERLAPS),
            new OWLNamedIndividual(new RDFResource("ex:B")),
            new OWLNamedIndividual(new RDFResource("ex:A"))));

        Assert.HasCount(1, await GEOSimpleFeaturesRelationAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology)));
    }
}