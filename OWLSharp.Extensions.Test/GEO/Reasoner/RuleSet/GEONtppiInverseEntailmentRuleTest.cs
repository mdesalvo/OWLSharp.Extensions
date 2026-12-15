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
using OWLSharp.Extensions.GEO;
using OWLSharp.Ontology;
using OWLSharp.Reasoner;
using RDFSharp.Model;

namespace OWLSharp.Extensions.Test.GEO;

[TestClass]
public class GEONtppiInverseEntailmentRuleTest
{
    #region Tests
    [TestMethod]
    public async Task ShouldExecuteNtppiInverseEntailment()
    {
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.RCC8NTPPI),
            new OWLNamedIndividual(new RDFResource("ex:Feature1")),
            new OWLNamedIndividual(new RDFResource("ex:Feature2"))));
        List<OWLInference> inferences = await GEONtppiInverseEntailmentRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(inferences);
        Assert.HasCount(1, inferences);
        Assert.IsTrue(((OWLObjectPropertyAssertion)inferences[0].Axiom).ObjectPropertyExpression.GetIRI().Equals(RDFVocabulary.GEOSPARQL.RCC8NTPP));
        Assert.IsTrue(((OWLObjectPropertyAssertion)inferences[0].Axiom).SourceIndividualExpression.GetIRI().Equals(new RDFResource("ex:Feature2")));
        Assert.IsTrue(((OWLObjectPropertyAssertion)inferences[0].Axiom).TargetIndividualExpression.GetIRI().Equals(new RDFResource("ex:Feature1")));
    }

    [TestMethod]
    public async Task ShouldExecuteNtppiInverseEntailmentViaReasoner()
    {
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.RCC8NTPPI),
            new OWLNamedIndividual(new RDFResource("ex:Feature1")),
            new OWLNamedIndividual(new RDFResource("ex:Feature2"))));

        GEOReasoner reasoner = new GEOReasoner().AddRule(GEOEnums.GEOReasonerRules.NtppiInverseEntailment);
        List<OWLInference> inferences = await reasoner.ApplyToOntologyAsync(ontology);

        Assert.IsNotNull(inferences);
        Assert.HasCount(1, inferences);
    }
    #endregion
}