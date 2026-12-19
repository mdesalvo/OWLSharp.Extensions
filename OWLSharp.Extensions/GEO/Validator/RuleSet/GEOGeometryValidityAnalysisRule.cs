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
using NetTopologySuite.Operation.Valid;
using OWLSharp.Ontology;
using OWLSharp.Validator;
using RDFSharp.Model;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace OWLSharp.Extensions.GEO
{
    /// <summary>
    /// Flags the geometries that are not topologically valid.
    /// </summary>
    internal static class GEOGeometryValidityAnalysisRule
    {
        //The name the issues of this rule are reported under
        internal static readonly string rulename = nameof(GEOEnums.GEOValidatorRules.GeometryValidityAnalysis);

        //The requirement of Simple Features the issues of this rule refer to
        internal const string rulesugg = "There should not be GeoSPARQL geometries that are not topologically valid";

        /// <summary>
        /// Reports one issue per geometry with a topologically invalid shape.
        /// </summary>
        internal static Task<List<OWLIssue>> ExecuteRuleAsync(OWLKnowledgeContext knowledgeContext)
        {
            //The geometries to redraw, one issue each
            List<OWLIssue> issues = new List<OWLIssue>();

            //Every geometry is checked, the ones no feature names included: they are mistakes waiting for a feature
            foreach (KeyValuePair<RDFResource, List<Geometry>> geometry in GEOValidatorHelper.ReadGeometries(knowledgeContext))
            {
                //The WKT and the GML of a geometry usually carry the same defect: its first one stands for both
                TopologyValidationError validationError = geometry.Value.Select(shape => new IsValidOp(shape).ValidationError)
                                                                        .FirstOrDefault(error => error != null);

                //A valid geometry has an area and a border that every spatial query can trust
                if (validationError == null)
                    continue;

                //The inside of such a shape is undefined: its measures are wrong and its relations may not be computable
                issues.Add(new OWLIssue(
                    OWLEnums.OWLIssueSeverity.Error,
                    rulename,
                    rulesugg,
                    $"GEO geometry '{geometry.Key}' should be redrawn to be topologically valid: {validationError}"));
            }

            //The geometries go to the validator, which reports them under this rule
            return Task.FromResult(issues);
        }
    }
}