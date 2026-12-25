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
    /// Detects SKOS concepts of the same scheme linked by a mapping relation.
    /// </summary>
    internal static class SKOSSchemeMappingAnalysisRule
    {
        internal static readonly string rulename = nameof(SKOSEnums.SKOSValidatorRules.SchemeMappingAnalysis);
        internal const string rulesugg = "There should not be mapping relations between SKOS concepts of the same scheme";

        internal static Task<List<OWLIssue>> ExecuteRuleAsync(OWLKnowledgeContext knowledgeContext)
        {
            //The mappings inside a scheme, one issue per pair of concepts and scheme
            List<OWLIssue> issues = new List<OWLIssue>();

            //The concepts and the schemes they belong to, to find the pairs that a mapping has no reason to join
            HashSet<RDFResource> concepts = SKOSValidatorHelper.ReadConcepts(knowledgeContext);
            ILookup<RDFResource, RDFResource> conceptSchemes = SKOSValidatorHelper.ReadConceptSchemes(knowledgeContext);

            //The pairs met so far, from both sides: a mapping asserted with its symmetric or inverse half, as the helpers do, is one defect
            HashSet<string> mappedPairs = new HashSet<string>();
            foreach (OWLObjectPropertyAssertion mappingAsn in new[] { RDFVocabulary.SKOS.EXACT_MATCH, RDFVocabulary.SKOS.CLOSE_MATCH, RDFVocabulary.SKOS.BROAD_MATCH,
                                                                      RDFVocabulary.SKOS.NARROW_MATCH, RDFVocabulary.SKOS.RELATED_MATCH }
                         .SelectMany(property => knowledgeContext.GetObjectAssertions(new OWLObjectProperty(property))))
            {
                //The concepts the mapping joins, in the order it names them
                RDFResource leftConcept = mappingAsn.SourceIndividualExpression.GetIRI();
                RDFResource rightConcept = mappingAsn.TargetIndividualExpression.GetIRI();

                //A concept matching itself maps nothing: the reasoner writes such links from the symmetry and transitivity of skos:exactMatch
                if (leftConcept.Equals(rightConcept) || !concepts.Contains(leftConcept) || !concepts.Contains(rightConcept)
                     || !mappedPairs.Add($"{leftConcept} {rightConcept}") || !mappedPairs.Add($"{rightConcept} {leftConcept}"))
                    continue;

                //SKOS meant the mapping relations for concepts of different schemes, by convention only (section 10.6.1): a warning
                foreach (RDFResource scheme in conceptSchemes[leftConcept].Intersect(conceptSchemes[rightConcept]))
                    issues.Add(new OWLIssue(
                        OWLEnums.OWLIssueSeverity.Warning,
                        rulename,
                        rulesugg,
                        $"SKOS concepts '{leftConcept}' and '{rightConcept}' of scheme '{scheme}' should be linked by skos:broader, skos:narrower or skos:related instead of a mapping relation"));
            }

            //The mappings inside a scheme go to the validator, which reports them under this rule
            return Task.FromResult(issues);
        }
    }
}