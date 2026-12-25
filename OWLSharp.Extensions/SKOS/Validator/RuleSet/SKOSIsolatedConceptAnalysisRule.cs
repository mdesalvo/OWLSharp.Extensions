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
    /// Detects SKOS concepts that nothing ties to the rest of the vocabulary: no scheme, no collection, no other concept.
    /// </summary>
    internal static class SKOSIsolatedConceptAnalysisRule
    {
        internal static readonly string rulename = nameof(SKOSEnums.SKOSValidatorRules.IsolatedConceptAnalysis);
        internal const string rulesugg = "There should not be SKOS concepts outside of any scheme and collection which are not linked to other concepts";

        //The SKOS properties that tie a concept to the vocabulary, on whichever side of them it stands
        private static readonly RDFResource[] LinkingProperties =
        {
            RDFVocabulary.SKOS.IN_SCHEME, RDFVocabulary.SKOS.HAS_TOP_CONCEPT, RDFVocabulary.SKOS.TOP_CONCEPT_OF, RDFVocabulary.SKOS.MEMBER,
            RDFVocabulary.SKOS.SEMANTIC_RELATION, RDFVocabulary.SKOS.BROADER, RDFVocabulary.SKOS.NARROWER, RDFVocabulary.SKOS.RELATED,
            RDFVocabulary.SKOS.BROADER_TRANSITIVE, RDFVocabulary.SKOS.NARROWER_TRANSITIVE, RDFVocabulary.SKOS.MAPPING_RELATION,
            RDFVocabulary.SKOS.BROAD_MATCH, RDFVocabulary.SKOS.NARROW_MATCH, RDFVocabulary.SKOS.RELATED_MATCH,
            RDFVocabulary.SKOS.CLOSE_MATCH, RDFVocabulary.SKOS.EXACT_MATCH
        };

        internal static Task<List<OWLIssue>> ExecuteRuleAsync(OWLKnowledgeContext knowledgeContext)
        {
            //Every individual that a SKOS property ties to another one: a concept linked only to itself is still alone
            HashSet<RDFResource> linkedIndividuals = new HashSet<RDFResource>(
                LinkingProperties.SelectMany(property => knowledgeContext.GetObjectAssertions(new OWLObjectProperty(property)))
                    .Where(asn => !asn.SourceIndividualExpression.GetIRI().Equals(asn.TargetIndividualExpression.GetIRI()))
                    .SelectMany(asn => new[] { asn.SourceIndividualExpression.GetIRI(), asn.TargetIndividualExpression.GetIRI() }));

            //SKOS lets a concept stand on its own, though no walk through the vocabulary ever reaches it: a warning
            return Task.FromResult(SKOSValidatorHelper.ReadConceptsLeftOut(knowledgeContext, linkedIndividuals)
                .ConvertAll(concept => new OWLIssue(
                    OWLEnums.OWLIssueSeverity.Warning,
                    rulename,
                    rulesugg,
                    $"SKOS concept '{concept}' should be in a scheme, in a collection or linked to another concept")));
        }
    }
}