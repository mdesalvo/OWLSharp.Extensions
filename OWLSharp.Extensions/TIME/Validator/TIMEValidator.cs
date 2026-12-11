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
using OWLSharp.Validator;
using RDFSharp.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace OWLSharp.Extensions.TIME
{
    /// <summary>
    /// Provides validation capabilities for OWL-TIME ontologies and temporal entities, ensuring structural integrity,
    /// semantic consistency and compliance with temporal specifications including proper TRS configurations,
    /// coordinate validity, interval boundaries, and temporal relationship constraints
    /// </summary>
    public sealed class TIMEValidator
    {
        #region Properties
        internal static readonly RDFResource ViolationIRI = new RDFResource("urn:owlsharp:swrl:hasViolations");

        /// <summary>
        /// A predefined validator including all available OWL-TIME validator rules
        /// </summary>
        public static readonly TIMEValidator Default = new TIMEValidator {
            Rules = Enum.GetValues(typeof(TIMEEnums.TIMEValidatorRules)).Cast<TIMEEnums.TIMEValidatorRules>().ToList() };

        /// <summary>
        /// The set of rules to be applied by the validator
        /// </summary>
        public List<TIMEEnums.TIMEValidatorRules> Rules { get; internal set; } = new List<TIMEEnums.TIMEValidatorRules>();
        #endregion

        #region Methods
        /// <summary>
        /// Adds the given rule to the validator
        /// </summary>
        /// <returns>The validator itself</returns>
        public TIMEValidator AddRule(TIMEEnums.TIMEValidatorRules rule)
        {
            Rules.Add(rule);
            return this;
        }

        /// <summary>
        /// Applies the validator on the given ontology
        /// </summary>
        /// <returns>The list of detected issues</returns>
        public async Task<List<OWLIssue>> ApplyToOntologyAsync(OWLOntology ontology)
        {
            List<OWLIssue> issues = new List<OWLIssue>();

            if (ontology != null)
            {
                OWLEvents.RaiseInfo($"Launching OWL-TIME validator on ontology '{ontology.IRI}'...");

                //Initialize issue registry
                Dictionary<string, List<OWLIssue>> issueRegistry = new Dictionary<string, List<OWLIssue>>(Rules.Count);
                Rules = Rules.Distinct().ToList();
                Rules.ForEach(rule => issueRegistry.Add(rule.ToString(), null));

                //The rules share one reading of the assertions, indexed by property: each one looks up the few relations it compares
                OWLKnowledgeContext knowledgeContext = new OWLKnowledgeContext(ontology);

                //Execute validator rules
#if !NET8_0_OR_GREATER
                await Rules.ParallelForEachAsync(async (rule, _) =>
#else
                await Parallel.ForEachAsync(Rules, async (rule, _) =>
#endif
                {
                    OWLEvents.RaiseInfo($"Launching OWL-TIME rule {rule}...");

                    switch (rule)
                    {
                        case TIMEEnums.TIMEValidatorRules.InstantAfterAnalysis:
                            issueRegistry[nameof(TIMEEnums.TIMEValidatorRules.InstantAfterAnalysis)] = await TIMEInstantAfterAnalysisRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case TIMEEnums.TIMEValidatorRules.InstantBeforeAnalysis:
                            issueRegistry[nameof(TIMEEnums.TIMEValidatorRules.InstantBeforeAnalysis)] = await TIMEInstantBeforeAnalysisRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case TIMEEnums.TIMEValidatorRules.IntervalAfterAnalysis:
                            issueRegistry[nameof(TIMEEnums.TIMEValidatorRules.IntervalAfterAnalysis)] = await TIMEIntervalAfterAnalysisRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case TIMEEnums.TIMEValidatorRules.IntervalBeforeAnalysis:
                            issueRegistry[nameof(TIMEEnums.TIMEValidatorRules.IntervalBeforeAnalysis)] = await TIMEIntervalBeforeAnalysisRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case TIMEEnums.TIMEValidatorRules.IntervalContainsAnalysis:
                            issueRegistry[nameof(TIMEEnums.TIMEValidatorRules.IntervalContainsAnalysis)] = await TIMEIntervalContainsAnalysisRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case TIMEEnums.TIMEValidatorRules.IntervalDisjointAnalysis:
                            issueRegistry[nameof(TIMEEnums.TIMEValidatorRules.IntervalDisjointAnalysis)] = await TIMEIntervalDisjointAnalysisRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case TIMEEnums.TIMEValidatorRules.IntervalDuringAnalysis:
                            issueRegistry[nameof(TIMEEnums.TIMEValidatorRules.IntervalDuringAnalysis)] = await TIMEIntervalDuringAnalysisRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case TIMEEnums.TIMEValidatorRules.IntervalEqualsAnalysis:
                            issueRegistry[nameof(TIMEEnums.TIMEValidatorRules.IntervalEqualsAnalysis)] = await TIMEIntervalEqualsAnalysisRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case TIMEEnums.TIMEValidatorRules.IntervalFinishesAnalysis:
                            issueRegistry[nameof(TIMEEnums.TIMEValidatorRules.IntervalFinishesAnalysis)] = await TIMEIntervalFinishesAnalysisRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case TIMEEnums.TIMEValidatorRules.IntervalFinishedByAnalysis:
                            issueRegistry[nameof(TIMEEnums.TIMEValidatorRules.IntervalFinishedByAnalysis)] = await TIMEIntervalFinishedByAnalysisRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case TIMEEnums.TIMEValidatorRules.IntervalHasInsideAnalysis:
                            issueRegistry[nameof(TIMEEnums.TIMEValidatorRules.IntervalHasInsideAnalysis)] = await TIMEIntervalHasInsideAnalysisRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case TIMEEnums.TIMEValidatorRules.IntervalInAnalysis:
                            issueRegistry[nameof(TIMEEnums.TIMEValidatorRules.IntervalInAnalysis)] = await TIMEIntervalInAnalysisRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case TIMEEnums.TIMEValidatorRules.IntervalMeetsAnalysis:
                            issueRegistry[nameof(TIMEEnums.TIMEValidatorRules.IntervalMeetsAnalysis)] = await TIMEIntervalMeetsAnalysisRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case TIMEEnums.TIMEValidatorRules.IntervalMetByAnalysis:
                            issueRegistry[nameof(TIMEEnums.TIMEValidatorRules.IntervalMetByAnalysis)] = await TIMEIntervalMetByAnalysisRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case TIMEEnums.TIMEValidatorRules.IntervalNotDisjointAnalysis:
                            issueRegistry[nameof(TIMEEnums.TIMEValidatorRules.IntervalNotDisjointAnalysis)] = await TIMEIntervalNotDisjointAnalysisRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case TIMEEnums.TIMEValidatorRules.IntervalOverlapsAnalysis:
                            issueRegistry[nameof(TIMEEnums.TIMEValidatorRules.IntervalOverlapsAnalysis)] = await TIMEIntervalOverlapsAnalysisRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case TIMEEnums.TIMEValidatorRules.IntervalOverlappedByAnalysis:
                            issueRegistry[nameof(TIMEEnums.TIMEValidatorRules.IntervalOverlappedByAnalysis)] = await TIMEIntervalOverlappedByAnalysisRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case TIMEEnums.TIMEValidatorRules.IntervalStartsAnalysis:
                            issueRegistry[nameof(TIMEEnums.TIMEValidatorRules.IntervalStartsAnalysis)] = await TIMEIntervalStartsAnalysisRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case TIMEEnums.TIMEValidatorRules.IntervalStartedByAnalysis:
                            issueRegistry[nameof(TIMEEnums.TIMEValidatorRules.IntervalStartedByAnalysis)] = await TIMEIntervalStartedByAnalysisRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                    }

                    OWLEvents.RaiseInfo($"Completed OWL-TIME rule {rule} => {issueRegistry[rule.ToString()].Count} issues");
                });

                //Process issues
                issues.AddRange(issueRegistry.SelectMany(ir => ir.Value ?? Enumerable.Empty<OWLIssue>()));

                OWLEvents.RaiseInfo($"Completed OWL-TIME validator on ontology {ontology.IRI} => {issues.Count} issues");
            }

            return issues;
        }
        #endregion
    }
}