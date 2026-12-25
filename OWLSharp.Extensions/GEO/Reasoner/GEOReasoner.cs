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

namespace OWLSharp.Extensions.GEO
{
    /// <summary>
    /// Derives the RCC8 relations between features that follow from the ones the ontology asserts, by inverse, symmetry and composition
    /// </summary>
    public sealed class GEOReasoner
    {
        #region Properties
        /// <summary>
        /// A predefined reasoner including all available GeoSPARQL inference rules
        /// </summary>
        public static readonly GEOReasoner Default = new GEOReasoner {
            Rules = Enum.GetValues(typeof(GEOEnums.GEOReasonerRules)).Cast<GEOEnums.GEOReasonerRules>().ToList() };

        /// <summary>
        /// The set of rules to be applied by the reasoner
        /// </summary>
        public List<GEOEnums.GEOReasonerRules> Rules { get; internal set; } = new List<GEOEnums.GEOReasonerRules>();
        #endregion

        #region Methods
        /// <summary>
        /// Adds the given rule to the reasoner
        /// </summary>
        /// <returns>The reasoner itself</returns>
        public GEOReasoner AddRule(GEOEnums.GEOReasonerRules rule)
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
                OWLEvents.RaiseInfo($"Launching GeoSPARQL reasoner on ontology '{ontology.IRI}'...");

                //Initialize inference registry
                Dictionary<string, List<OWLInference>> inferenceRegistry = new Dictionary<string, List<OWLInference>>(Rules.Count);
                Rules.ForEach(geoRule => inferenceRegistry.Add(geoRule.ToString(), null));

                //The rules of this round share one reading of the assertions, indexed by property: the next round, if any,
                //reads the ontology anew with the inferences of this one merged in
                OWLKnowledgeContext knowledgeContext = new OWLKnowledgeContext(ontology);

                //Execute GeoSPARQL reasoner rules
#if !NET8_0_OR_GREATER
                await Rules.ParallelForEachAsync(async (rule, _) =>
#else
                await Parallel.ForEachAsync(Rules, async (rule, _) =>
#endif
                {
                    OWLEvents.RaiseInfo($"Launching GeoSPARQL rule {rule}...");

                    //Each rule fills the registry slot named after it
                    switch (rule)
                    {
                        case GEOEnums.GEOReasonerRules.DcEqEntailment:
                            inferenceRegistry[nameof(GEOEnums.GEOReasonerRules.DcEqEntailment)] = await GEODcEqEntailmentRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOReasonerRules.DcNtppiEntailment:
                            inferenceRegistry[nameof(GEOEnums.GEOReasonerRules.DcNtppiEntailment)] = await GEODcNtppiEntailmentRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOReasonerRules.DcSymmetryEntailment:
                            inferenceRegistry[nameof(GEOEnums.GEOReasonerRules.DcSymmetryEntailment)] = await GEODcSymmetryEntailmentRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOReasonerRules.DcTppiEntailment:
                            inferenceRegistry[nameof(GEOEnums.GEOReasonerRules.DcTppiEntailment)] = await GEODcTppiEntailmentRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOReasonerRules.EcEqEntailment:
                            inferenceRegistry[nameof(GEOEnums.GEOReasonerRules.EcEqEntailment)] = await GEOEcEqEntailmentRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOReasonerRules.EcNtppiEntailment:
                            inferenceRegistry[nameof(GEOEnums.GEOReasonerRules.EcNtppiEntailment)] = await GEOEcNtppiEntailmentRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOReasonerRules.EcSymmetryEntailment:
                            inferenceRegistry[nameof(GEOEnums.GEOReasonerRules.EcSymmetryEntailment)] = await GEOEcSymmetryEntailmentRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOReasonerRules.EqDcEntailment:
                            inferenceRegistry[nameof(GEOEnums.GEOReasonerRules.EqDcEntailment)] = await GEOEqDcEntailmentRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOReasonerRules.EqEcEntailment:
                            inferenceRegistry[nameof(GEOEnums.GEOReasonerRules.EqEcEntailment)] = await GEOEqEcEntailmentRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOReasonerRules.EqEqEntailment:
                            inferenceRegistry[nameof(GEOEnums.GEOReasonerRules.EqEqEntailment)] = await GEOEqEqEntailmentRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOReasonerRules.EqNtppEntailment:
                            inferenceRegistry[nameof(GEOEnums.GEOReasonerRules.EqNtppEntailment)] = await GEOEqNtppEntailmentRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOReasonerRules.EqNtppiEntailment:
                            inferenceRegistry[nameof(GEOEnums.GEOReasonerRules.EqNtppiEntailment)] = await GEOEqNtppiEntailmentRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOReasonerRules.EqPoEntailment:
                            inferenceRegistry[nameof(GEOEnums.GEOReasonerRules.EqPoEntailment)] = await GEOEqPoEntailmentRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOReasonerRules.EqSymmetryEntailment:
                            inferenceRegistry[nameof(GEOEnums.GEOReasonerRules.EqSymmetryEntailment)] = await GEOEqSymmetryEntailmentRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOReasonerRules.EqTppEntailment:
                            inferenceRegistry[nameof(GEOEnums.GEOReasonerRules.EqTppEntailment)] = await GEOEqTppEntailmentRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOReasonerRules.EqTppiEntailment:
                            inferenceRegistry[nameof(GEOEnums.GEOReasonerRules.EqTppiEntailment)] = await GEOEqTppiEntailmentRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOReasonerRules.NtppDcEntailment:
                            inferenceRegistry[nameof(GEOEnums.GEOReasonerRules.NtppDcEntailment)] = await GEONtppDcEntailmentRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOReasonerRules.NtppEcEntailment:
                            inferenceRegistry[nameof(GEOEnums.GEOReasonerRules.NtppEcEntailment)] = await GEONtppEcEntailmentRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOReasonerRules.NtppEqEntailment:
                            inferenceRegistry[nameof(GEOEnums.GEOReasonerRules.NtppEqEntailment)] = await GEONtppEqEntailmentRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOReasonerRules.NtppInverseEntailment:
                            inferenceRegistry[nameof(GEOEnums.GEOReasonerRules.NtppInverseEntailment)] = await GEONtppInverseEntailmentRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOReasonerRules.NtppNtppEntailment:
                            inferenceRegistry[nameof(GEOEnums.GEOReasonerRules.NtppNtppEntailment)] = await GEONtppNtppEntailmentRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOReasonerRules.NtppTppEntailment:
                            inferenceRegistry[nameof(GEOEnums.GEOReasonerRules.NtppTppEntailment)] = await GEONtppTppEntailmentRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOReasonerRules.NtppiEqEntailment:
                            inferenceRegistry[nameof(GEOEnums.GEOReasonerRules.NtppiEqEntailment)] = await GEONtppiEqEntailmentRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOReasonerRules.NtppiInverseEntailment:
                            inferenceRegistry[nameof(GEOEnums.GEOReasonerRules.NtppiInverseEntailment)] = await GEONtppiInverseEntailmentRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOReasonerRules.NtppiNtppiEntailment:
                            inferenceRegistry[nameof(GEOEnums.GEOReasonerRules.NtppiNtppiEntailment)] = await GEONtppiNtppiEntailmentRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOReasonerRules.NtppiTppiEntailment:
                            inferenceRegistry[nameof(GEOEnums.GEOReasonerRules.NtppiTppiEntailment)] = await GEONtppiTppiEntailmentRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOReasonerRules.PoEqEntailment:
                            inferenceRegistry[nameof(GEOEnums.GEOReasonerRules.PoEqEntailment)] = await GEOPoEqEntailmentRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOReasonerRules.PoSymmetryEntailment:
                            inferenceRegistry[nameof(GEOEnums.GEOReasonerRules.PoSymmetryEntailment)] = await GEOPoSymmetryEntailmentRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOReasonerRules.TppDcEntailment:
                            inferenceRegistry[nameof(GEOEnums.GEOReasonerRules.TppDcEntailment)] = await GEOTppDcEntailmentRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOReasonerRules.TppEqEntailment:
                            inferenceRegistry[nameof(GEOEnums.GEOReasonerRules.TppEqEntailment)] = await GEOTppEqEntailmentRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOReasonerRules.TppInverseEntailment:
                            inferenceRegistry[nameof(GEOEnums.GEOReasonerRules.TppInverseEntailment)] = await GEOTppInverseEntailmentRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOReasonerRules.TppNtppEntailment:
                            inferenceRegistry[nameof(GEOEnums.GEOReasonerRules.TppNtppEntailment)] = await GEOTppNtppEntailmentRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOReasonerRules.TppiEqEntailment:
                            inferenceRegistry[nameof(GEOEnums.GEOReasonerRules.TppiEqEntailment)] = await GEOTppiEqEntailmentRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOReasonerRules.TppiInverseEntailment:
                            inferenceRegistry[nameof(GEOEnums.GEOReasonerRules.TppiInverseEntailment)] = await GEOTppiInverseEntailmentRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOReasonerRules.TppiNtppiEntailment:
                            inferenceRegistry[nameof(GEOEnums.GEOReasonerRules.TppiNtppiEntailment)] = await GEOTppiNtppiEntailmentRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                    }

                    OWLEvents.RaiseInfo($"Completed GeoSPARQL rule {rule} => {inferenceRegistry[rule.ToString()].Count} new inferences");
                });

                //Collect inferences: each rule gives only what the ontology does not assert yet, but more rules may reach the same pair
                IEnumerable<OWLInference> emptyInferenceSet = Enumerable.Empty<OWLInference>();
                inferences.AddRange(inferenceRegistry.SelectMany(ir => ir.Value ?? emptyInferenceSet).Distinct());

                OWLEvents.RaiseInfo($"Completed GeoSPARQL reasoner on ontology {ontology.IRI} => {inferences.Count} unique inferences");
                #endregion

                #region Merge
                if (inferences.Count > 0)
                {
                    OWLEvents.RaiseInfo("Merging GeoSPARQL inferences...");

                    //The relations entailed are new to the ontology and distinct: the ontology gets them as assertions, whether or not another round follows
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