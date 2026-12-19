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
public class GEOEgenhoferRelationAnalysisRuleTest
{
    [TestMethod]
    public async Task ShouldFlagClashingRelations()
    {
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.EH_DISJOINT),
            new OWLNamedIndividual(new RDFResource("ex:A")),
            new OWLNamedIndividual(new RDFResource("ex:B"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.EH_MEET),
            new OWLNamedIndividual(new RDFResource("ex:A")),
            new OWLNamedIndividual(new RDFResource("ex:B"))));

        List<OWLIssue> issues = await GEOEgenhoferRelationAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.HasCount(1, issues);
        Assert.AreEqual(OWLEnums.OWLIssueSeverity.Error, issues[0].Severity);
        Assert.AreEqual(GEOEgenhoferRelationAnalysisRule.rulename, issues[0].RuleName);
        Assert.AreEqual(GEOEgenhoferRelationAnalysisRule.rulesugg, issues[0].Description);
        Assert.AreEqual("GEO features 'ex:A' and 'ex:B' should be adjusted to not clash on spatial relations (geo:ehDisjoint VS geo:ehMeet)", issues[0].Suggestion);
    }

    [TestMethod]
    public async Task ShouldFlagCoversWithContains()
    {
        //To cover asks for a contact of the borders, to contain denies it
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.EH_COVERS),
            new OWLNamedIndividual(new RDFResource("ex:A")),
            new OWLNamedIndividual(new RDFResource("ex:B"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.EH_INSIDE),
            new OWLNamedIndividual(new RDFResource("ex:B")),
            new OWLNamedIndividual(new RDFResource("ex:A"))));

        Assert.HasCount(1, await GEOEgenhoferRelationAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology)));
    }

    [TestMethod]
    public async Task ShouldNotFlagInverseAndSymmetricRelations()
    {
        //Each pair is read from both its features
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.EH_COVERS),
            new OWLNamedIndividual(new RDFResource("ex:A")),
            new OWLNamedIndividual(new RDFResource("ex:B"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.EH_COVERED_BY),
            new OWLNamedIndividual(new RDFResource("ex:B")),
            new OWLNamedIndividual(new RDFResource("ex:A"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.EH_CONTAINS),
            new OWLNamedIndividual(new RDFResource("ex:B")),
            new OWLNamedIndividual(new RDFResource("ex:C"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.EH_INSIDE),
            new OWLNamedIndividual(new RDFResource("ex:C")),
            new OWLNamedIndividual(new RDFResource("ex:B"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.EH_MEET),
            new OWLNamedIndividual(new RDFResource("ex:C")),
            new OWLNamedIndividual(new RDFResource("ex:D"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.EH_MEET),
            new OWLNamedIndividual(new RDFResource("ex:D")),
            new OWLNamedIndividual(new RDFResource("ex:C"))));

        Assert.IsEmpty(await GEOEgenhoferRelationAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology)));
    }
}