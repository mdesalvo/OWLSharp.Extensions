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
using OWLSharp.Extensions.TIME;
using OWLSharp.Ontology;
using OWLSharp.Reasoner;
using RDFSharp.Model;

namespace OWLSharp.Extensions.Test.TIME;

[TestClass]
public class THORSEraBoundaryBeforeEntailmentRuleTest : TIMETestOntology
{
    #region Tests
    [TestMethod]
    public async Task ShouldExecuteEraBoundaryBeforeEntailment()
    {
        OWLOntology ontology = new OWLOntology(TestOntology);
        ontology.DeclareAssertionAxiom(new OWLClassAssertion(
            new OWLClass(RDFVocabulary.TIME.THORS.ERA),
            new OWLNamedIndividual(new RDFResource("ex:Cretaceous"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.TIME.THORS.NEXT_ERA),
            new OWLNamedIndividual(new RDFResource("ex:JurassicCretaceousBoundary")),
            new OWLNamedIndividual(new RDFResource("ex:Cretaceous"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.TIME.THORS.PREVIOUS_ERA),
            new OWLNamedIndividual(new RDFResource("ex:CretaceousPaleogeneBoundary")),
            new OWLNamedIndividual(new RDFResource("ex:Cretaceous"))));
        List<OWLInference> inferences = await THORSEraBoundaryBeforeEntailmentRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(inferences);
        Assert.HasCount(1, inferences);
        Assert.IsTrue(((OWLObjectPropertyAssertion)inferences[0].Axiom).ObjectPropertyExpression.GetIRI().Equals(RDFVocabulary.TIME.BEFORE));
        Assert.IsTrue(((OWLObjectPropertyAssertion)inferences[0].Axiom).SourceIndividualExpression.GetIRI().Equals(new RDFResource("ex:JurassicCretaceousBoundary")));
        Assert.IsTrue(((OWLObjectPropertyAssertion)inferences[0].Axiom).TargetIndividualExpression.GetIRI().Equals(new RDFResource("ex:CretaceousPaleogeneBoundary")));
    }

    [TestMethod]
    public async Task ShouldExecuteEraBoundaryBeforeEntailmentViaReasoner()
    {
        OWLOntology ontology = new OWLOntology(TestOntology);
        ontology.DeclareAssertionAxiom(new OWLClassAssertion(
            new OWLClass(RDFVocabulary.TIME.THORS.ERA),
            new OWLNamedIndividual(new RDFResource("ex:Cretaceous"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.TIME.THORS.NEXT_ERA),
            new OWLNamedIndividual(new RDFResource("ex:JurassicCretaceousBoundary")),
            new OWLNamedIndividual(new RDFResource("ex:Cretaceous"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.TIME.THORS.PREVIOUS_ERA),
            new OWLNamedIndividual(new RDFResource("ex:CretaceousPaleogeneBoundary")),
            new OWLNamedIndividual(new RDFResource("ex:Cretaceous"))));

        THORSReasoner reasoner = new THORSReasoner().AddRule(TIMEEnums.THORSReasonerRules.EraBoundaryBeforeEntailment);
        List<OWLInference> inferences = await reasoner.ApplyToOntologyAsync(ontology);

        Assert.IsNotNull(inferences);
        Assert.HasCount(1, inferences);
    }

    [TestMethod]
    public async Task ShouldNotExecuteEraBoundaryBeforeEntailmentOnUntypedEra()
    {
        //The individual between the two boundaries is not declared a thors:Era: a range never types it
        OWLOntology ontology = new OWLOntology(TestOntology);
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.TIME.THORS.NEXT_ERA),
            new OWLNamedIndividual(new RDFResource("ex:JurassicCretaceousBoundary")),
            new OWLNamedIndividual(new RDFResource("ex:Cretaceous"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.TIME.THORS.PREVIOUS_ERA),
            new OWLNamedIndividual(new RDFResource("ex:CretaceousPaleogeneBoundary")),
            new OWLNamedIndividual(new RDFResource("ex:Cretaceous"))));
        List<OWLInference> inferences = await THORSEraBoundaryBeforeEntailmentRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(inferences);
        Assert.IsEmpty(inferences);
    }

    [TestMethod]
    public async Task ShouldNotEntailAlreadyAssertedEraBoundaryOrder()
    {
        //The ontology already orders the two boundaries of the era: there is no news to give
        OWLOntology ontology = new OWLOntology(TestOntology);
        ontology.DeclareAssertionAxiom(new OWLClassAssertion(
            new OWLClass(RDFVocabulary.TIME.THORS.ERA),
            new OWLNamedIndividual(new RDFResource("ex:Cretaceous"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.TIME.THORS.NEXT_ERA),
            new OWLNamedIndividual(new RDFResource("ex:JurassicCretaceousBoundary")),
            new OWLNamedIndividual(new RDFResource("ex:Cretaceous"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.TIME.THORS.PREVIOUS_ERA),
            new OWLNamedIndividual(new RDFResource("ex:CretaceousPaleogeneBoundary")),
            new OWLNamedIndividual(new RDFResource("ex:Cretaceous"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.TIME.BEFORE),
            new OWLNamedIndividual(new RDFResource("ex:JurassicCretaceousBoundary")),
            new OWLNamedIndividual(new RDFResource("ex:CretaceousPaleogeneBoundary"))));
        List<OWLInference> inferences = await THORSEraBoundaryBeforeEntailmentRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.IsNotNull(inferences);
        Assert.IsEmpty(inferences);
    }
    #endregion
}