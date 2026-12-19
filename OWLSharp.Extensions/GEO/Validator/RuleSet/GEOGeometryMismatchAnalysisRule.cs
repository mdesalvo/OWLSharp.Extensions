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

using NetTopologySuite.Algorithm.Distance;
using NetTopologySuite.Geometries;
using OWLSharp.Ontology;
using OWLSharp.Validator;
using RDFSharp.Model;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace OWLSharp.Extensions.GEO
{
    /// <summary>
    /// Flags the geometries whose serializations describe different shapes.
    /// </summary>
    internal static class GEOGeometryMismatchAnalysisRule
    {
        //The name the issues of this rule are reported under
        internal static readonly string rulename = nameof(GEOEnums.GEOValidatorRules.GeometryMismatchAnalysis);

        //The meaning of geo:hasSerialization the issues of this rule refer to: every serialization writes the same geometry
        internal const string rulesugg = "There should not be GeoSPARQL geometries having serializations that describe different shapes (geo:asWKT, geo:asGML)";

        //The distance in degrees under which 2 shapes are the same, about 11 centimeters: 2 tools may write a coordinate with different decimals
        internal const double SameShapeTolerance = 1E-6;

        /// <summary>
        /// Reports one issue per geometry with serializations of different shapes.
        /// </summary>
        internal static Task<List<OWLIssue>> ExecuteRuleAsync(OWLKnowledgeContext knowledgeContext)
        {
            //The geometries to adjust, one issue each
            List<OWLIssue> issues = new List<OWLIssue>();

            //A geometry is compared through its readable serializations: one alone agrees with itself
            foreach (KeyValuePair<RDFResource, List<Geometry>> geometry in GEOValidatorHelper.ReadGeometries(knowledgeContext))
            {
                //The first serialization is the shape the spatial queries read, the WKT one when there is: the others have to agree with it
                Geometry referenceShape = geometry.Value[0];
                if (geometry.Value.Skip(1).All(otherShape => DescribesReferenceShape(otherShape)))
                    continue;

                //A tool reading one serialization and a tool reading the other would put the feature in 2 places
                issues.Add(new OWLIssue(
                    OWLEnums.OWLIssueSeverity.Error,
                    rulename,
                    rulesugg,
                    $"GEO geometry '{geometry.Key}' should have all its serializations describe the same shape, longitude first"));

                #region Utilities
                //Tells whether the given shape covers the same places as the reference one, up to the tolerance
                bool DescribesReferenceShape(Geometry otherShape)
                {
                    //An empty shape has no place to compare: it agrees only with another empty one
                    if (referenceShape.IsEmpty || otherShape.IsEmpty)
                        return referenceShape.IsEmpty && otherShape.IsEmpty;

                    //An area and the line along its border lie at no distance, yet only one of them has an inside;
                    //between shapes of one dimension no point may lie farther from the other shape than the tolerance, whatever vertex each ring starts from
                    return referenceShape.Dimension == otherShape.Dimension
                            && DiscreteHausdorffDistance.Distance(referenceShape, otherShape) <= SameShapeTolerance;
                }
                #endregion
            }

            //The geometries go to the validator, which reports them under this rule
            return Task.FromResult(issues);
        }
    }
}