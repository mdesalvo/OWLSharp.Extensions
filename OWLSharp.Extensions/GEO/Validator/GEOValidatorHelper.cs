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
using System;
using System.Collections.Generic;
using System.Linq;

namespace OWLSharp.Extensions.GEO
{
    /// <summary>
    /// Reads the geometries and detects the clashes between the relations of features, for the GeoSPARQL validator rules.
    /// </summary>
    internal static class GEOValidatorHelper
    {
        /// <summary>
        /// Flags every pair of distinct features related by 2 relations of the given family that cannot hold together, the links asserted from the other feature included.
        /// </summary>
        internal static List<OWLIssue> CheckRelationClashes(OWLKnowledgeContext knowledgeContext, string ruleName, string ruleSuggestion,
            Dictionary<RDFResource, RDFResource> inverseRelations, Dictionary<RDFResource, RDFResource[]> compatibleRelations)
        {
            //The clashes found, one per pair of features and couple of relations
            List<OWLIssue> issues = new List<OWLIssue>();

            //The relations of the family that hold on each pair of features, read from the feature the pair was first met from
            Dictionary<(RDFResource, RDFResource), List<RDFResource>> relationsByPair = new Dictionary<(RDFResource, RDFResource), List<RDFResource>>();

            //The keys of the inverses are the whole family: each relation brings the pairs it is asserted on
            foreach (RDFResource relation in inverseRelations.Keys)
                foreach (OWLObjectPropertyAssertion relationAsn in knowledgeContext.GetObjectAssertions(new OWLObjectProperty(relation)))
                {
                    //?F1 and ?F2 are the features the relation puts in order
                    RDFResource f1 = relationAsn.SourceIndividualExpression.GetIRI();
                    RDFResource f2 = relationAsn.TargetIndividualExpression.GetIRI();

                    //A feature related to itself is no pair of features to adjust
                    if (f1.Equals(f2))
                        continue;

                    //A pair already met from its other feature gets the inverse relation: "?F2 sfContains ?F1" clashes with whatever "?F1 sfWithin ?F2" does
                    bool isMetFromOtherFeature = relationsByPair.ContainsKey((f2, f1));
                    (RDFResource, RDFResource) pair = isMetFromOtherFeature ? (f2, f1) : (f1, f2);
                    RDFResource pairRelation = isMetFromOtherFeature ? inverseRelations[relation] : relation;

                    //The first relation of a pair opens its entry
                    if (!relationsByPair.TryGetValue(pair, out List<RDFResource> pairRelations))
                        relationsByPair.Add(pair, pairRelations = new List<RDFResource>());

                    //A relation asserted from both features of the pair says the same thing twice, so it counts once
                    if (!pairRelations.Contains(pairRelation))
                        pairRelations.Add(pairRelation);
                }

            //Every couple of relations on the same pair is a clash, unless the family lets the 2 hold together
            foreach (KeyValuePair<(RDFResource F1, RDFResource F2), List<RDFResource>> pairRelations in relationsByPair)
                for (int i = 0; i < pairRelations.Value.Count; i++)
                    for (int j = i + 1; j < pairRelations.Value.Count; j++)
                    {
                        //The 2 relations as the pair reads them, in the order they were met
                        RDFResource relationA = pairRelations.Value[i];
                        RDFResource relationB = pairRelations.Value[j];

                        //The family lists each compatible couple once, under either of its relations
                        if ((compatibleRelations.TryGetValue(relationA, out RDFResource[] relationsCompatibleWithA) && relationsCompatibleWithA.Contains(relationB))
                             || (compatibleRelations.TryGetValue(relationB, out RDFResource[] relationsCompatibleWithB) && relationsCompatibleWithB.Contains(relationA)))
                            continue;

                        //No 2 shapes can satisfy both relations, whatever the geometries of the features are: the ontology is wrong on one of them
                        issues.Add(new OWLIssue(
                            OWLEnums.OWLIssueSeverity.Error,
                            ruleName,
                            ruleSuggestion,
                            $"GEO features '{pairRelations.Key.F1}' and '{pairRelations.Key.F2}' should be adjusted to not clash on spatial relations ({GetShortName(relationA)} VS {GetShortName(relationB)})"));
                    }

            //The clashes go to the validator, which reports them under the rule
            return issues;
        }

        /// <summary>
        /// Gives the WGS84 geometries written in the readable serializations of each geometry of the ontology, the WKT ones first.
        /// </summary>
        internal static Dictionary<RDFResource, List<Geometry>> ReadGeometries(OWLKnowledgeContext knowledgeContext)
        {
            //The shapes of each geometry, one per serialization
            Dictionary<RDFResource, List<Geometry>> geometries = new Dictionary<RDFResource, List<Geometry>>();

            //A geometry is written in WKT, in GML or in both, whether or not a feature names it
            foreach (OWLDataPropertyAssertion serializationAsn in knowledgeContext.GetDataAssertions(new OWLDataProperty(RDFVocabulary.GEOSPARQL.AS_WKT))
                                                                    .Concat(knowledgeContext.GetDataAssertions(new OWLDataProperty(RDFVocabulary.GEOSPARQL.AS_GML))))
            {
                try
                {
                    //The shape is the one the spatial queries would measure, read as longitude and latitude
                    Geometry wgs84Geometry = GEOHelper.ParseAndValidateWGS84Geometry((RDFTypedLiteral)serializationAsn.Literal.GetLiteral());

                    //The first readable serialization of a geometry opens its entry
                    RDFResource geometryUri = serializationAsn.IndividualExpression.GetIRI();
                    if (!geometries.TryGetValue(geometryUri, out List<Geometry> geometryShapes))
                        geometries.Add(geometryUri, geometryShapes = new List<Geometry>());
                    geometryShapes.Add(wgs84Geometry);
                }
                catch (Exception)
                {
                    //A serialization that gives no shape is the finding of GeometrySerializationAnalysis: the rules on shapes have nothing to say on it
                }
            }

            //The shapes go to the rule, which looks for the defects inside a geometry
            return geometries;
        }

        /// <summary>
        /// Gives the given GeoSPARQL term with the usual prefix of its vocabulary, as the issues name it.
        /// </summary>
        internal static string GetShortName(RDFResource geosparqlTerm)
            => $"geo:{geosparqlTerm.ToString().Substring(RDFVocabulary.GEOSPARQL.BASE_URI.Length)}";
    }
}