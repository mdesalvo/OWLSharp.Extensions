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
    /// Flags the features related by 2 RCC8 relations that exclude each other.
    /// </summary>
    internal static class GEORCC8RelationAnalysisRule
    {
        //The name the issues of this rule are reported under
        internal static readonly string rulename = nameof(GEOEnums.GEOValidatorRules.RCC8RelationAnalysis);

        //The exclusion the issues of this rule refer to
        internal const string rulesugg = "There should not be GeoSPARQL features having a clash in RCC8 relations (geo:rcc8*)";

        //The relation that holds each RCC8 relation read from the other region: the proper parts swap, the others read the same both ways
        private static readonly Dictionary<RDFResource, RDFResource> InverseRelations = new Dictionary<RDFResource, RDFResource>
        {
            { RDFVocabulary.GEOSPARQL.RCC8DC, RDFVocabulary.GEOSPARQL.RCC8DC },
            { RDFVocabulary.GEOSPARQL.RCC8EC, RDFVocabulary.GEOSPARQL.RCC8EC },
            { RDFVocabulary.GEOSPARQL.RCC8EQ, RDFVocabulary.GEOSPARQL.RCC8EQ },
            { RDFVocabulary.GEOSPARQL.RCC8NTPP, RDFVocabulary.GEOSPARQL.RCC8NTPPI },
            { RDFVocabulary.GEOSPARQL.RCC8NTPPI, RDFVocabulary.GEOSPARQL.RCC8NTPP },
            { RDFVocabulary.GEOSPARQL.RCC8PO, RDFVocabulary.GEOSPARQL.RCC8PO },
            { RDFVocabulary.GEOSPARQL.RCC8TPP, RDFVocabulary.GEOSPARQL.RCC8TPPI },
            { RDFVocabulary.GEOSPARQL.RCC8TPPI, RDFVocabulary.GEOSPARQL.RCC8TPP }
        };

        //The relations that can hold on the same pair of regions: none, since 2 regions stand in exactly one of the 8
        private static readonly Dictionary<RDFResource, RDFResource[]> CompatibleRelations = new Dictionary<RDFResource, RDFResource[]>();

        /// <summary>
        /// Reports one issue per pair of features and couple of RCC8 relations that cannot hold together on it.
        /// </summary>
        internal static Task<List<OWLIssue>> ExecuteRuleAsync(OWLKnowledgeContext knowledgeContext)
            //The clashes need no geometry: the relations asserted on the pair are enough to exclude each other
            => Task.FromResult(GEOValidatorHelper.CheckRelationClashes(knowledgeContext, rulename, rulesugg, InverseRelations, CompatibleRelations));
    }
}