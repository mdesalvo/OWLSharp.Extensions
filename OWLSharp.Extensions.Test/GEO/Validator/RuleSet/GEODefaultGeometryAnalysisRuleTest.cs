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
public class GEODefaultGeometryAnalysisRuleTest
{
    [TestMethod]
    public async Task ShouldFlagFeatureWithMoreDefaultGeometries()
    {
        //One default geometry is named as GeoSPARQL 1.0 does, the other as GeoSPARQL 1.1 does
        OWLOntology ontology = new OWLOntology();
        ontology.DeclarePointFeature(new OWLNamedIndividual(new RDFResource("ex:Shop")), new GEOPoint(new RDFResource("ex:GeomA"), (9, 45)));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.HAS_DEFAULT_GEOMETRY),
            new OWLNamedIndividual(new RDFResource("ex:Shop")),
            new OWLNamedIndividual(new RDFResource("ex:GeomB"))));

        List<OWLIssue> issues = await GEODefaultGeometryAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.HasCount(1, issues);
        Assert.AreEqual(OWLEnums.OWLIssueSeverity.Warning, issues[0].Severity);
        Assert.AreEqual(GEODefaultGeometryAnalysisRule.rulename, issues[0].RuleName);
        Assert.AreEqual(GEODefaultGeometryAnalysisRule.rulesugg, issues[0].Description);
        Assert.AreEqual("GEO feature 'ex:Shop' should keep one default geometry and name the others with geo:hasGeometry (it has 'ex:GeomB', 'ex:GeomA')", issues[0].Suggestion);
    }

    [TestMethod]
    public async Task ShouldNotFlagFeatureWithOneDefaultGeometry()
    {
        //The same default geometry named with both properties is one, the secondary geometry is none
        OWLOntology ontology = new OWLOntology();
        ontology.DeclarePointFeature(new OWLNamedIndividual(new RDFResource("ex:Shop")), new GEOPoint(new RDFResource("ex:GeomA"), (9, 45)));
        ontology.DeclarePointFeature(new OWLNamedIndividual(new RDFResource("ex:Shop")), new GEOPoint(new RDFResource("ex:GeomB"), (9, 46)), false);
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.HAS_DEFAULT_GEOMETRY),
            new OWLNamedIndividual(new RDFResource("ex:Shop")),
            new OWLNamedIndividual(new RDFResource("ex:GeomA"))));

        Assert.IsEmpty(await GEODefaultGeometryAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology)));
    }
}