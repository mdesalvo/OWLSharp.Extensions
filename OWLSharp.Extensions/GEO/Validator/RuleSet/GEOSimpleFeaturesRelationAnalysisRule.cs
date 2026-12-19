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
    /// Flags the features related by 2 Simple Features relations that exclude each other.
    /// </summary>
    internal static class GEOSimpleFeaturesRelationAnalysisRule
    {
        //The name the issues of this rule are reported under
        internal static readonly string rulename = nameof(GEOEnums.GEOValidatorRules.SimpleFeaturesRelationAnalysis);

        //The exclusion the issues of this rule refer to
        internal const string rulesugg = "There should not be GeoSPARQL features having a clash in Simple Features relations (geo:sf*)";

        //The relation that holds each Simple Features relation read from the other feature: within and contains swap, the others read the same both ways
        private static readonly Dictionary<RDFResource, RDFResource> InverseRelations = new Dictionary<RDFResource, RDFResource>
        {
            { RDFVocabulary.GEOSPARQL.SF_CONTAINS, RDFVocabulary.GEOSPARQL.SF_WITHIN },
            { RDFVocabulary.GEOSPARQL.SF_CROSSES, RDFVocabulary.GEOSPARQL.SF_CROSSES },
            { RDFVocabulary.GEOSPARQL.SF_DISJOINT, RDFVocabulary.GEOSPARQL.SF_DISJOINT },
            { RDFVocabulary.GEOSPARQL.SF_EQUALS, RDFVocabulary.GEOSPARQL.SF_EQUALS },
            { RDFVocabulary.GEOSPARQL.SF_INTERSECTS, RDFVocabulary.GEOSPARQL.SF_INTERSECTS },
            { RDFVocabulary.GEOSPARQL.SF_OVERLAPS, RDFVocabulary.GEOSPARQL.SF_OVERLAPS },
            { RDFVocabulary.GEOSPARQL.SF_TOUCHES, RDFVocabulary.GEOSPARQL.SF_TOUCHES },
            { RDFVocabulary.GEOSPARQL.SF_WITHIN, RDFVocabulary.GEOSPARQL.SF_CONTAINS }
        };

        //The relations that can hold on the same pair of features, each couple under one of the 2. To intersect is not to be disjoint, however the features meet;
        //a feature equal to another is within it and contains it, so the 3 relations go together. Every other couple is excluded by its DE-9IM patterns
        private static readonly Dictionary<RDFResource, RDFResource[]> CompatibleRelations = new Dictionary<RDFResource, RDFResource[]>
        {
            { RDFVocabulary.GEOSPARQL.SF_INTERSECTS, new[] { RDFVocabulary.GEOSPARQL.SF_CONTAINS, RDFVocabulary.GEOSPARQL.SF_CROSSES, RDFVocabulary.GEOSPARQL.SF_EQUALS,
                                                             RDFVocabulary.GEOSPARQL.SF_OVERLAPS, RDFVocabulary.GEOSPARQL.SF_TOUCHES, RDFVocabulary.GEOSPARQL.SF_WITHIN } },
            { RDFVocabulary.GEOSPARQL.SF_EQUALS, new[] { RDFVocabulary.GEOSPARQL.SF_CONTAINS, RDFVocabulary.GEOSPARQL.SF_WITHIN } },
            { RDFVocabulary.GEOSPARQL.SF_WITHIN, new[] { RDFVocabulary.GEOSPARQL.SF_CONTAINS } }
        };

        /// <summary>
        /// Reports one issue per pair of features and couple of Simple Features relations that cannot hold together on it.
        /// </summary>
        internal static Task<List<OWLIssue>> ExecuteRuleAsync(OWLKnowledgeContext knowledgeContext)
            //The clashes need no geometry: the relations asserted on the pair are enough to exclude each other
            => Task.FromResult(GEOValidatorHelper.CheckRelationClashes(knowledgeContext, rulename, rulesugg, InverseRelations, CompatibleRelations));
    }
}