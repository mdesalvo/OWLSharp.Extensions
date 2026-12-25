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

namespace OWLSharp.Extensions.SKOS
{
    /// <summary>
    /// Detects SKOS concepts declared topmost in a scheme that has concepts broader than them.
    /// </summary>
    internal static class SKOSTopConceptAnalysisRule
    {
        internal static readonly string rulename = nameof(SKOSEnums.SKOSValidatorRules.TopConceptAnalysis);
        internal const string rulesugg = "There should not be top concepts of a SKOS scheme having a broader concept in the same scheme";

        internal static Task<List<OWLIssue>> ExecuteRuleAsync(OWLKnowledgeContext knowledgeContext)
        {
            //The top concepts out of place, one issue per concept and scheme
            List<OWLIssue> issues = new List<OWLIssue>();

            //The concepts and the schemes they belong to, to tell a broader concept of the same scheme from one of another vocabulary
            HashSet<RDFResource> concepts = SKOSValidatorHelper.ReadConcepts(knowledgeContext);
            ILookup<RDFResource, RDFResource> conceptSchemes = SKOSValidatorHelper.ReadConceptSchemes(knowledgeContext);

            //The hierarchy above each concept, whether its links are asserted from the child, from the parent or as transitive ones
            Dictionary<RDFResource, HashSet<RDFResource>> broaderLinks = SKOSValidatorHelper.ReadConceptLinks(knowledgeContext, RDFVocabulary.SKOS.BROADER);
            Dictionary<RDFResource, HashSet<RDFResource>> broaderTransitiveLinks = SKOSValidatorHelper.ReadConceptLinks(knowledgeContext, RDFVocabulary.SKOS.BROADER_TRANSITIVE);

            foreach (IGrouping<RDFResource, RDFResource> topConceptSchemes in SKOSValidatorHelper.ReadTopConceptSchemes(knowledgeContext).Where(top => concepts.Contains(top.Key)))
            {
                //A concept in a loop is broader than itself: the loop is the business of HierarchyCycleAnalysis
                List<RDFResource> broaderConcepts = new[] { broaderLinks, broaderTransitiveLinks }
                    .SelectMany(links => links.TryGetValue(topConceptSchemes.Key, out HashSet<RDFResource> linkedConcepts) ? linkedConcepts : Enumerable.Empty<RDFResource>())
                    .Where(broaderConcept => !broaderConcept.Equals(topConceptSchemes.Key))
                    .ToList();

                //SKOS keeps top concepts topmost by convention only (section 4.6.3): a warning
                foreach (RDFResource scheme in topConceptSchemes.Distinct().Where(scheme => broaderConcepts.Any(broaderConcept => conceptSchemes[broaderConcept].Contains(scheme))))
                    issues.Add(new OWLIssue(
                        OWLEnums.OWLIssueSeverity.Warning,
                        rulename,
                        rulesugg,
                        $"SKOS concept '{topConceptSchemes.Key}' should not be a top concept of scheme '{scheme}', since it has a broader concept there"));
            }

            //The top concepts out of place go to the validator, which reports them under this rule
            return Task.FromResult(issues);
        }
    }
}