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
    /// Detects SKOS concepts without a preferred label, plain or SKOS-XL.
    /// </summary>
    internal static class SKOSMissingPreferredLabelAnalysisRule
    {
        internal static readonly string rulename = nameof(SKOSEnums.SKOSValidatorRules.MissingPreferredLabelAnalysis);
        internal const string rulesugg = "There should not be SKOS concepts without a preferred label (skos:prefLabel or skosxl:prefLabel)";

        internal static Task<List<OWLIssue>> ExecuteRuleAsync(OWLKnowledgeContext knowledgeContext)
        {
            //The resources with a plain preferred label, in whatever language
            HashSet<RDFResource> labelledResources = new HashSet<RDFResource>(
                knowledgeContext.Ontology.GetAnnotationAxiomsOfType<OWLAnnotationAssertion>()
                    .Where(asn => asn.AnnotationProperty.GetIRI().Equals(RDFVocabulary.SKOS.PREF_LABEL) && asn.ValueLiteral != null)
                    .Select(asn => new RDFResource(asn.SubjectIRI)));

            //A SKOS-XL label names its concept only through its literal form: without one there is no text to show
            HashSet<RDFResource> xlLabelsWithText = new HashSet<RDFResource>(
                knowledgeContext.GetDataAssertions(new OWLDataProperty(RDFVocabulary.SKOS.SKOSXL.LITERAL_FORM)).Select(asn => asn.IndividualExpression.GetIRI()));
            labelledResources.UnionWith(
                knowledgeContext.GetObjectAssertions(new OWLObjectProperty(RDFVocabulary.SKOS.SKOSXL.PREF_LABEL))
                    .Where(asn => xlLabelsWithText.Contains(asn.TargetIndividualExpression.GetIRI()))
                    .Select(asn => asn.SourceIndividualExpression.GetIRI()));

            //SKOS lets a concept go without a preferred label (section 5.6.4), though an application has nothing to show for it: a warning
            return Task.FromResult(SKOSValidatorHelper.ReadConceptsLeftOut(knowledgeContext, labelledResources)
                .ConvertAll(concept => new OWLIssue(
                    OWLEnums.OWLIssueSeverity.Warning,
                    rulename,
                    rulesugg,
                    $"SKOS concept '{concept}' should be given a preferred label")));
        }
    }
}