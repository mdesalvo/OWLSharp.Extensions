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

namespace OWLSharp.Extensions.SKOS
{
    /// <summary>
    /// Detects SKOS concepts mapped as close or exact matches and linked by a relation that contradicts the match.
    /// </summary>
    internal static class SKOSCloseOrExactMatchConceptAnalysisRule
    {
        internal static readonly string rulename = nameof(SKOSEnums.SKOSValidatorRules.CloseOrExactMatchConceptAnalysis);
        internal const string rulesugg1A = "There should not be SKOS concepts having a clash in mapping VS associative relations (skos:closeMatch VS skos:related)";
        internal const string rulesugg1B = "There should not be SKOS concepts having a clash in mapping VS associative relations (skos:closeMatch VS skos:relatedMatch)";
        internal const string rulesugg2A = "There should not be SKOS concepts having a clash in mapping VS associative relations (skos:exactMatch VS skos:related)";
        internal const string rulesugg2B = "There should not be SKOS concepts having a clash in mapping VS associative relations (skos:exactMatch VS skos:relatedMatch)";
        internal const string rulesugg3 = "There should not be SKOS concepts having a clash in mapping relations (skos:exactMatch VS skos:broadMatch)";

        internal static Task<List<OWLIssue>> ExecuteRuleAsync(OWLKnowledgeContext knowledgeContext)
        {
            //The clashes of the close and exact matches, one issue per pair of concepts
            List<OWLIssue> issues = new List<OWLIssue>();

            //skos:closeMatch and skos:exactMatch are symmetric and skos:exactMatch is followed to the end of its chain;
            //every relation is read with its inverse, so a clash with skos:narrowMatch is the one with skos:broadMatch

            //skos:exactMatch is disjoint with skos:broadMatch and skos:relatedMatch (S46): errors. A close match beside an associative
            //link (also an exact match beside skos:related) is allowed by SKOS though it rarely reflects the intent of a vocabulary: a warning

            //skos:closeMatch VS skos:related
            issues.AddRange(SKOSValidatorHelper.CheckRelationClash(knowledgeContext, rulename, rulesugg1A, OWLEnums.OWLIssueSeverity.Warning,
                RDFVocabulary.SKOS.CLOSE_MATCH, RDFVocabulary.SKOS.RELATED, false, "mapping/associative relations (skos:closeMatch VS skos:related)"));

            //skos:closeMatch VS skos:relatedMatch
            issues.AddRange(SKOSValidatorHelper.CheckRelationClash(knowledgeContext, rulename, rulesugg1B, OWLEnums.OWLIssueSeverity.Warning,
                RDFVocabulary.SKOS.CLOSE_MATCH, RDFVocabulary.SKOS.RELATED_MATCH, false, "mapping/associative relations (skos:closeMatch VS skos:relatedMatch)"));

            //skos:exactMatch VS skos:related
            issues.AddRange(SKOSValidatorHelper.CheckRelationClash(knowledgeContext, rulename, rulesugg2A, OWLEnums.OWLIssueSeverity.Warning,
                RDFVocabulary.SKOS.EXACT_MATCH, RDFVocabulary.SKOS.RELATED, false, "mapping/associative relations (skos:exactMatch VS skos:related)"));

            //skos:exactMatch VS skos:relatedMatch (S46)
            issues.AddRange(SKOSValidatorHelper.CheckRelationClash(knowledgeContext, rulename, rulesugg2B, OWLEnums.OWLIssueSeverity.Error,
                RDFVocabulary.SKOS.EXACT_MATCH, RDFVocabulary.SKOS.RELATED_MATCH, false, "mapping/associative relations (skos:exactMatch VS skos:relatedMatch)"));

            //skos:exactMatch VS skos:broadMatch (S46)
            issues.AddRange(SKOSValidatorHelper.CheckRelationClash(knowledgeContext, rulename, rulesugg3, OWLEnums.OWLIssueSeverity.Error,
                RDFVocabulary.SKOS.EXACT_MATCH, RDFVocabulary.SKOS.BROAD_MATCH, false, "mapping relations (skos:exactMatch VS skos:broadMatch)"));

            //The clashes go to the validator, which reports them under this rule
            return Task.FromResult(issues);
        }
    }
}