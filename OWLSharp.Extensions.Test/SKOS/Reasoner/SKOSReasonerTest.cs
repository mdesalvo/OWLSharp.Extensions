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
using OWLSharp.Extensions.SKOS;
using OWLSharp.Ontology;
using OWLSharp.Reasoner;
using RDFSharp.Model;

namespace OWLSharp.Extensions.Test.SKOS;

[TestClass]
public class SKOSReasonerTest
{
    [TestMethod]
    public void ShouldAddRule()
    {
        SKOSReasoner reasoner = new SKOSReasoner();
        Assert.IsEmpty(reasoner.Rules);

        reasoner.AddRule(SKOSEnums.SKOSReasonerRules.PreferredLabelEntailment);
        Assert.HasCount(1, reasoner.Rules);
        Assert.HasCount(3, SKOSReasoner.Default.Rules);
    }

    [TestMethod]
    public async Task ShouldNotEntailAnythingOnNullOntology()
        => Assert.IsEmpty(await SKOSReasoner.Default.ApplyToOntologyAsync(null));

    [TestMethod]
    public async Task ShouldEntailPlainLabelsOfEveryKind()
    {
        //The entailment of the SKOS Reference, example 83, with a second alternative label of the same text
        OWLOntology ontology = new OWLOntology();
        OWLNamedIndividual love = new OWLNamedIndividual(new RDFResource("ex:Love"));
        ontology.DeclareLabel(new OWLNamedIndividual(new RDFResource("ex:A")), new OWLLiteral(new RDFPlainLiteral("love", "en")));
        ontology.DeclareLabel(new OWLNamedIndividual(new RDFResource("ex:B")), new OWLLiteral(new RDFPlainLiteral("adoration", "en")));
        ontology.DeclareLabel(new OWLNamedIndividual(new RDFResource("ex:B2")), new OWLLiteral(new RDFPlainLiteral("adoration", "en")));
        ontology.DeclareLabel(new OWLNamedIndividual(new RDFResource("ex:C")), new OWLLiteral(new RDFPlainLiteral("luv", "en")));
        ontology.DeclarePreferredLabel(love, new OWLNamedIndividual(new RDFResource("ex:A")));
        ontology.DeclareAlternativeLabel(love, new OWLNamedIndividual(new RDFResource("ex:B")));
        ontology.DeclareAlternativeLabel(love, new OWLNamedIndividual(new RDFResource("ex:B2")));
        ontology.DeclareHiddenLabel(love, new OWLNamedIndividual(new RDFResource("ex:C")));

        List<OWLInference> inferences = await SKOSReasoner.Default.ApplyToOntologyAsync(ontology);

        CollectionAssert.AreEquivalent(new[] { "love", "adoration", "luv" }, inferences.Select(inference => ((OWLAnnotationAssertion)inference.Axiom).ValueLiteral.Value).ToArray());

        //The ontology keeps the plain labels, so there is nothing left to entail
        Assert.HasCount(3, ontology.GetAnnotationAxiomsOfType<OWLAnnotationAssertion>());
        Assert.IsEmpty(await SKOSReasoner.Default.ApplyToOntologyAsync(ontology));
    }
}