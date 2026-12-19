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
using System.Linq;
using System.Threading.Tasks;

namespace OWLSharp.Extensions.Test.GEO;

[TestClass]
public class GEOValidatorTest
{
    [TestMethod]
    public void ShouldAddRule()
    {
        GEOValidator validator = new GEOValidator();

        Assert.IsNotNull(validator);
        Assert.IsNotNull(validator.Rules);
        Assert.IsEmpty(validator.Rules);

        validator.AddRule(GEOEnums.GEOValidatorRules.RCC8RelationAnalysis);
        Assert.HasCount(1, validator.Rules);
        Assert.HasCount(8, GEOValidator.Default.Rules);
    }

    [TestMethod]
    public async Task ShouldNotFindIssuesOnNullOntology()
        => Assert.IsEmpty(await GEOValidator.Default.ApplyToOntologyAsync(null));

    [TestMethod]
    public async Task ShouldNotFindIssuesOnEmptyOntology()
        => Assert.IsEmpty(await GEOValidator.Default.ApplyToOntologyAsync(new OWLOntology()));

    [TestMethod]
    public async Task ShouldNotFindIssuesOnConsistentFeaturesWithTBox()
    {
        //The T-BOX of GeoSPARQL makes the 2 default geometry properties equivalent: the one default geometry must still count once
        OWLOntology ontology = new OWLOntology();
        await ontology.InitializeGEOAsync();
        ontology.DeclareAreaFeature(new OWLNamedIndividual(new RDFResource("ex:District")), new GEOArea(new RDFResource("ex:DistrictGeom"), [(0, 0), (4, 0), (4, 4), (0, 4)]));
        ontology.DeclareAreaFeature(new OWLNamedIndividual(new RDFResource("ex:Vineyard")), new GEOArea(new RDFResource("ex:VineyardGeom"), [(1, 1), (2, 1), (2, 2), (1, 2)]));
        ontology.DeclarePointFeature(new OWLNamedIndividual(new RDFResource("ex:Vineyard")), new GEOPoint(new RDFResource("ex:VineyardCentroid"), (1.5, 1.5)), false);
        ontology.DeclareLineFeature(new OWLNamedIndividual(new RDFResource("ex:Road")), new GEOLine(new RDFResource("ex:RoadGeom"), [(-1, 3), (5, 3)]));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.SF_WITHIN),
            new OWLNamedIndividual(new RDFResource("ex:Vineyard")),
            new OWLNamedIndividual(new RDFResource("ex:District"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.RCC8NTPPI),
            new OWLNamedIndividual(new RDFResource("ex:District")),
            new OWLNamedIndividual(new RDFResource("ex:Vineyard"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.SF_CROSSES),
            new OWLNamedIndividual(new RDFResource("ex:Road")),
            new OWLNamedIndividual(new RDFResource("ex:District"))));

        Assert.IsEmpty(await GEOValidator.Default.ApplyToOntologyAsync(ontology));
    }

    [TestMethod]
    public async Task ShouldReportTheIssuesOfEveryRuleInOrder()
    {
        //One mistake per rule, each on its own features so that no rule sees the mistake of another
        OWLOntology ontology = new OWLOntology();
        ontology.DeclarePointFeature(new OWLNamedIndividual(new RDFResource("ex:Shop")), new GEOPoint(new RDFResource("ex:ShopGeom"), (9, 45)));
        ontology.DeclarePointFeature(new OWLNamedIndividual(new RDFResource("ex:Shop")), new GEOPoint(new RDFResource("ex:ShopOtherGeom"), (10, 46)));
        ontology.DeclarePointFeature(new OWLNamedIndividual(new RDFResource("ex:Cellar")), new GEOPoint(new RDFResource("ex:CellarGeom"), (11, 43)));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.SF_EQUALS),
            new OWLNamedIndividual(new RDFResource("ex:Shop")),
            new OWLNamedIndividual(new RDFResource("ex:Cellar"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.EH_MEET),
            new OWLNamedIndividual(new RDFResource("ex:A")),
            new OWLNamedIndividual(new RDFResource("ex:B"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.EH_OVERLAP),
            new OWLNamedIndividual(new RDFResource("ex:A")),
            new OWLNamedIndividual(new RDFResource("ex:B"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.RCC8DC),
            new OWLNamedIndividual(new RDFResource("ex:A")),
            new OWLNamedIndividual(new RDFResource("ex:B"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.RCC8EC),
            new OWLNamedIndividual(new RDFResource("ex:A")),
            new OWLNamedIndividual(new RDFResource("ex:B"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.SF_DISJOINT),
            new OWLNamedIndividual(new RDFResource("ex:A")),
            new OWLNamedIndividual(new RDFResource("ex:B"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.SF_TOUCHES),
            new OWLNamedIndividual(new RDFResource("ex:A")),
            new OWLNamedIndividual(new RDFResource("ex:B"))));
        ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
            new OWLDataProperty(RDFVocabulary.GEOSPARQL.AS_WKT),
            new OWLNamedIndividual(new RDFResource("ex:MovedGeom")),
            new OWLLiteral(new RDFTypedLiteral("POINT(1 1)", RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT))));
        ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
            new OWLDataProperty(RDFVocabulary.GEOSPARQL.AS_WKT),
            new OWLNamedIndividual(new RDFResource("ex:MovedGeom")),
            new OWLLiteral(new RDFTypedLiteral("POINT(2 2)", RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT))));
        ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
            new OWLDataProperty(RDFVocabulary.GEOSPARQL.AS_WKT),
            new OWLNamedIndividual(new RDFResource("ex:ProjectedGeom")),
            new OWLLiteral(new RDFTypedLiteral("SRID=3857;POINT(1 1)", RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT))));
        ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
            new OWLDataProperty(RDFVocabulary.GEOSPARQL.AS_WKT),
            new OWLNamedIndividual(new RDFResource("ex:BowtieGeom")),
            new OWLLiteral(new RDFTypedLiteral("POLYGON((0 0,1 1,1 0,0 1,0 0))", RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT))));

        List<OWLIssue> issues = await GEOValidator.Default.ApplyToOntologyAsync(ontology);

        CollectionAssert.AreEqual(GEOValidator.Default.Rules.Select(rule => rule.ToString()).ToList(), issues.Select(issue => issue.RuleName).ToList());
    }

    [TestMethod]
    public async Task ShouldReportOnceAnIssueOfRepeatedRuleAndAxiom()
    {
        //The same serialization declared twice and the rule enabled twice are still one geometry to convert
        OWLOntology ontology = new OWLOntology();
        ontology.AssertionAxioms.AddRange([
            new OWLDataPropertyAssertion(
                new OWLDataProperty(RDFVocabulary.GEOSPARQL.AS_WKT),
                new OWLNamedIndividual(new RDFResource("ex:ProjectedGeom")),
                new OWLLiteral(new RDFTypedLiteral("SRID=3857;POINT(1 1)", RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT))),
            new OWLDataPropertyAssertion(
                new OWLDataProperty(RDFVocabulary.GEOSPARQL.AS_WKT),
                new OWLNamedIndividual(new RDFResource("ex:ProjectedGeom")),
                new OWLLiteral(new RDFTypedLiteral("SRID=3857;POINT(1 1)", RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT)))
        ]);

        GEOValidator validator = new GEOValidator()
            .AddRule(GEOEnums.GEOValidatorRules.GeometrySerializationAnalysis)
            .AddRule(GEOEnums.GEOValidatorRules.GeometrySerializationAnalysis);

        Assert.HasCount(1, await validator.ApplyToOntologyAsync(ontology));
    }
}