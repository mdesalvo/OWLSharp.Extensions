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

using NetTopologySuite.Geometries;
using OWLSharp.Ontology;
using OWLSharp.Validator;
using RDFSharp.Model;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace OWLSharp.Extensions.GEO
{
    /// <summary>
    /// Flags the features related by a spatial relation that their geometries contradict.
    /// </summary>
    internal static class GEOGeometryRelationAnalysisRule
    {
        //The name the issues of this rule are reported under
        internal static readonly string rulename = nameof(GEOEnums.GEOValidatorRules.GeometryRelationAnalysis);

        //The agreement between relations and shapes the issues of this rule refer to
        internal const string rulesugg = "There should not be GeoSPARQL features having a spatial relation contradicted by their geometries ({0})";

        //What each relation means on 2 shapes of any kind. The Egenhofer equality, disjointness and meeting are the Simple Features ones:
        //the pattern of geo:ehEquals asks for borders in common, which 2 equal points do not have
        private static readonly Dictionary<RDFResource, GEOEnums.GeoSpatialRelation> ShapeRelations = new Dictionary<RDFResource, GEOEnums.GeoSpatialRelation>
        {
            { RDFVocabulary.GEOSPARQL.SF_EQUALS, GEOEnums.GeoSpatialRelation.Equals },
            { RDFVocabulary.GEOSPARQL.SF_DISJOINT, GEOEnums.GeoSpatialRelation.Disjoint },
            { RDFVocabulary.GEOSPARQL.SF_INTERSECTS, GEOEnums.GeoSpatialRelation.Intersects },
            { RDFVocabulary.GEOSPARQL.SF_TOUCHES, GEOEnums.GeoSpatialRelation.Touches },
            { RDFVocabulary.GEOSPARQL.SF_CROSSES, GEOEnums.GeoSpatialRelation.Crosses },
            { RDFVocabulary.GEOSPARQL.SF_WITHIN, GEOEnums.GeoSpatialRelation.Within },
            { RDFVocabulary.GEOSPARQL.SF_CONTAINS, GEOEnums.GeoSpatialRelation.Contains },
            { RDFVocabulary.GEOSPARQL.SF_OVERLAPS, GEOEnums.GeoSpatialRelation.Overlaps },
            { RDFVocabulary.GEOSPARQL.EH_EQUALS, GEOEnums.GeoSpatialRelation.Equals },
            { RDFVocabulary.GEOSPARQL.EH_DISJOINT, GEOEnums.GeoSpatialRelation.Disjoint },
            { RDFVocabulary.GEOSPARQL.EH_MEET, GEOEnums.GeoSpatialRelation.Touches },
            { RDFVocabulary.GEOSPARQL.EH_OVERLAP, GEOEnums.GeoSpatialRelation.EgenhoferOverlap },
            { RDFVocabulary.GEOSPARQL.EH_COVERS, GEOEnums.GeoSpatialRelation.EgenhoferCovers },
            { RDFVocabulary.GEOSPARQL.EH_COVERED_BY, GEOEnums.GeoSpatialRelation.EgenhoferCoveredBy },
            { RDFVocabulary.GEOSPARQL.EH_INSIDE, GEOEnums.GeoSpatialRelation.EgenhoferInside },
            { RDFVocabulary.GEOSPARQL.EH_CONTAINS, GEOEnums.GeoSpatialRelation.EgenhoferContains }
        };

        //What each RCC8 relation means on 2 areas, the only shapes it speaks of: there it is one of the Egenhofer relations.
        //The RCC8 patterns of GeoSPARQL are stricter and miss some areas with holes, as a pond and the ring of land around it
        private static readonly Dictionary<RDFResource, GEOEnums.GeoSpatialRelation> AreaRelations = new Dictionary<RDFResource, GEOEnums.GeoSpatialRelation>
        {
            { RDFVocabulary.GEOSPARQL.RCC8EQ, GEOEnums.GeoSpatialRelation.Equals },
            { RDFVocabulary.GEOSPARQL.RCC8DC, GEOEnums.GeoSpatialRelation.Disjoint },
            { RDFVocabulary.GEOSPARQL.RCC8EC, GEOEnums.GeoSpatialRelation.Touches },
            { RDFVocabulary.GEOSPARQL.RCC8PO, GEOEnums.GeoSpatialRelation.EgenhoferOverlap },
            { RDFVocabulary.GEOSPARQL.RCC8TPPI, GEOEnums.GeoSpatialRelation.EgenhoferCovers },
            { RDFVocabulary.GEOSPARQL.RCC8TPP, GEOEnums.GeoSpatialRelation.EgenhoferCoveredBy },
            { RDFVocabulary.GEOSPARQL.RCC8NTPP, GEOEnums.GeoSpatialRelation.EgenhoferInside },
            { RDFVocabulary.GEOSPARQL.RCC8NTPPI, GEOEnums.GeoSpatialRelation.EgenhoferContains }
        };

        /// <summary>
        /// Reports one issue per asserted relation that the geometries of its features contradict.
        /// </summary>
        internal static Task<List<OWLIssue>> ExecuteRuleAsync(OWLKnowledgeContext knowledgeContext)
        {
            //The relations to adjust: warnings, since a shape drawn roughly may be the wrong side
            List<OWLIssue> issues = new List<OWLIssue>();

            //The shapes come from the reader of the spatial queries, so the rule agrees with the checks of GEOHelper.
            //A feature takes part in many relations: its geometry is read at the first one and kept, null included
            GEOHelper.GEOGeometryReader geometryReader = new GEOHelper.GEOGeometryReader(knowledgeContext);
            Dictionary<RDFResource, Geometry> featureGeometries = new Dictionary<RDFResource, Geometry>();

            //The Simple Features and Egenhofer relations speak of any shape, the RCC8 ones of areas only
            CheckRelations(ShapeRelations, false);
            CheckRelations(AreaRelations, true);

            //The contradictions go to the validator, which reports them under this rule
            return Task.FromResult(issues);

            #region Utilities
            //Compares every assertion of the given relations with the shapes of its features
            void CheckRelations(Dictionary<RDFResource, GEOEnums.GeoSpatialRelation> relations, bool areasOnly)
            {
                //Each relation is looked up on its own assertions
                foreach (KeyValuePair<RDFResource, GEOEnums.GeoSpatialRelation> relation in relations)
                    foreach (OWLObjectPropertyAssertion relationAsn in knowledgeContext.GetObjectAssertions(new OWLObjectProperty(relation.Key)))
                    {
                        //?F1 and ?F2 are the features the relation puts in order
                        RDFResource f1 = relationAsn.SourceIndividualExpression.GetIRI();
                        RDFResource f2 = relationAsn.TargetIndividualExpression.GetIRI();

                        //Without 2 comparable shapes nothing contradicts the relation: it may be all that is known of the features
                        Geometry f1Geometry = GetComparableGeometry(f1);
                        Geometry f2Geometry = GetComparableGeometry(f2);
                        if (f1Geometry == null || f2Geometry == null)
                            continue;

                        //A region drawn as a point, as a town on a small map, says nothing on the borders that RCC8 is about
                        if (areasOnly && (f1Geometry.Dimension != Dimension.Surface || f2Geometry.Dimension != Dimension.Surface))
                            continue;

                        //The shapes stand as the relation says
                        if (GEOHelper.EvaluateSpatialRelation(f1Geometry, f2Geometry, relation.Value))
                            continue;

                        //The issue names the relation as it is asserted, from its subject to its object
                        string relationName = GEOValidatorHelper.GetShortName(relation.Key);
                        issues.Add(new OWLIssue(
                            OWLEnums.OWLIssueSeverity.Warning,
                            rulename,
                            string.Format(rulesugg, relationName),
                            $"GEO features '{f1}' and '{f2}' should be adjusted to have their geometries agree with the spatial relation between them ({relationName})"));
                    }
            }

            //Gives the geometry standing for the given feature, null when it has none that can be compared
            Geometry GetComparableGeometry(RDFResource featureUri)
            {
                //A feature met in an earlier relation has its answer already
                if (featureGeometries.TryGetValue(featureUri, out Geometry featureGeometry))
                    return featureGeometry;

                //The default geometry stands for the feature, else the point of its W3C coordinates:
                //a secondary geometry may be its centroid or its bounding box, which lie elsewhere by design
                featureGeometry = geometryReader.GetDefaultGeometry(featureUri) ?? geometryReader.GetPosition(featureUri);

                //An empty shape lies nowhere, an invalid one has no defined inside (GeometryValidityAnalysis reports it)
                //and a mixed collection has no single dimension to relate through: none of them can contradict a relation
                if (featureGeometry != null
                     && (featureGeometry.IsEmpty || !featureGeometry.IsValid || featureGeometry.OgcGeometryType == OgcGeometryType.GeometryCollection))
                    featureGeometry = null;

                //The answer serves the next relations of the feature too
                featureGeometries.Add(featureUri, featureGeometry);
                return featureGeometry;
            }
            #endregion
        }
    }
}