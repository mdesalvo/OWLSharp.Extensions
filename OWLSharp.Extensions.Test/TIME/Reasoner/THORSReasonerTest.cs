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
using OWLSharp.Extensions.TIME;
using OWLSharp.Ontology;
using OWLSharp.Reasoner;
using RDFSharp.Model;

namespace OWLSharp.Extensions.Test.TIME;

[TestClass]
public class THORSReasonerTest : TIMETestOntology
{
    [TestMethod]
    public void ShouldAddRule()
    {
        THORSReasoner reasoner = new THORSReasoner();

        Assert.IsNotNull(reasoner);
        Assert.IsNotNull(reasoner.Rules);
        Assert.IsEmpty(reasoner.Rules);

        reasoner.AddRule(TIMEEnums.THORSReasonerRules.EraBoundaryBeforeEntailment);
        Assert.HasCount(1, reasoner.Rules);
    }

    [TestMethod]
    public async Task ShouldNotEntailAnythingOnNullOntology()
        => Assert.IsEmpty(await THORSReasoner.Default.ApplyToOntologyAsync(null));

    [TestMethod]
    public async Task ShouldOrderBoundariesOfOrdinalReferenceSystem()
    {
        //The Cretaceous of a timescale declared through the library: the Jurassic-Cretaceous boundary comes before the K-Pg one
        TIMEOrdinalReferenceSystem timescale = new TIMEOrdinalReferenceSystem(new RDFResource("ex:Timescale"));
        timescale.DeclareEra(new RDFResource("ex:Cretaceous"),
            new TIMEInstant(new RDFResource("ex:JurassicCretaceousBoundary")),
            new TIMEInstant(new RDFResource("ex:CretaceousPaleogeneBoundary")));

        List<OWLInference> inferences = await THORSReasoner.Default.ApplyToOntologyAsync(timescale.Ontology);

        Assert.HasCount(1, inferences);
        Assert.IsTrue(((OWLObjectPropertyAssertion)inferences[0].Axiom).SourceIndividualExpression.GetIRI().Equals(new RDFResource("ex:JurassicCretaceousBoundary")));
        Assert.IsTrue(((OWLObjectPropertyAssertion)inferences[0].Axiom).TargetIndividualExpression.GetIRI().Equals(new RDFResource("ex:CretaceousPaleogeneBoundary")));
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task ShouldMergeInferencesWithOrWithoutIteration(bool enableIterativeReasoning)
    {
        TIMEOrdinalReferenceSystem timescale = new TIMEOrdinalReferenceSystem(new RDFResource("ex:Timescale"));
        timescale.DeclareEra(new RDFResource("ex:Cretaceous"),
            new TIMEInstant(new RDFResource("ex:JurassicCretaceousBoundary")),
            new TIMEInstant(new RDFResource("ex:CretaceousPaleogeneBoundary")));

        List<OWLInference> inferences = await THORSReasoner.Default.ApplyToOntologyAsync(timescale.Ontology, new OWLReasonerOptions { EnableIterativeReasoning = enableIterativeReasoning });

        Assert.HasCount(1, inferences);
        Assert.IsTrue(timescale.Ontology.AssertionAxioms.Contains((OWLAssertionAxiom)inferences[0].Axiom));
    }
}