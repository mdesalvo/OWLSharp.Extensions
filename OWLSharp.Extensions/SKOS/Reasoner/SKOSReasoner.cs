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

#if !NET8_0_OR_GREATER
using Dasync.Collections;
#endif
using OWLSharp.Ontology;
using OWLSharp.Reasoner;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace OWLSharp.Extensions.SKOS
{
    /// <summary>
    /// Derives from the SKOS-XL labels of an ontology the plain SKOS labels they stand for, which OWL2 cannot state as axioms
    /// </summary>
    public sealed class SKOSReasoner
    {
        #region Properties
        /// <summary>
        /// A predefined reasoner including all available SKOS inference rules
        /// </summary>
        public static readonly SKOSReasoner Default = new SKOSReasoner {
            Rules = Enum.GetValues(typeof(SKOSEnums.SKOSReasonerRules)).Cast<SKOSEnums.SKOSReasonerRules>().ToList() };

        /// <summary>
        /// The set of rules to be applied by the reasoner
        /// </summary>
        public List<SKOSEnums.SKOSReasonerRules> Rules { get; internal set; } = new List<SKOSEnums.SKOSReasonerRules>();
        #endregion

        #region Methods
        /// <summary>
        /// Adds the given rule to the reasoner
        /// </summary>
        /// <returns>The reasoner itself</returns>
        public SKOSReasoner AddRule(SKOSEnums.SKOSReasonerRules rule)
        {
            Rules.Add(rule);
            return this;
        }

        /// <summary>
        /// Applies the reasoner on the given ontology, which receives the discovered inferences
        /// </summary>
        /// <returns>The list of discovered inferences</returns>
        public async Task<List<OWLInference>> ApplyToOntologyAsync(OWLOntology ontology)
        {
            List<OWLInference> inferences = new List<OWLInference>();

            if (ontology != null)
            {
                Rules = Rules.Distinct().ToList();

                #region Execute
                OWLEvents.RaiseInfo($"Launching SKOS reasoner on ontology '{ontology.IRI}'...");

                //Initialize inference registry
                Dictionary<string, List<OWLInference>> inferenceRegistry = new Dictionary<string, List<OWLInference>>(Rules.Count);
                Rules.ForEach(skosRule => inferenceRegistry.Add(skosRule.ToString(), null));

                //Execute SKOS reasoner rules
#if !NET8_0_OR_GREATER
                await Rules.ParallelForEachAsync(async (rule, _) =>
#else
                await Parallel.ForEachAsync(Rules, async (rule, _) =>
#endif
                {
                    OWLEvents.RaiseInfo($"Launching SKOS rule {rule}...");

                    //Each rule fills the registry slot named after it
                    switch (rule)
                    {
                        case SKOSEnums.SKOSReasonerRules.PreferredLabelEntailment:
                            inferenceRegistry[nameof(SKOSEnums.SKOSReasonerRules.PreferredLabelEntailment)] = await SKOSPreferredLabelEntailmentRule.ExecuteRuleAsync(ontology);
                            break;
                        case SKOSEnums.SKOSReasonerRules.AlternativeLabelEntailment:
                            inferenceRegistry[nameof(SKOSEnums.SKOSReasonerRules.AlternativeLabelEntailment)] = await SKOSAlternativeLabelEntailmentRule.ExecuteRuleAsync(ontology);
                            break;
                        case SKOSEnums.SKOSReasonerRules.HiddenLabelEntailment:
                            inferenceRegistry[nameof(SKOSEnums.SKOSReasonerRules.HiddenLabelEntailment)] = await SKOSHiddenLabelEntailmentRule.ExecuteRuleAsync(ontology);
                            break;
                    }

                    OWLEvents.RaiseInfo($"Completed SKOS rule {rule} => {inferenceRegistry[rule.ToString()].Count} new inferences");
                });

                //Collect inferences: 2 SKOS-XL labels of a concept with the same text give one plain label
                IEnumerable<OWLInference> emptyInferenceSet = Enumerable.Empty<OWLInference>();
                inferences.AddRange(inferenceRegistry.SelectMany(ir => ir.Value ?? emptyInferenceSet).Distinct());

                OWLEvents.RaiseInfo($"Completed SKOS reasoner on ontology {ontology.IRI} => {inferences.Count} unique inferences");
                #endregion

                //The labels enter the ontology, where searches and validator read them. No rule reads a plain label, so one round finds them all
                ontology.AnnotationAxioms.AddRange(inferences.Select(inf => (OWLAnnotationAxiom)inf.Axiom));
            }

            return inferences;
        }
        #endregion
    }
}