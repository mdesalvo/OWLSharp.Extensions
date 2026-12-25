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

namespace OWLSharp.Extensions.TIME
{
    /// <summary>
    /// Derives from the eras of THORS ordinal reference systems what neither THORS nor OWL-TIME can state as OWL axioms
    /// </summary>
    public sealed class THORSReasoner
    {
        #region Properties
        /// <summary>
        /// A predefined reasoner including all available THORS inference rules
        /// </summary>
        public static readonly THORSReasoner Default = new THORSReasoner {
            Rules = Enum.GetValues(typeof(TIMEEnums.THORSReasonerRules)).Cast<TIMEEnums.THORSReasonerRules>().ToList() };

        /// <summary>
        /// The set of rules to be applied by the reasoner
        /// </summary>
        public List<TIMEEnums.THORSReasonerRules> Rules { get; internal set; } = new List<TIMEEnums.THORSReasonerRules>();
        #endregion

        #region Methods
        /// <summary>
        /// Adds the given rule to the reasoner
        /// </summary>
        /// <returns>The reasoner itself</returns>
        public THORSReasoner AddRule(TIMEEnums.THORSReasonerRules rule)
        {
            Rules.Add(rule);
            return this;
        }

        /// <summary>
        /// Applies the reasoner on the given ontology, using the eventually specified options
        /// </summary>
        /// <returns>The list of discovered inferences</returns>
        public async Task<List<OWLInference>> ApplyToOntologyAsync(OWLOntology ontology, OWLReasonerOptions reasonerOptions=null)
        {
            List<OWLInference> inferences = new List<OWLInference>();

            if (ontology != null)
            {
                if (reasonerOptions == null)
                    reasonerOptions = new OWLReasonerOptions();
                Rules = Rules.Distinct().ToList();

                #region Execute
                OWLEvents.RaiseInfo($"Launching THORS reasoner on ontology '{ontology.IRI}'...");

                //Initialize inference registry
                Dictionary<string, List<OWLInference>> inferenceRegistry = new Dictionary<string, List<OWLInference>>(Rules.Count);
                Rules.ForEach(thorsRule => inferenceRegistry.Add(thorsRule.ToString(), null));

                //The rules of this round share one reading of the assertions, indexed by property: the next round, if any,
                //reads the ontology anew with the inferences of this one merged in
                OWLKnowledgeContext knowledgeContext = new OWLKnowledgeContext(ontology);

                //Execute THORS reasoner rules
#if !NET8_0_OR_GREATER
                await Rules.ParallelForEachAsync(async (rule, _) =>
#else
                await Parallel.ForEachAsync(Rules, async (rule, _) =>
#endif
                {
                    OWLEvents.RaiseInfo($"Launching THORS rule {rule}...");

                    //Each rule fills the registry slot named after it
                    switch (rule)
                    {
                        case TIMEEnums.THORSReasonerRules.EraBoundaryBeforeEntailment:
                            inferenceRegistry[nameof(TIMEEnums.THORSReasonerRules.EraBoundaryBeforeEntailment)] = await THORSEraBoundaryBeforeEntailmentRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                    }

                    OWLEvents.RaiseInfo($"Completed THORS rule {rule} => {inferenceRegistry[rule.ToString()].Count} new inferences");
                });

                //Collect inferences: each rule gives only what the ontology does not assert yet, but more rules may reach the same pair
                IEnumerable<OWLInference> emptyInferenceSet = Enumerable.Empty<OWLInference>();
                inferences.AddRange(inferenceRegistry.SelectMany(ir => ir.Value ?? emptyInferenceSet).Distinct());

                OWLEvents.RaiseInfo($"Completed THORS reasoner on ontology {ontology.IRI} => {inferences.Count} unique inferences");
                #endregion

                #region Merge
                if (inferences.Count > 0)
                {
                    OWLEvents.RaiseInfo("Merging THORS inferences...");

                    //The orderings entailed are new to the ontology and distinct: the ontology gets them as assertions, whether or not another round follows
                    ontology.AssertionAxioms.AddRange(inferences.Select(inf => (OWLAssertionAxiom)inf.Axiom));

                    //They may entail others in turn: the next round reads them, until one finds nothing new
                    if (reasonerOptions.EnableIterativeReasoning)
                    {
                        reasonerOptions.CurrentIteration = 1;
                        inferences.AddRange(await ApplyToOntologyAsync(ontology, reasonerOptions));
                    }
                }
                #endregion
            }

            return inferences;
        }
        #endregion
    }
}