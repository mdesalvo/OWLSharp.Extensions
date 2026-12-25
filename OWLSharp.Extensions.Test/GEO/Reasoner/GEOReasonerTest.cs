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
using System.Linq;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OWLSharp.Extensions.GEO;
using OWLSharp.Ontology;
using OWLSharp.Reasoner;
using RDFSharp.Model;

namespace OWLSharp.Extensions.Test.GEO;

[TestClass]
public class GEOReasonerTest
{
    [TestMethod]
    public void ShouldAddRule()
    {
        GEOReasoner reasoner = new GEOReasoner();

        Assert.IsNotNull(reasoner);
        Assert.IsNotNull(reasoner.Rules);
        Assert.IsEmpty(reasoner.Rules);

        reasoner.AddRule(GEOEnums.GEOReasonerRules.NtppNtppEntailment);
        Assert.HasCount(1, reasoner.Rules);
        Assert.HasCount(35, GEOReasoner.Default.Rules);
    }

    [TestMethod]
    public async Task ShouldNotEntailAnythingOnNullOntology()
        => Assert.IsEmpty(await GEOReasoner.Default.ApplyToOntologyAsync(null));

    [TestMethod]
    public async Task ShouldNotRelateFeaturesThroughADisjunctiveComposition()
    {
        //A tangential proper part of a tangential proper part may touch the border of the outer region or not: tpp∘tpp is tpp or ntpp
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.RCC8TPP),
            new OWLNamedIndividual(new RDFResource("ex:Vineyard")),
            new OWLNamedIndividual(new RDFResource("ex:Estate"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.RCC8TPP),
            new OWLNamedIndividual(new RDFResource("ex:Estate")),
            new OWLNamedIndividual(new RDFResource("ex:District"))));

        List<OWLInference> inferences = await GEOReasoner.Default.ApplyToOntologyAsync(ontology);

        //Only the two inverses are entailed: nothing relates the vineyard with the district
        Assert.HasCount(2, inferences);
        Assert.IsTrue(inferences.All(inf => ((OWLObjectPropertyAssertion)inf.Axiom).ObjectPropertyExpression.GetIRI().Equals(RDFVocabulary.GEOSPARQL.RCC8TPPI)));
    }

    [TestMethod]
    public async Task ShouldRelateFeaturesThroughChainedCompositions()
    {
        //A vineyard inside a district which lies along the border of a region, a shop disconnected from that region
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.RCC8NTPP),
            new OWLNamedIndividual(new RDFResource("ex:Vineyard")),
            new OWLNamedIndividual(new RDFResource("ex:District"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.RCC8TPP),
            new OWLNamedIndividual(new RDFResource("ex:District")),
            new OWLNamedIndividual(new RDFResource("ex:Region"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.RCC8DC),
            new OWLNamedIndividual(new RDFResource("ex:Shop")),
            new OWLNamedIndividual(new RDFResource("ex:Region"))));

        List<OWLInference> inferences = await GEOReasoner.Default.ApplyToOntologyAsync(ontology);

        //The vineyard is inside the region (ntpp∘tpp) and, once the region contains it, the shop is disconnected from it (dc∘ntppi)
        Assert.IsTrue(inferences.Any(inf => inf.Axiom is OWLObjectPropertyAssertion asn
            && asn.ObjectPropertyExpression.GetIRI().Equals(RDFVocabulary.GEOSPARQL.RCC8NTPP)
            && asn.SourceIndividualExpression.GetIRI().Equals(new RDFResource("ex:Vineyard"))
            && asn.TargetIndividualExpression.GetIRI().Equals(new RDFResource("ex:Region"))));
        Assert.IsTrue(inferences.Any(inf => inf.Axiom is OWLObjectPropertyAssertion asn
            && asn.ObjectPropertyExpression.GetIRI().Equals(RDFVocabulary.GEOSPARQL.RCC8DC)
            && asn.SourceIndividualExpression.GetIRI().Equals(new RDFResource("ex:Shop"))
            && asn.TargetIndividualExpression.GetIRI().Equals(new RDFResource("ex:Vineyard"))));
        Assert.IsTrue(inferences.Any(inf => inf.Axiom is OWLObjectPropertyAssertion asn
            && asn.ObjectPropertyExpression.GetIRI().Equals(RDFVocabulary.GEOSPARQL.RCC8DC)
            && asn.SourceIndividualExpression.GetIRI().Equals(new RDFResource("ex:Vineyard"))
            && asn.TargetIndividualExpression.GetIRI().Equals(new RDFResource("ex:Shop"))));
    }

    [TestMethod]
    [DataRow(false, 2)] //R1 inside R3, R2 inside R4
    [DataRow(true, 3)] //R1 inside R4 too, which only the second round finds
    public async Task ShouldMergeInferencesWithOrWithoutIteration(bool enableIterativeReasoning, int expectedInferences)
    {
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.RCC8NTPP),
            new OWLNamedIndividual(new RDFResource("ex:Region1")),
            new OWLNamedIndividual(new RDFResource("ex:Region2"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.RCC8NTPP),
            new OWLNamedIndividual(new RDFResource("ex:Region2")),
            new OWLNamedIndividual(new RDFResource("ex:Region3"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.RCC8NTPP),
            new OWLNamedIndividual(new RDFResource("ex:Region3")),
            new OWLNamedIndividual(new RDFResource("ex:Region4"))));

        GEOReasoner reasoner = new GEOReasoner().AddRule(GEOEnums.GEOReasonerRules.NtppNtppEntailment);
        List<OWLInference> inferences = await reasoner.ApplyToOntologyAsync(ontology, new OWLReasonerOptions { EnableIterativeReasoning = enableIterativeReasoning });

        Assert.HasCount(expectedInferences, inferences);
        Assert.HasCount(3 + expectedInferences, ontology.AssertionAxioms);
        Assert.IsTrue(inferences.All(inference => ontology.AssertionAxioms.Contains((OWLAssertionAxiom)inference.Axiom)));
    }
}