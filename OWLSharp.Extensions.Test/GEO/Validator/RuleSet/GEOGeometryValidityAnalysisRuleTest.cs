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
public class GEOGeometryValidityAnalysisRuleTest
{
    [TestMethod]
    public async Task ShouldFlagSelfIntersectingAreaOnce()
    {
        //The WKT and the GML carry the same defect, which is one geometry to redraw
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
            new OWLDataProperty(RDFVocabulary.GEOSPARQL.AS_WKT),
            new OWLNamedIndividual(new RDFResource("ex:Geom")),
            new OWLLiteral(new RDFTypedLiteral("POLYGON((0 0,1 1,1 0,0 1,0 0))", RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT))));
        ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
            new OWLDataProperty(RDFVocabulary.GEOSPARQL.AS_GML),
            new OWLNamedIndividual(new RDFResource("ex:Geom")),
            new OWLLiteral(new RDFTypedLiteral("<gml:Polygon xmlns:gml=\"http://www.opengis.net/gml\"><gml:exterior><gml:LinearRing><gml:posList>0 0 1 1 1 0 0 1 0 0</gml:posList></gml:LinearRing></gml:exterior></gml:Polygon>", RDFModelEnums.RDFDatatypes.GEOSPARQL_GML))));

        List<OWLIssue> issues = await GEOGeometryValidityAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.HasCount(1, issues);
        Assert.AreEqual(OWLEnums.OWLIssueSeverity.Error, issues[0].Severity);
        Assert.AreEqual(GEOGeometryValidityAnalysisRule.rulename, issues[0].RuleName);
        Assert.AreEqual(GEOGeometryValidityAnalysisRule.rulesugg, issues[0].Description);
        Assert.StartsWith("GEO geometry 'ex:Geom' should be redrawn to be topologically valid: Self-intersection", issues[0].Suggestion);
    }

    [TestMethod]
    public async Task ShouldFlagInvalidGMLNextToValidWKT()
    {
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
            new OWLDataProperty(RDFVocabulary.GEOSPARQL.AS_WKT),
            new OWLNamedIndividual(new RDFResource("ex:Geom")),
            new OWLLiteral(new RDFTypedLiteral("POLYGON((0 0,1 0,1 1,0 1,0 0))", RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT))));
        ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
            new OWLDataProperty(RDFVocabulary.GEOSPARQL.AS_GML),
            new OWLNamedIndividual(new RDFResource("ex:Geom")),
            new OWLLiteral(new RDFTypedLiteral("<gml:Polygon xmlns:gml=\"http://www.opengis.net/gml\"><gml:exterior><gml:LinearRing><gml:posList>0 0 1 1 1 0 0 1 0 0</gml:posList></gml:LinearRing></gml:exterior></gml:Polygon>", RDFModelEnums.RDFDatatypes.GEOSPARQL_GML))));

        Assert.HasCount(1, await GEOGeometryValidityAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology)));
    }

    [TestMethod]
    public async Task ShouldFlagHoleOutsideShell()
    {
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
            new OWLDataProperty(RDFVocabulary.GEOSPARQL.AS_WKT),
            new OWLNamedIndividual(new RDFResource("ex:Geom")),
            new OWLLiteral(new RDFTypedLiteral("POLYGON((0 0,1 0,1 1,0 1,0 0),(5 5,6 5,6 6,5 6,5 5))", RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT))));

        Assert.HasCount(1, await GEOGeometryValidityAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology)));
    }

    [TestMethod]
    public async Task ShouldNotFlagValidOrUnreadableGeometries()
    {
        //The line crossing itself is a valid line, the unreadable literal belongs to another rule
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareLineFeature(new OWLNamedIndividual(new RDFResource("ex:Road")), new GEOLine(new RDFResource("ex:RoadGeom"), [(0, 0), (1, 1), (1, 0), (0, 1)]));
        ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
            new OWLDataProperty(RDFVocabulary.GEOSPARQL.AS_WKT),
            new OWLNamedIndividual(new RDFResource("ex:Geom")),
            new OWLLiteral(new RDFPlainLiteral("POLYGON((0 0,1 0")) { DatatypeIRI = RDFVocabulary.GEOSPARQL.WKT_LITERAL.ToString() }));

        Assert.IsEmpty(await GEOGeometryValidityAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology)));
    }
}