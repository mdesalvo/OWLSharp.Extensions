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
public class GEOGeometryRelationAnalysisRuleTest
{
    [TestMethod]
    public async Task ShouldFlagRelationContradictedByDefaultGeometries()
    {
        OWLOntology ontology = new OWLOntology();
        ontology.DeclarePointFeature(new OWLNamedIndividual(new RDFResource("ex:Shop")), new GEOPoint(new RDFResource("ex:ShopGeom"), (9, 9)));
        ontology.DeclareAreaFeature(new OWLNamedIndividual(new RDFResource("ex:District")), new GEOArea(new RDFResource("ex:DistrictGeom"), [(0, 0), (4, 0), (4, 4), (0, 4)]));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.SF_WITHIN),
            new OWLNamedIndividual(new RDFResource("ex:Shop")),
            new OWLNamedIndividual(new RDFResource("ex:District"))));

        List<OWLIssue> issues = await GEOGeometryRelationAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.HasCount(1, issues);
        Assert.AreEqual(OWLEnums.OWLIssueSeverity.Warning, issues[0].Severity);
        Assert.AreEqual(GEOGeometryRelationAnalysisRule.rulename, issues[0].RuleName);
        Assert.AreEqual("There should not be GeoSPARQL features having a spatial relation contradicted by their geometries (geo:sfWithin)", issues[0].Description);
        Assert.AreEqual("GEO features 'ex:Shop' and 'ex:District' should be adjusted to have their geometries agree with the spatial relation between them (geo:sfWithin)", issues[0].Suggestion);
    }

    //Each row draws 2 shapes and lists all the relations of GeoSPARQL that hold on them: every other relation is contradicted
    [TestMethod]
    [DataRow("POLYGON((0 0,4 0,4 4,0 4,0 0))", "POLYGON((0 0,4 0,4 4,0 4,0 0))", "sfEquals sfIntersects sfWithin sfContains ehEquals rcc8eq")]
    [DataRow("POLYGON((0 0,4 0,4 4,0 4,0 0))", "POLYGON((9 9,10 9,10 10,9 10,9 9))", "sfDisjoint ehDisjoint rcc8dc")]
    [DataRow("POLYGON((0 0,4 0,4 4,0 4,0 0))", "POLYGON((4 0,8 0,8 4,4 4,4 0))", "sfIntersects sfTouches ehMeet rcc8ec")]
    [DataRow("POLYGON((0 0,4 0,4 4,0 4,0 0))", "POLYGON((2 2,6 2,6 6,2 6,2 2))", "sfIntersects sfOverlaps ehOverlap rcc8po")]
    [DataRow("POLYGON((1 1,2 1,2 2,1 2,1 1))", "POLYGON((0 0,4 0,4 4,0 4,0 0))", "sfIntersects sfWithin ehInside rcc8ntpp")]
    [DataRow("POLYGON((0 0,4 0,4 4,0 4,0 0))", "POLYGON((1 1,2 1,2 2,1 2,1 1))", "sfIntersects sfContains ehContains rcc8ntppi")]
    [DataRow("POLYGON((0 0,4 4,0 4,0 0))", "POLYGON((0 0,4 0,4 4,0 4,0 0))", "sfIntersects sfWithin ehCoveredBy rcc8tpp")]
    [DataRow("POLYGON((0 0,4 0,4 4,0 4,0 0))", "POLYGON((0 0,4 4,0 4,0 0))", "sfIntersects sfContains ehCovers rcc8tppi")]
    [DataRow("POLYGON((0 0,9 0,9 9,0 9,0 0),(3 3,6 3,6 6,3 6,3 3))", "POLYGON((3 3,6 3,6 6,3 6,3 3))", "sfIntersects sfTouches ehMeet rcc8ec")] //a pond filling the hole of the land around it
    public async Task ShouldFlagOnlyContradictedRelationsBetweenAreas(string wkt, string otherWkt, string holdingRelations)
    {
        List<OWLIssue> issues = await GEOGeometryRelationAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(GetOntologyWithEveryRelation(wkt, otherWkt)));

        CollectionAssert.AreEquivalent(
            EveryRelation.Except(holdingRelations.Split(' ')).Select(relation => $"There should not be GeoSPARQL features having a spatial relation contradicted by their geometries (geo:{relation})").ToList(),
            issues.Select(issue => issue.Description).ToList());
    }

    //Points and lines have no RCC8 relation to contradict, so only the other 2 families are flagged
    [TestMethod]
    [DataRow("POINT(1 1)", "POINT(1 1)", "sfEquals sfIntersects sfWithin sfContains ehEquals")]
    [DataRow("POINT(1 1)", "POLYGON((0 0,4 0,4 4,0 4,0 0))", "sfIntersects sfWithin ehInside")]
    [DataRow("LINESTRING(-1 2,5 2)", "POLYGON((0 0,4 0,4 4,0 4,0 0))", "sfIntersects sfCrosses ehOverlap")]
    [DataRow("MULTIPOINT((1 1),(2 2))", "MULTIPOINT((2 2),(3 3))", "sfIntersects sfOverlaps ehOverlap")]
    public async Task ShouldFlagOnlyContradictedRelationsBetweenOtherShapes(string wkt, string otherWkt, string holdingRelations)
    {
        List<OWLIssue> issues = await GEOGeometryRelationAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(GetOntologyWithEveryRelation(wkt, otherWkt)));

        CollectionAssert.AreEquivalent(
            EveryRelation.Where(relation => !relation.StartsWith("rcc8")).Except(holdingRelations.Split(' ')).Select(relation => $"There should not be GeoSPARQL features having a spatial relation contradicted by their geometries (geo:{relation})").ToList(),
            issues.Select(issue => issue.Description).ToList());
    }

    [TestMethod]
    [DataRow("POINT EMPTY")] //lies nowhere
    [DataRow("POLYGON((0 0,1 1,1 0,0 1,0 0))")] //has no defined inside
    [DataRow("GEOMETRYCOLLECTION(POINT(50 50),LINESTRING(0 0,1 1))")] //mixes points and lines
    [DataRow("SRID=3857;POINT(50 50)")] //is not read
    public async Task ShouldNotFlagRelationsOfIncomparableShapes(string wkt)
        => Assert.IsEmpty(await GEOGeometryRelationAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(GetOntologyWithEveryRelation(wkt, "POLYGON((0 0,4 0,4 4,0 4,0 0))"))));

    [TestMethod]
    public async Task ShouldNotFlagRelationsWithoutDefaultGeometries()
    {
        //The cellar is drawn only by a secondary geometry, the plot is not drawn at all
        OWLOntology ontology = new OWLOntology();
        ontology.DeclarePointFeature(new OWLNamedIndividual(new RDFResource("ex:Cellar")), new GEOPoint(new RDFResource("ex:CellarCentroid"), (9, 9)), false);
        ontology.DeclareAreaFeature(new OWLNamedIndividual(new RDFResource("ex:District")), new GEOArea(new RDFResource("ex:DistrictGeom"), [(0, 0), (4, 0), (4, 4), (0, 4)]));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.SF_WITHIN),
            new OWLNamedIndividual(new RDFResource("ex:Cellar")),
            new OWLNamedIndividual(new RDFResource("ex:District"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.RCC8NTPP),
            new OWLNamedIndividual(new RDFResource("ex:Plot")),
            new OWLNamedIndividual(new RDFResource("ex:District"))));

        Assert.IsEmpty(await GEOGeometryRelationAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology)));
    }

    [TestMethod]
    public async Task ShouldFlagRelationContradictedByW3CPosition()
    {
        //The shop has only W3C coordinates: they place it inside the first district and outside the second
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(new OWLDataProperty(RDFVocabulary.GEO.LAT), new OWLNamedIndividual(new RDFResource("ex:Shop")), new OWLLiteral(new RDFPlainLiteral("2"))));
        ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(new OWLDataProperty(RDFVocabulary.GEO.LONG), new OWLNamedIndividual(new RDFResource("ex:Shop")), new OWLLiteral(new RDFPlainLiteral("3"))));
        ontology.DeclareAreaFeature(new OWLNamedIndividual(new RDFResource("ex:DistrictA")), new GEOArea(new RDFResource("ex:GeomA"), [(0, 0), (4, 0), (4, 4), (0, 4)]));
        ontology.DeclareAreaFeature(new OWLNamedIndividual(new RDFResource("ex:DistrictB")), new GEOArea(new RDFResource("ex:GeomB"), [(8, 0), (9, 0), (9, 4), (8, 4)]));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.SF_WITHIN),
            new OWLNamedIndividual(new RDFResource("ex:Shop")),
            new OWLNamedIndividual(new RDFResource("ex:DistrictA"))));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
            new OWLObjectProperty(RDFVocabulary.GEOSPARQL.SF_WITHIN),
            new OWLNamedIndividual(new RDFResource("ex:Shop")),
            new OWLNamedIndividual(new RDFResource("ex:DistrictB"))));

        List<OWLIssue> issues = await GEOGeometryRelationAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.HasCount(1, issues);
        Assert.Contains("'ex:Shop' and 'ex:DistrictB'", issues[0].Suggestion);
    }

    #region Utilities
    private static readonly string[] EveryRelation = [
        "sfEquals", "sfDisjoint", "sfIntersects", "sfTouches", "sfCrosses", "sfWithin", "sfContains", "sfOverlaps",
        "ehEquals", "ehDisjoint", "ehMeet", "ehOverlap", "ehCovers", "ehCoveredBy", "ehInside", "ehContains",
        "rcc8eq", "rcc8dc", "rcc8ec", "rcc8po", "rcc8tppi", "rcc8tpp", "rcc8ntpp", "rcc8ntppi" ];

    //Draws the features ex:A and ex:B with the given shapes and relates them with all the 24 relations of GeoSPARQL
    private static OWLOntology GetOntologyWithEveryRelation(string wkt, string otherWkt)
    {
        OWLOntology ontology = new OWLOntology();
        ontology.AssertionAxioms.AddRange([
            new OWLObjectPropertyAssertion(
                new OWLObjectProperty(RDFVocabulary.GEOSPARQL.HAS_DEFAULT_GEOMETRY),
                new OWLNamedIndividual(new RDFResource("ex:A")),
                new OWLNamedIndividual(new RDFResource("ex:GeomA"))),
            new OWLObjectPropertyAssertion(
                new OWLObjectProperty(RDFVocabulary.GEOSPARQL.HAS_DEFAULT_GEOMETRY),
                new OWLNamedIndividual(new RDFResource("ex:B")),
                new OWLNamedIndividual(new RDFResource("ex:GeomB"))),
            new OWLDataPropertyAssertion(
                new OWLDataProperty(RDFVocabulary.GEOSPARQL.AS_WKT),
                new OWLNamedIndividual(new RDFResource("ex:GeomA")),
                new OWLLiteral(new RDFTypedLiteral(wkt, RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT))),
            new OWLDataPropertyAssertion(
                new OWLDataProperty(RDFVocabulary.GEOSPARQL.AS_WKT),
                new OWLNamedIndividual(new RDFResource("ex:GeomB")),
                new OWLLiteral(new RDFTypedLiteral(otherWkt, RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT))),
            .. EveryRelation.Select(relation => new OWLObjectPropertyAssertion(
                new OWLObjectProperty(new RDFResource($"{RDFVocabulary.GEOSPARQL.BASE_URI}{relation}")),
                new OWLNamedIndividual(new RDFResource("ex:A")),
                new OWLNamedIndividual(new RDFResource("ex:B"))))
        ]);
        return ontology;
    }
    #endregion
}