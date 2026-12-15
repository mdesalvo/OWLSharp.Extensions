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
    /// Detects cyclic hierarchical relations between SKOS concepts (e.g., A broader B and B broader A)
    /// </summary>
    internal static class SKOSHierarchyCycleAnalysisRule
    {
        internal static readonly string rulename = nameof(SKOSEnums.SKOSValidatorRules.HierarchyCycleAnalysis);
        internal const string rulesugg1A = "There should not be SKOS concepts having a cycle in hierarchical relations (skos:broader)";
        internal const string rulesugg1B = "There should not be SKOS concepts having a cycle in hierarchical relations (skos:broaderTransitive)";
        internal const string rulesugg2 = "There should not be SKOS concepts having a cycle in hierarchical mapping relations (skos:broadMatch)";

        internal static Task<List<OWLIssue>> ExecuteRuleAsync(OWLKnowledgeContext knowledgeContext)
        {
            //The cycles of the hierarchy, one issue per pair of concepts
            List<OWLIssue> issues = new List<OWLIssue>();

            //Each relation is read with its inverse: a cycle written with skos:narrower (even mixed with skos:broader) is the cycle
            //of skos:broader, so each check pairs the relation with itself read backwards

            //SKOS does not forbid a loop in the hierarchy (section 8.6.8), though it rarely reflects the intent of a vocabulary: a warning

            //skos:broader cycle (A broader B AND B broader A)
            issues.AddRange(SKOSValidatorHelper.CheckRelationClash(knowledgeContext, rulename, rulesugg1A, OWLEnums.OWLIssueSeverity.Warning,
                RDFVocabulary.SKOS.BROADER, RDFVocabulary.SKOS.BROADER, true, "hierarchical cycle (skos:broader)"));

            //skos:broaderTransitive cycle, of any length: the relation is followed to the end
            issues.AddRange(SKOSValidatorHelper.CheckRelationClash(knowledgeContext, rulename, rulesugg1B, OWLEnums.OWLIssueSeverity.Warning,
                RDFVocabulary.SKOS.BROADER_TRANSITIVE, RDFVocabulary.SKOS.BROADER_TRANSITIVE, true, "hierarchical cycle (skos:broaderTransitive)"));

            //skos:broadMatch cycle (A broadMatch B AND B broadMatch A; also A broadMatch B AND A narrowMatch B)
            issues.AddRange(SKOSValidatorHelper.CheckRelationClash(knowledgeContext, rulename, rulesugg2, OWLEnums.OWLIssueSeverity.Warning,
                RDFVocabulary.SKOS.BROAD_MATCH, RDFVocabulary.SKOS.BROAD_MATCH, true, "hierarchical mapping cycle (skos:broadMatch)"));

            //The cycles go to the validator, which reports them under this rule
            return Task.FromResult(issues);
        }
    }
}