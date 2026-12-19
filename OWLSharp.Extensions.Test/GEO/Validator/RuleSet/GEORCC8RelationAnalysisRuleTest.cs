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
public class GEORCC8RelationAnalysisRuleTest
{
    [TestMethod]
    public async Task ShouldFlagClashingRelations()
    {
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.RCC8DC),
            new OWLNamedIndividual(new RDFResource("ex:A")),
            new OWLNamedIndividual(new RDFResource("ex:B"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.RCC8EC),
            new OWLNamedIndividual(new RDFResource("ex:A")),
            new OWLNamedIndividual(new RDFResource("ex:B"))));

        List<OWLIssue> issues = await GEORCC8RelationAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.HasCount(1, issues);
        Assert.AreEqual(OWLEnums.OWLIssueSeverity.Error, issues[0].Severity);
        Assert.AreEqual(GEORCC8RelationAnalysisRule.rulename, issues[0].RuleName);
        Assert.AreEqual(GEORCC8RelationAnalysisRule.rulesugg, issues[0].Description);
        Assert.AreEqual("GEO features 'ex:A' and 'ex:B' should be adjusted to not clash on spatial relations (geo:rcc8dc VS geo:rcc8ec)", issues[0].Suggestion);
    }

    [TestMethod]
    public async Task ShouldFlagRelationAssertedFromBothRegions()
    {
        //Neither region can be a proper part of the other: read from the first one, the second assertion is an rcc8ntppi
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.RCC8NTPP),
            new OWLNamedIndividual(new RDFResource("ex:A")),
            new OWLNamedIndividual(new RDFResource("ex:B"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.RCC8NTPP),
            new OWLNamedIndividual(new RDFResource("ex:B")),
            new OWLNamedIndividual(new RDFResource("ex:A"))));

        Assert.HasCount(1, await GEORCC8RelationAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology)));
    }

    [TestMethod]
    public async Task ShouldFlagEveryCoupleOfClashingRelations()
    {
        //3 relations on one pair make 3 couples, the one asserted from the other region included
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.RCC8EQ),
            new OWLNamedIndividual(new RDFResource("ex:A")),
            new OWLNamedIndividual(new RDFResource("ex:B"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.RCC8PO),
            new OWLNamedIndividual(new RDFResource("ex:A")),
            new OWLNamedIndividual(new RDFResource("ex:B"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.RCC8TPPI),
            new OWLNamedIndividual(new RDFResource("ex:B")),
            new OWLNamedIndividual(new RDFResource("ex:A"))));

        Assert.HasCount(3, await GEORCC8RelationAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology)));
    }

    [TestMethod]
    public async Task ShouldNotFlagInverseAndSymmetricRelations()
    {
        //Each pair is read from both its regions, as the reasoner leaves it, while the last region is related to itself
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.RCC8TPP),
            new OWLNamedIndividual(new RDFResource("ex:A")),
            new OWLNamedIndividual(new RDFResource("ex:B"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.RCC8TPPI),
            new OWLNamedIndividual(new RDFResource("ex:B")),
            new OWLNamedIndividual(new RDFResource("ex:A"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.RCC8EC),
            new OWLNamedIndividual(new RDFResource("ex:B")),
            new OWLNamedIndividual(new RDFResource("ex:C"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.RCC8EC),
            new OWLNamedIndividual(new RDFResource("ex:C")),
            new OWLNamedIndividual(new RDFResource("ex:B"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.RCC8EQ),
            new OWLNamedIndividual(new RDFResource("ex:C")),
            new OWLNamedIndividual(new RDFResource("ex:C"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.RCC8DC),
            new OWLNamedIndividual(new RDFResource("ex:C")),
            new OWLNamedIndividual(new RDFResource("ex:C"))));

        Assert.IsEmpty(await GEORCC8RelationAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology)));
    }
}