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
public class GEOGeometrySerializationAnalysisRuleTest
{
    [TestMethod]
    [DataRow("SRID=3857;POINT(1 1)")]
    [DataRow("<http://www.opengis.net/def/crs/EPSG/0/3857> POINT(1 1)")]
    public async Task ShouldFlagWKTInOtherReferenceSystem(string wktLiteral)
    {
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
            new OWLDataProperty(RDFVocabulary.GEOSPARQL.AS_WKT),
            new OWLNamedIndividual(new RDFResource("ex:Geom")),
            new OWLLiteral(new RDFTypedLiteral(wktLiteral, RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT))));

        List<OWLIssue> issues = await GEOGeometrySerializationAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.HasCount(1, issues);
        Assert.AreEqual(OWLEnums.OWLIssueSeverity.Warning, issues[0].Severity);
        Assert.AreEqual(GEOGeometrySerializationAnalysisRule.rulename, issues[0].RuleName);
        Assert.AreEqual(GEOGeometrySerializationAnalysisRule.rulesuggCRS, issues[0].Description);
        Assert.AreEqual($"GEO geometry 'ex:Geom' should have its geo:asWKT serialization converted to WGS84, longitude first: '{wktLiteral}'", issues[0].Suggestion);
    }

    [TestMethod]
    public async Task ShouldFlagGMLInOtherReferenceSystemNextToReadableWKT()
    {
        //The spatial queries read the WKT, yet the GML would mislead the tools that read it
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
            new OWLDataProperty(RDFVocabulary.GEOSPARQL.AS_WKT),
            new OWLNamedIndividual(new RDFResource("ex:Geom")),
            new OWLLiteral(new RDFTypedLiteral("POINT(1 1)", RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT))));
        ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
            new OWLDataProperty(RDFVocabulary.GEOSPARQL.AS_GML),
            new OWLNamedIndividual(new RDFResource("ex:Geom")),
            new OWLLiteral(new RDFTypedLiteral("<gml:Point xmlns:gml=\"http://www.opengis.net/gml\" srsName=\"EPSG:3857\"><gml:pos>1 1</gml:pos></gml:Point>", RDFModelEnums.RDFDatatypes.GEOSPARQL_GML))));

        List<OWLIssue> issues = await GEOGeometrySerializationAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.HasCount(1, issues);
        Assert.AreEqual(GEOGeometrySerializationAnalysisRule.rulesuggCRS, issues[0].Description);
        Assert.Contains("geo:asGML", issues[0].Suggestion);
    }

    [TestMethod]
    [DataRow("POINT(1 1")]
    [DataRow("somewhere in the valley")]
    [DataRow("POLYGON((0 0,1 0,1 1,0 1))")]
    public async Task ShouldFlagUnreadableWKT(string wkt)
    {
        //RDFSharp refuses to build such a literal, while a file read by OWLSharp brings it in as it is written
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
            new OWLDataProperty(RDFVocabulary.GEOSPARQL.AS_WKT),
            new OWLNamedIndividual(new RDFResource("ex:Geom")),
            new OWLLiteral(new RDFPlainLiteral(wkt)) { DatatypeIRI = RDFVocabulary.GEOSPARQL.WKT_LITERAL.ToString() }));

        List<OWLIssue> issues = await GEOGeometrySerializationAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.HasCount(1, issues);
        Assert.AreEqual(OWLEnums.OWLIssueSeverity.Warning, issues[0].Severity);
        Assert.AreEqual(GEOGeometrySerializationAnalysisRule.rulename, issues[0].RuleName);
        Assert.AreEqual(GEOGeometrySerializationAnalysisRule.rulesuggUnreadable, issues[0].Description);
        Assert.AreEqual($"GEO geometry 'ex:Geom' should have its geo:asWKT serialization rewritten, since it cannot be read: '{wkt}'", issues[0].Suggestion);
    }

    [TestMethod]
    public async Task ShouldFlagSerializationWithoutGeographicDatatype()
    {
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
            new OWLDataProperty(RDFVocabulary.GEOSPARQL.AS_WKT),
            new OWLNamedIndividual(new RDFResource("ex:Geom")),
            new OWLLiteral(new RDFPlainLiteral("POINT(1 1)"))));

        List<OWLIssue> issues = await GEOGeometrySerializationAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.HasCount(1, issues);
        Assert.AreEqual(GEOGeometrySerializationAnalysisRule.rulesuggUnreadable, issues[0].Description);
    }

    [TestMethod]
    [DataRow("43", null)]
    [DataRow(null, "11")]
    [DataRow("north", "11")]
    [DataRow("111", "43")]
    public async Task ShouldFlagUnreadableW3CPosition(string latitude, string longitude)
    {
        //An annotated coordinate is checked as an asserted one
        OWLOntology ontology = new OWLOntology();
        if (latitude != null)
            ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(new OWLDataProperty(RDFVocabulary.GEO.LAT), new OWLNamedIndividual(new RDFResource("ex:Shop")), new OWLLiteral(new RDFPlainLiteral(latitude))));
        if (longitude != null)
            ontology.DeclareAnnotationAxiom(new OWLAnnotationAssertion(new OWLAnnotationProperty(RDFVocabulary.GEO.LONG), new RDFResource("ex:Shop"), new OWLLiteral(new RDFPlainLiteral(longitude))));

        List<OWLIssue> issues = await GEOGeometrySerializationAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.HasCount(1, issues);
        Assert.AreEqual(OWLEnums.OWLIssueSeverity.Warning, issues[0].Severity);
        Assert.AreEqual(GEOGeometrySerializationAnalysisRule.rulename, issues[0].RuleName);
        Assert.AreEqual(GEOGeometrySerializationAnalysisRule.rulesuggPosition, issues[0].Description);
        Assert.AreEqual("GEO feature 'ex:Shop' should have its W3C coordinates rewritten as one latitude and one longitude in decimal degrees", issues[0].Suggestion);
    }

    [TestMethod]
    public async Task ShouldNotFlagReadableW3CPosition()
    {
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(new OWLDataProperty(RDFVocabulary.GEO.LAT), new OWLNamedIndividual(new RDFResource("ex:Shop")), new OWLLiteral(new RDFPlainLiteral("43"))));
        ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(new OWLDataProperty(RDFVocabulary.GEO.LONG), new OWLNamedIndividual(new RDFResource("ex:Shop")), new OWLLiteral(new RDFPlainLiteral("11"))));

        Assert.IsEmpty(await GEOGeometrySerializationAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology)));
    }

    [TestMethod]
    [DataRow("SRID=4326;POINT(1 1)")]
    [DataRow("<http://www.opengis.net/def/crs/OGC/1.3/CRS84> POINT(1 1)")]
    [DataRow("<http://www.opengis.net/def/crs/EPSG/0/4326> POINT(1 1)")]
    public async Task ShouldNotFlagWGS84Serializations(string wktLiteral)
    {
        OWLOntology ontology = new OWLOntology();
        ontology.DeclarePointFeature(new OWLNamedIndividual(new RDFResource("ex:Shop")), new GEOPoint(new RDFResource("ex:ShopGeom"), (9, 45)));
        ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
            new OWLDataProperty(RDFVocabulary.GEOSPARQL.AS_WKT),
            new OWLNamedIndividual(new RDFResource("ex:Geom")),
            new OWLLiteral(new RDFTypedLiteral(wktLiteral, RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT))));

        Assert.IsEmpty(await GEOGeometrySerializationAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology)));
    }
}