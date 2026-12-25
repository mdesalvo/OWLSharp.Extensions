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
using OWLSharp.Reasoner;
using RDFSharp.Model;

namespace OWLSharp.Extensions.Test.SKOS;

[TestClass]
public class SKOSAlternativeLabelEntailmentRuleTest
{
    [TestMethod]
    public async Task ShouldEntailPlainLabel()
    {
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareLabel(new OWLNamedIndividual(new RDFResource("ex:Label")), new OWLLiteral(new RDFPlainLiteral("love", "en")));
        ontology.DeclareAlternativeLabel(new OWLNamedIndividual(new RDFResource("ex:Concept")), new OWLNamedIndividual(new RDFResource("ex:Label")));

        List<OWLInference> inferences = await SKOSAlternativeLabelEntailmentRule.ExecuteRuleAsync(ontology);

        Assert.HasCount(1, inferences);
        Assert.AreEqual(nameof(SKOSAlternativeLabelEntailmentRule), inferences[0].RuleName);
        OWLAnnotationAssertion plainLabel = (OWLAnnotationAssertion)inferences[0].Axiom;
        Assert.IsTrue(plainLabel.AnnotationProperty.GetIRI().Equals(RDFVocabulary.SKOS.ALT_LABEL));
        Assert.AreEqual("ex:Concept", plainLabel.SubjectIRI);
        Assert.IsTrue(plainLabel.ValueLiteral.GetLiteral().Equals(new RDFPlainLiteral("love", "en")));
    }

    [TestMethod]
    public async Task ShouldNotEntailPlainLabelAlreadyThere()
    {
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareLabel(new OWLNamedIndividual(new RDFResource("ex:Label")), new OWLLiteral(new RDFPlainLiteral("love", "en")));
        ontology.DeclareAlternativeLabel(new OWLNamedIndividual(new RDFResource("ex:Concept")), new OWLNamedIndividual(new RDFResource("ex:Label")));
        ontology.DeclareAnnotationAxiom(new OWLAnnotationAssertion(new OWLAnnotationProperty(RDFVocabulary.SKOS.ALT_LABEL), new RDFResource("ex:Concept"), new OWLLiteral(new RDFPlainLiteral("love", "en"))));

        Assert.IsEmpty(await SKOSAlternativeLabelEntailmentRule.ExecuteRuleAsync(ontology));
    }

    [TestMethod]
    [DataRow("love", "fr")] //another language
    [DataRow("amour", "en")] //another text
    public async Task ShouldEntailPlainLabelBesideDifferentOne(string text, string language)
    {
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareLabel(new OWLNamedIndividual(new RDFResource("ex:Label")), new OWLLiteral(new RDFPlainLiteral("love", "en")));
        ontology.DeclareAlternativeLabel(new OWLNamedIndividual(new RDFResource("ex:Concept")), new OWLNamedIndividual(new RDFResource("ex:Label")));
        ontology.DeclareAnnotationAxiom(new OWLAnnotationAssertion(new OWLAnnotationProperty(RDFVocabulary.SKOS.ALT_LABEL), new RDFResource("ex:Concept"), new OWLLiteral(new RDFPlainLiteral(text, language))));

        Assert.HasCount(1, await SKOSAlternativeLabelEntailmentRule.ExecuteRuleAsync(ontology));
    }
}