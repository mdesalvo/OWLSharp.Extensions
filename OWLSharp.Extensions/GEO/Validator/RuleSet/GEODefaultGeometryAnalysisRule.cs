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

using OWLSharp.Ontology;
using OWLSharp.Validator;
using RDFSharp.Model;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace OWLSharp.Extensions.GEO
{
    /// <summary>
    /// Flags the features having more than one default geometry.
    /// </summary>
    internal static class GEODefaultGeometryAnalysisRule
    {
        //The name the issues of this rule are reported under
        internal static readonly string rulename = nameof(GEOEnums.GEOValidatorRules.DefaultGeometryAnalysis);

        //The good practice the issues of this rule refer to
        internal const string rulesugg = "There should not be GeoSPARQL features having more than one default geometry (geo:hasDefaultGeometry, geo:defaultGeometry)";

        /// <summary>
        /// Reports one issue per feature with more than one default geometry.
        /// </summary>
        internal static Task<List<OWLIssue>> ExecuteRuleAsync(OWLKnowledgeContext knowledgeContext)
        {
            //The features to adjust, one issue each
            List<OWLIssue> issues = new List<OWLIssue>();

            //The default geometries are the ones the spatial queries see: the properties of GeoSPARQL 1.0 and 1.1 naming the same geometry count once
            foreach (IGrouping<RDFResource, RDFResource> defaultGeometries in new GEOHelper.GEOGeometryReader(knowledgeContext).defaultGeometries)
            {
                //One default geometry per feature leaves no doubt on the shape the spatial queries measure
                if (defaultGeometries.Count() == 1)
                    continue;

                //GeoSPARQL does not forbid the others, but a spatial query reads one and ignores them without telling
                issues.Add(new OWLIssue(
                    OWLEnums.OWLIssueSeverity.Warning,
                    rulename,
                    rulesugg,
                    $"GEO feature '{defaultGeometries.Key}' should keep one default geometry and name the others with geo:hasGeometry (it has '{string.Join("', '", defaultGeometries)}')"));
            }

            //The features go to the validator, which reports them under this rule
            return Task.FromResult(issues);
        }
    }
}