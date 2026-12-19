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
public class GEOGeometryMismatchAnalysisRuleTest
{
    [TestMethod]
    public async Task ShouldFlagGMLInAnotherPlaceThanWKT()
    {
        //The GML has its axes swapped, the most common way to move a geometry without noticing
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
            new OWLDataProperty(RDFVocabulary.GEOSPARQL.AS_WKT),
            new OWLNamedIndividual(new RDFResource("ex:Geom")),
            new OWLLiteral(new RDFTypedLiteral("POINT(9 45)", RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT))));
        ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
            new OWLDataProperty(RDFVocabulary.GEOSPARQL.AS_GML),
            new OWLNamedIndividual(new RDFResource("ex:Geom")),
            new OWLLiteral(new RDFTypedLiteral("<gml:Point xmlns:gml=\"http://www.opengis.net/gml\"><gml:pos>45 9</gml:pos></gml:Point>", RDFModelEnums.RDFDatatypes.GEOSPARQL_GML))));

        List<OWLIssue> issues = await GEOGeometryMismatchAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.HasCount(1, issues);
        Assert.AreEqual(OWLEnums.OWLIssueSeverity.Error, issues[0].Severity);
        Assert.AreEqual(GEOGeometryMismatchAnalysisRule.rulename, issues[0].RuleName);
        Assert.AreEqual(GEOGeometryMismatchAnalysisRule.rulesugg, issues[0].Description);
        Assert.AreEqual("GEO geometry 'ex:Geom' should have all its serializations describe the same shape, longitude first", issues[0].Suggestion);
    }

    [TestMethod]
    [DataRow("POLYGON((0 0,1 0,1 1,0 1,0 0))", "LINESTRING(0 0,1 0,1 1,0 1,0 0)")] //an area and its border
    [DataRow("POLYGON((0 0,9 0,9 9,0 9,0 0))", "POLYGON((0 0,9 0,9 9,0 9,0 0),(4 4,5 4,5 5,4 5,4 4))")] //an area with and without a hole
    [DataRow("POINT(1 1)", "POINT EMPTY")]
    [DataRow("POINT(1 1)", "POINT(1.00001 1)")]
    public async Task ShouldFlagDifferentShapes(string wkt, string otherWkt)
    {
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
            new OWLDataProperty(RDFVocabulary.GEOSPARQL.AS_WKT),
            new OWLNamedIndividual(new RDFResource("ex:Geom")),
            new OWLLiteral(new RDFTypedLiteral(wkt, RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT))));
        ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
            new OWLDataProperty(RDFVocabulary.GEOSPARQL.AS_WKT),
            new OWLNamedIndividual(new RDFResource("ex:Geom")),
            new OWLLiteral(new RDFTypedLiteral(otherWkt, RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT))));

        Assert.HasCount(1, await GEOGeometryMismatchAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology)));
    }

    [TestMethod]
    [DataRow("POLYGON((0 0,1 0,1 1,0 1,0 0))", "POLYGON((1 1,1 0,0 0,0 1,1 1))")] //another starting vertex and winding
    [DataRow("LINESTRING(0 0,2 0)", "LINESTRING(0 0,1 0,2 0)")] //one more vertex on the way
    [DataRow("POINT(9.1234567 45)", "POINT(9.123457 45)")] //fewer decimals
    [DataRow("POINT EMPTY", "POINT EMPTY")]
    public async Task ShouldNotFlagSameShapeWrittenDifferently(string wkt, string otherWkt)
    {
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
            new OWLDataProperty(RDFVocabulary.GEOSPARQL.AS_WKT),
            new OWLNamedIndividual(new RDFResource("ex:Geom")),
            new OWLLiteral(new RDFTypedLiteral(wkt, RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT))));
        ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
            new OWLDataProperty(RDFVocabulary.GEOSPARQL.AS_WKT),
            new OWLNamedIndividual(new RDFResource("ex:Geom")),
            new OWLLiteral(new RDFTypedLiteral(otherWkt, RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT))));

        Assert.IsEmpty(await GEOGeometryMismatchAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology)));
    }

    [TestMethod]
    public async Task ShouldNotFlagDeclaredFeatureNorUnreadableSerialization()
    {
        //The declarers write the same coordinates in WKT and GML; an unreadable literal describes no shape to disagree with
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareAreaFeature(new OWLNamedIndividual(new RDFResource("ex:Vineyard")), new GEOArea(new RDFResource("ex:Geom"), [(11.1234567, 43.7), (11.2, 43.7), (11.2, 43.8)]));
        ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
            new OWLDataProperty(RDFVocabulary.GEOSPARQL.AS_WKT),
            new OWLNamedIndividual(new RDFResource("ex:Geom")),
            new OWLLiteral(new RDFPlainLiteral("POINT(1 1")) { DatatypeIRI = RDFVocabulary.GEOSPARQL.WKT_LITERAL.ToString() }));

        Assert.IsEmpty(await GEOGeometryMismatchAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology)));
    }
}