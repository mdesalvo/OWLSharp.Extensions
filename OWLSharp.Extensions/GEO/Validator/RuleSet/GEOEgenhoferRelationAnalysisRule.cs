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
using System.Threading.Tasks;

namespace OWLSharp.Extensions.GEO
{
    /// <summary>
    /// Flags the features related by 2 Egenhofer relations that exclude each other.
    /// </summary>
    internal static class GEOEgenhoferRelationAnalysisRule
    {
        //The name the issues of this rule are reported under
        internal static readonly string rulename = nameof(GEOEnums.GEOValidatorRules.EgenhoferRelationAnalysis);

        //The exclusion the issues of this rule refer to
        internal const string rulesugg = "There should not be GeoSPARQL features having a clash in Egenhofer relations (geo:eh*)";

        //The relation that holds each Egenhofer relation read from the other feature: the 4 containments swap, the others read the same both ways
        private static readonly Dictionary<RDFResource, RDFResource> InverseRelations = new Dictionary<RDFResource, RDFResource>
        {
            { RDFVocabulary.GEOSPARQL.EH_CONTAINS, RDFVocabulary.GEOSPARQL.EH_INSIDE },
            { RDFVocabulary.GEOSPARQL.EH_COVERED_BY, RDFVocabulary.GEOSPARQL.EH_COVERS },
            { RDFVocabulary.GEOSPARQL.EH_COVERS, RDFVocabulary.GEOSPARQL.EH_COVERED_BY },
            { RDFVocabulary.GEOSPARQL.EH_DISJOINT, RDFVocabulary.GEOSPARQL.EH_DISJOINT },
            { RDFVocabulary.GEOSPARQL.EH_EQUALS, RDFVocabulary.GEOSPARQL.EH_EQUALS },
            { RDFVocabulary.GEOSPARQL.EH_INSIDE, RDFVocabulary.GEOSPARQL.EH_CONTAINS },
            { RDFVocabulary.GEOSPARQL.EH_MEET, RDFVocabulary.GEOSPARQL.EH_MEET },
            { RDFVocabulary.GEOSPARQL.EH_OVERLAP, RDFVocabulary.GEOSPARQL.EH_OVERLAP }
        };

        //The relations that can hold on the same pair of features: none, since the patterns that define them leave no case in common
        private static readonly Dictionary<RDFResource, RDFResource[]> CompatibleRelations = new Dictionary<RDFResource, RDFResource[]>();

        /// <summary>
        /// Reports one issue per pair of features and couple of Egenhofer relations that cannot hold together on it.
        /// </summary>
        internal static Task<List<OWLIssue>> ExecuteRuleAsync(OWLKnowledgeContext knowledgeContext)
            //The clashes need no geometry: geo:ehCovers and geo:ehContains exclude each other too, since the first asks for a contact of the borders that the second denies
            => Task.FromResult(GEOValidatorHelper.CheckRelationClashes(knowledgeContext, rulename, rulesugg, InverseRelations, CompatibleRelations));
    }
}