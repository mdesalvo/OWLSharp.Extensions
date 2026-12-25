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
using OWLSharp.Reasoner;
using RDFSharp.Model;
using RDFSharp.Query;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace OWLSharp.Extensions.SKOS
{
    /// <summary>
    /// Derives the plain SKOS labels of the SKOS reasoner rules.
    /// </summary>
    internal static class SKOSReasonerHelper
    {
        /// <summary>
        /// Entails "?R plainProperty ?T" from "?R xlProperty ?L" and "?L skosxl:literalForm ?T".
        /// </summary>
        internal static async Task<List<OWLInference>> EntailPlainLabelsAsync(OWLOntology ontology, string ruleName, string ruleDescription,
            RDFResource xlProperty, RDFResource plainProperty)
        {
            //SKOS states this as a property chain ending on a literal (B.3.2), a form OWL2 has no axiom for
            SWRLRule swrlRule = new SWRLRule(
                new RDFPlainLiteral(ruleName),
                new RDFPlainLiteral(ruleDescription),
                new SWRLAntecedent
                {
                    //Any labelled resource counts, a collection or a scheme as well as a concept: SKOS-XL gives these properties no domain
                    Atoms = new List<SWRLAtom>
                    {
                        new SWRLObjectPropertyAtom(
                            new OWLObjectProperty(xlProperty),
                            new SWRLVariableArgument(new RDFVariable("?R")),
                            new SWRLVariableArgument(new RDFVariable("?L"))),
                        new SWRLDataPropertyAtom(
                            new OWLDataProperty(RDFVocabulary.SKOS.SKOSXL.LITERAL_FORM),
                            new SWRLVariableArgument(new RDFVariable("?L")),
                            new SWRLVariableArgument(new RDFVariable("?T")))
                    }
                },
                new SWRLConsequent
                {
                    Atoms = new List<SWRLAtom>
                    {
                        new SWRLAnnotationPropertyAtom(
                            new OWLAnnotationProperty(plainProperty),
                            new SWRLVariableArgument(new RDFVariable("?R")),
                            new SWRLVariableArgument(new RDFVariable("?T")))
                    }
                });

            //The plain labels the ontology already has, text and language: a vocabulary often keeps both forms of a label
            HashSet<string> plainLabels = new HashSet<string>(
                ontology.GetAnnotationAxiomsOfType<OWLAnnotationAssertion>()
                        .Where(asn => asn.AnnotationProperty.GetIRI().Equals(plainProperty) && asn.ValueLiteral != null)
                        .Select(asn => $"{asn.SubjectIRI} {asn.ValueLiteral.GetLiteral()}"));

            //The plain labels that the SKOS-XL ones of the ontology stand for
            List<OWLInference> inferences = await swrlRule.ApplyToOntologyAsync(ontology);

            //Only the labels the ontology does not have yet are entailed
            inferences.RemoveAll(inf => inf.Axiom is OWLAnnotationAssertion plainLabelAsn
                && plainLabels.Contains($"{plainLabelAsn.SubjectIRI} {plainLabelAsn.ValueLiteral.GetLiteral()}"));

            //The new labels go to the reasoner, which merges them at the end of the round
            return inferences;
        }
    }
}