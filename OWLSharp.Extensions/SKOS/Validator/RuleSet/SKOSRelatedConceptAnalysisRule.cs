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
    /// Detects SKOS concepts linked by an associative relation and by a hierarchical or mapping relation that contradicts it.
    /// </summary>
    internal static class SKOSRelatedConceptAnalysisRule
    {
        internal static readonly string rulename = nameof(SKOSEnums.SKOSValidatorRules.RelatedConceptAnalysis);
        internal const string rulesugg1A = "There should not be SKOS concepts having a clash in associative VS hierarchical relations (skos:related VS skos:broader)";
        internal const string rulesugg1B = "There should not be SKOS concepts having a clash in associative VS hierarchical relations (skos:relatedMatch VS skos:broader)";
        internal const string rulesugg2A = "There should not be SKOS concepts having a clash in associative VS mapping relations (skos:related VS skos:broadMatch)";
        internal const string rulesugg2B = "There should not be SKOS concepts having a clash in associative VS mapping relations (skos:relatedMatch VS skos:broadMatch)";
        internal const string rulesugg3A = "There should not be SKOS concepts having a clash in associative VS mapping relations (skos:related VS skos:closeMatch)";
        internal const string rulesugg3B = "There should not be SKOS concepts having a clash in associative VS mapping relations (skos:relatedMatch VS skos:closeMatch)";
        internal const string rulesugg4A = "There should not be SKOS concepts having a clash in associative VS mapping relations (skos:related VS skos:exactMatch)";
        internal const string rulesugg4B = "There should not be SKOS concepts having a clash in associative VS mapping relations (skos:relatedMatch VS skos:exactMatch)";

        internal static Task<List<OWLIssue>> ExecuteRuleAsync(OWLKnowledgeContext knowledgeContext)
        {
            //The clashes of the associative relations, one issue per pair of concepts
            List<OWLIssue> issues = new List<OWLIssue>();

            //skos:related and skos:relatedMatch are symmetric and every relation is read with its inverse: a clash with skos:narrower
            //is the clash with skos:broader read from the other concept, as a clash with skos:narrowMatch is the one with skos:broadMatch

            //An associative link beside a hierarchical one breaks S27 (skos:broadMatch is under skos:broader), as skos:relatedMatch
            //beside skos:exactMatch breaks S46: errors. An associative link beside a close match (also skos:related beside an exact
            //match) is allowed by SKOS though it rarely reflects the intent of a vocabulary: a warning

            //skos:related VS skos:broader
            issues.AddRange(SKOSValidatorHelper.CheckRelationClash(knowledgeContext, rulename, rulesugg1A, OWLEnums.OWLIssueSeverity.Error,
                RDFVocabulary.SKOS.RELATED, RDFVocabulary.SKOS.BROADER, false, "associative VS hierarchical relations (skos:related VS skos:broader)"));

            //skos:relatedMatch VS skos:broader
            issues.AddRange(SKOSValidatorHelper.CheckRelationClash(knowledgeContext, rulename, rulesugg1B, OWLEnums.OWLIssueSeverity.Error,
                RDFVocabulary.SKOS.RELATED_MATCH, RDFVocabulary.SKOS.BROADER, false, "associative VS hierarchical relations (skos:relatedMatch VS skos:broader)"));

            //skos:related VS skos:broadMatch
            issues.AddRange(SKOSValidatorHelper.CheckRelationClash(knowledgeContext, rulename, rulesugg2A, OWLEnums.OWLIssueSeverity.Error,
                RDFVocabulary.SKOS.RELATED, RDFVocabulary.SKOS.BROAD_MATCH, false, "associative VS mapping relations (skos:related VS skos:broadMatch)"));

            //skos:relatedMatch VS skos:broadMatch
            issues.AddRange(SKOSValidatorHelper.CheckRelationClash(knowledgeContext, rulename, rulesugg2B, OWLEnums.OWLIssueSeverity.Error,
                RDFVocabulary.SKOS.RELATED_MATCH, RDFVocabulary.SKOS.BROAD_MATCH, false, "associative VS mapping relations (skos:relatedMatch VS skos:broadMatch)"));

            //skos:related VS skos:closeMatch
            issues.AddRange(SKOSValidatorHelper.CheckRelationClash(knowledgeContext, rulename, rulesugg3A, OWLEnums.OWLIssueSeverity.Warning,
                RDFVocabulary.SKOS.RELATED, RDFVocabulary.SKOS.CLOSE_MATCH, false, "associative VS mapping relations (skos:related VS skos:closeMatch)"));

            //skos:relatedMatch VS skos:closeMatch
            issues.AddRange(SKOSValidatorHelper.CheckRelationClash(knowledgeContext, rulename, rulesugg3B, OWLEnums.OWLIssueSeverity.Warning,
                RDFVocabulary.SKOS.RELATED_MATCH, RDFVocabulary.SKOS.CLOSE_MATCH, false, "associative VS mapping relations (skos:relatedMatch VS skos:closeMatch)"));

            //skos:related VS skos:exactMatch
            issues.AddRange(SKOSValidatorHelper.CheckRelationClash(knowledgeContext, rulename, rulesugg4A, OWLEnums.OWLIssueSeverity.Warning,
                RDFVocabulary.SKOS.RELATED, RDFVocabulary.SKOS.EXACT_MATCH, false, "associative VS mapping relations (skos:related VS skos:exactMatch)"));

            //skos:relatedMatch VS skos:exactMatch
            issues.AddRange(SKOSValidatorHelper.CheckRelationClash(knowledgeContext, rulename, rulesugg4B, OWLEnums.OWLIssueSeverity.Error,
                RDFVocabulary.SKOS.RELATED_MATCH, RDFVocabulary.SKOS.EXACT_MATCH, false, "associative VS mapping relations (skos:relatedMatch VS skos:exactMatch)"));

            //The clashes go to the validator, which reports them under this rule
            return Task.FromResult(issues);
        }
    }
}