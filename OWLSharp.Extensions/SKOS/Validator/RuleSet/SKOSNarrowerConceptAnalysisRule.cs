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
    /// Detects SKOS concepts linked by a narrower relation and by a relation that contradicts it.
    /// </summary>
    internal static class SKOSNarrowerConceptAnalysisRule
    {
        internal static readonly string rulename = nameof(SKOSEnums.SKOSValidatorRules.NarrowerConceptAnalysis);
        internal const string rulesugg1A = "There should not be SKOS concepts having a clash in hierarchical relations (skos:narrower VS skos:broader)";
        internal const string rulesugg1B = "There should not be SKOS concepts having a clash in hierarchical relations (skos:narrowerTransitive VS skos:broaderTransitive)";
        internal const string rulesugg2A = "There should not be SKOS concepts having a clash in hierarchical VS associative relations (skos:narrower VS skos:related)";
        internal const string rulesugg2B = "There should not be SKOS concepts having a clash in hierarchical VS associative relations (skos:narrowerTransitive VS skos:related)";
        internal const string rulesugg3A = "There should not be SKOS concepts having a clash in hierarchical VS mapping relations (skos:narrower VS skos:broadMatch)";
        internal const string rulesugg3B = "There should not be SKOS concepts having a clash in hierarchical VS mapping relations (skos:narrowerTransitive VS skos:broadMatch)";
        internal const string rulesugg4A = "There should not be SKOS concepts having a clash in hierarchical VS mapping relations (skos:narrower VS skos:closeMatch)";
        internal const string rulesugg4B = "There should not be SKOS concepts having a clash in hierarchical VS mapping relations (skos:narrowerTransitive VS skos:closeMatch)";
        internal const string rulesugg5A = "There should not be SKOS concepts having a clash in hierarchical VS mapping relations (skos:narrower VS skos:exactMatch)";
        internal const string rulesugg5B = "There should not be SKOS concepts having a clash in hierarchical VS mapping relations (skos:narrowerTransitive VS skos:exactMatch)";
        internal const string rulesugg6A = "There should not be SKOS concepts having a clash in hierarchical VS mapping relations (skos:narrower VS skos:relatedMatch)";
        internal const string rulesugg6B = "There should not be SKOS concepts having a clash in hierarchical VS mapping relations (skos:narrowerTransitive VS skos:relatedMatch)";

        internal static Task<List<OWLIssue>> ExecuteRuleAsync(OWLKnowledgeContext knowledgeContext)
        {
            //The clashes of skos:narrower and skos:narrowerTransitive, one issue per pair of concepts
            List<OWLIssue> issues = new List<OWLIssue>();

            //Every relation is read with its inverse and its symmetry, so each clash is found whichever way its links are asserted
            //A concept narrower than one it is related to breaks S27 (skos:related is disjoint with skos:broaderTransitive, whose
            //inverse holds skos:narrower; skos:relatedMatch is under skos:related): an error. A loop (also a hierarchy beside a close
            //or exact match) is allowed by SKOS (section 8.6.8 on loops) though it rarely reflects the intent of a vocabulary: a warning

            //skos:narrower VS skos:broader
            issues.AddRange(SKOSValidatorHelper.CheckRelationClash(knowledgeContext, rulename, rulesugg1A, OWLEnums.OWLIssueSeverity.Warning,
                RDFVocabulary.SKOS.NARROWER, RDFVocabulary.SKOS.BROADER, false, "hierarchical relations (skos:narrower VS skos:broader)"));

            //skos:narrowerTransitive VS skos:broaderTransitive
            issues.AddRange(SKOSValidatorHelper.CheckRelationClash(knowledgeContext, rulename, rulesugg1B, OWLEnums.OWLIssueSeverity.Warning,
                RDFVocabulary.SKOS.NARROWER_TRANSITIVE, RDFVocabulary.SKOS.BROADER_TRANSITIVE, false, "hierarchical relations (skos:narrowerTransitive VS skos:broaderTransitive)"));

            //skos:narrower VS skos:related
            issues.AddRange(SKOSValidatorHelper.CheckRelationClash(knowledgeContext, rulename, rulesugg2A, OWLEnums.OWLIssueSeverity.Error,
                RDFVocabulary.SKOS.NARROWER, RDFVocabulary.SKOS.RELATED, false, "hierarchical/associative relations (skos:narrower VS skos:related)"));

            //skos:narrowerTransitive VS skos:related
            issues.AddRange(SKOSValidatorHelper.CheckRelationClash(knowledgeContext, rulename, rulesugg2B, OWLEnums.OWLIssueSeverity.Error,
                RDFVocabulary.SKOS.NARROWER_TRANSITIVE, RDFVocabulary.SKOS.RELATED, false, "hierarchical/associative relations (skos:narrowerTransitive VS skos:related)"));

            //skos:narrower VS skos:broadMatch
            issues.AddRange(SKOSValidatorHelper.CheckRelationClash(knowledgeContext, rulename, rulesugg3A, OWLEnums.OWLIssueSeverity.Warning,
                RDFVocabulary.SKOS.NARROWER, RDFVocabulary.SKOS.BROAD_MATCH, false, "hierarchical/mapping relations (skos:narrower VS skos:broadMatch)"));

            //skos:narrowerTransitive VS skos:broadMatch
            issues.AddRange(SKOSValidatorHelper.CheckRelationClash(knowledgeContext, rulename, rulesugg3B, OWLEnums.OWLIssueSeverity.Warning,
                RDFVocabulary.SKOS.NARROWER_TRANSITIVE, RDFVocabulary.SKOS.BROAD_MATCH, false, "hierarchical/mapping relations (skos:narrowerTransitive VS skos:broadMatch)"));

            //skos:narrower VS skos:closeMatch
            issues.AddRange(SKOSValidatorHelper.CheckRelationClash(knowledgeContext, rulename, rulesugg4A, OWLEnums.OWLIssueSeverity.Warning,
                RDFVocabulary.SKOS.NARROWER, RDFVocabulary.SKOS.CLOSE_MATCH, false, "hierarchical/mapping relations (skos:narrower VS skos:closeMatch)"));

            //skos:narrowerTransitive VS skos:closeMatch
            issues.AddRange(SKOSValidatorHelper.CheckRelationClash(knowledgeContext, rulename, rulesugg4B, OWLEnums.OWLIssueSeverity.Warning,
                RDFVocabulary.SKOS.NARROWER_TRANSITIVE, RDFVocabulary.SKOS.CLOSE_MATCH, false, "hierarchical/mapping relations (skos:narrowerTransitive VS skos:closeMatch)"));

            //skos:narrower VS skos:exactMatch
            issues.AddRange(SKOSValidatorHelper.CheckRelationClash(knowledgeContext, rulename, rulesugg5A, OWLEnums.OWLIssueSeverity.Warning,
                RDFVocabulary.SKOS.NARROWER, RDFVocabulary.SKOS.EXACT_MATCH, false, "hierarchical/mapping relations (skos:narrower VS skos:exactMatch)"));

            //skos:narrowerTransitive VS skos:exactMatch
            issues.AddRange(SKOSValidatorHelper.CheckRelationClash(knowledgeContext, rulename, rulesugg5B, OWLEnums.OWLIssueSeverity.Warning,
                RDFVocabulary.SKOS.NARROWER_TRANSITIVE, RDFVocabulary.SKOS.EXACT_MATCH, false, "hierarchical/mapping relations (skos:narrowerTransitive VS skos:exactMatch)"));

            //skos:narrower VS skos:relatedMatch
            issues.AddRange(SKOSValidatorHelper.CheckRelationClash(knowledgeContext, rulename, rulesugg6A, OWLEnums.OWLIssueSeverity.Error,
                RDFVocabulary.SKOS.NARROWER, RDFVocabulary.SKOS.RELATED_MATCH, false, "hierarchical/mapping relations (skos:narrower VS skos:relatedMatch)"));

            //skos:narrowerTransitive VS skos:relatedMatch
            issues.AddRange(SKOSValidatorHelper.CheckRelationClash(knowledgeContext, rulename, rulesugg6B, OWLEnums.OWLIssueSeverity.Error,
                RDFVocabulary.SKOS.NARROWER_TRANSITIVE, RDFVocabulary.SKOS.RELATED_MATCH, false, "hierarchical/mapping relations (skos:narrowerTransitive VS skos:relatedMatch)"));

            //The clashes go to the validator, which reports them under this rule
            return Task.FromResult(issues);
        }
    }
}