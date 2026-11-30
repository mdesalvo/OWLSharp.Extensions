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
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace OWLSharp.Extensions.SKOS
{
    /// <summary>
    /// Detects SKOS concepts having more than one preferred label in the same language (SKOS Reference, S14)
    /// </summary>
    internal static class SKOSPreferredLabelAnalysisRule
    {
        internal static readonly string rulename = nameof(SKOSEnums.SKOSValidatorRules.PreferredLabelAnalysis);
        internal const string rulesugg1 = "There should not be SKOS concepts having more than one occurrence of the same language tag in values of skos:prefLabel data annotations.";
        internal const string rulesugg2 = "There should not be SKOS concepts having more than one occurrence of the same language tag in values of skosxl:prefLabel data relations.";

        internal static Task<List<OWLIssue>> ExecuteRuleAsync(OWLOntology ontology)
        {
            List<OWLIssue> issues = new List<OWLIssue>();

            #region SKOS
            HashSet<string> conceptIRIs = new HashSet<string>(ontology.GetIndividualsOf(
                RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>()).Select(concept => concept.GetIRI().ToString()));

            //SKOS models the preferred labels of a concept as annotations carrying a language-tagged literal
            List<OWLAnnotationAssertion> prefLabelAsns = ontology.GetAnnotationAxiomsOfType<OWLAnnotationAssertion>()
                .Where(asn => asn.AnnotationProperty.GetIRI().Equals(RDFVocabulary.SKOS.PREF_LABEL)
                               && asn.ValueLiteral != null
                               && conceptIRIs.Contains(asn.SubjectIRI))
                .ToList();

            //One issue per concept and conflicting language, however many labels share that language
            foreach (IGrouping<string, OWLAnnotationAssertion> conceptPrefLabelAsns in prefLabelAsns.GroupBy(asn => asn.SubjectIRI))
            {
                //Language tags compare case-insensitively (BCP 47); untagged labels share the empty tag, so 2 of them clash too
                foreach (IGrouping<string, OWLAnnotationAssertion> languagePrefLabelAsns in conceptPrefLabelAsns.GroupBy(asn => asn.ValueLiteral.Language ?? string.Empty, StringComparer.OrdinalIgnoreCase))
                {
                    //The same text asserted twice is one value: only different texts in one language break S14
                    if (languagePrefLabelAsns.Select(asn => asn.ValueLiteral.Value).Distinct().Count() > 1)
                        issues.Add(new OWLIssue(
                            OWLEnums.OWLIssueSeverity.Error,
                            rulename,
                            rulesugg1,
                            $"SKOS concept '{conceptPrefLabelAsns.Key}' should be adjusted to not have more than one occurrence of the same language tag ({(languagePrefLabelAsns.Key.Length == 0 ? "no language tag" : languagePrefLabelAsns.Key)}) in skos:prefLabel values"));
                }
            }
            #endregion

            #region SKOS-XL
            //The skosxl:prefLabel relations, read as they are asserted: the ontology of the caller must come out of a validation unchanged
            List<OWLObjectPropertyAssertion> xlPrefLabelAsns = OWLAssertionAxiomHelper.SelectObjectAssertionsByOPEX(ontology.GetAssertionAxiomsOfType<OWLObjectPropertyAssertion>(), new OWLObjectProperty(RDFVocabulary.SKOS.SKOSXL.PREF_LABEL));

            //A SKOS-XL label holds its text and its language in skosxl:literalForm: indexed by label, every concept reaches its texts without scanning the others
            ILookup<string, OWLDataPropertyAssertion> literalFormAsnsByLabel = OWLAssertionAxiomHelper.SelectDataAssertionsByDPEX(ontology.GetAssertionAxiomsOfType<OWLDataPropertyAssertion>(), new OWLDataProperty(RDFVocabulary.SKOS.SKOSXL.LITERAL_FORM))
                .ToLookup(asn => asn.IndividualExpression.GetIRI().ToString());
 
            //One issue per concept and conflicting language, as for the plain labels
            //A relation asserted through the inverse of skosxl:prefLabel names the label first and the concept second
            foreach (IGrouping<string, OWLObjectPropertyAssertion> conceptXLPrefLabelAsns in xlPrefLabelAsns
                         .GroupBy(asn => (asn.ObjectPropertyExpression is OWLObjectInverseOf ? asn.TargetIndividualExpression : asn.SourceIndividualExpression).GetIRI().ToString())
                         .Where(conceptGroup => conceptIRIs.Contains(conceptGroup.Key)))
            {
                //The texts of the preferred labels of this concept, each one still bound to its label
                List<OWLDataPropertyAssertion> conceptLiteralFormAsns = conceptXLPrefLabelAsns
                    .SelectMany(xlPrefLabelAsn => literalFormAsnsByLabel[(xlPrefLabelAsn.ObjectPropertyExpression is OWLObjectInverseOf ? xlPrefLabelAsn.SourceIndividualExpression : xlPrefLabelAsn.TargetIndividualExpression).GetIRI().ToString()])
                    .ToList();

                //Language tags compare case-insensitively (BCP 47), the untagged texts sharing the empty tag
                foreach (IGrouping<string, OWLDataPropertyAssertion> languageLiteralFormAsns in conceptLiteralFormAsns.GroupBy(asn => asn.Literal.Language ?? string.Empty, StringComparer.OrdinalIgnoreCase))
                {
                    //S55 turns each label into a skos:prefLabel, so 2 labels with different texts in one language break S14.
                    //2 texts of a single label are the business of LiteralFormAnalysis; with 2 labels and 2 texts some pair differs in both
                    if (languageLiteralFormAsns.Select(asn => asn.IndividualExpression.GetIRI().ToString()).Distinct().Count() > 1
                         && languageLiteralFormAsns.Select(asn => asn.Literal.Value).Distinct().Count() > 1)
                        issues.Add(new OWLIssue(
                            OWLEnums.OWLIssueSeverity.Error,
                            rulename,
                            rulesugg2,
                            $"SKOS concept '{conceptXLPrefLabelAsns.Key}' should be adjusted to not have more than one occurrence of the same language tag ({(languageLiteralFormAsns.Key.Length == 0 ? "no language tag" : languageLiteralFormAsns.Key)}) in skosxl:prefLabel values"));
                }
            }
            #endregion

            return Task.FromResult(issues);
        }
    }
}