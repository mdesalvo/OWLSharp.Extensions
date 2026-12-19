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
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace OWLSharp.Extensions.GEO
{
    /// <summary>
    /// Detects the mistakes of GeoSPARQL ontologies in the geometries of the features and in the spatial relations between them
    /// </summary>
    public sealed class GEOValidator
    {
        #region Properties
        /// <summary>
        /// A predefined validator including all available GeoSPARQL validator rules
        /// </summary>
        public static readonly GEOValidator Default = new GEOValidator {
            Rules = Enum.GetValues(typeof(GEOEnums.GEOValidatorRules)).Cast<GEOEnums.GEOValidatorRules>().ToList() };

        /// <summary>
        /// The set of rules to be applied by the validator
        /// </summary>
        public List<GEOEnums.GEOValidatorRules> Rules { get; internal set; } = new List<GEOEnums.GEOValidatorRules>();
        #endregion

        #region Methods
        /// <summary>
        /// Adds the given rule to the validator
        /// </summary>
        /// <returns>The validator itself</returns>
        public GEOValidator AddRule(GEOEnums.GEOValidatorRules rule)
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
            //The issues of all the rules, in the order the rules were added
            List<OWLIssue> issues = new List<OWLIssue>();

            //Without an ontology there is no feature to validate
            if (ontology != null)
            {
                OWLEvents.RaiseInfo($"Launching GeoSPARQL validator on ontology '{ontology.IRI}'...");

                //A rule added twice would report its issues twice; each rule then owns one entry, so the parallel runs never write on the same one
                Rules = Rules.Distinct().ToList();
                Dictionary<string, List<OWLIssue>> issueRegistry = new Dictionary<string, List<OWLIssue>>(Rules.Count);
                Rules.ForEach(rule => issueRegistry.Add(rule.ToString(), null));

                //An axiom declared twice would be reported twice: the declarers of features do not check what the ontology already holds
                await ontology.DeduplicateAsync();

                //The rules share one reading of the assertions, indexed by property: each one looks up the few properties it checks
                OWLKnowledgeContext knowledgeContext = new OWLKnowledgeContext(ontology);

                //The rules only read the ontology, so none of them waits for another
#if !NET8_0_OR_GREATER
                await Rules.ParallelForEachAsync(async (rule, _) =>
#else
                await Parallel.ForEachAsync(Rules, async (rule, _) =>
#endif
                {
                    OWLEvents.RaiseInfo($"Launching GeoSPARQL rule {rule}...");

                    //Each value of the enum runs the rule of the same name: a value not listed here would leave its entry without issues
                    switch (rule)
                    {
                        case GEOEnums.GEOValidatorRules.DefaultGeometryAnalysis:
                            issueRegistry[nameof(GEOEnums.GEOValidatorRules.DefaultGeometryAnalysis)] = await GEODefaultGeometryAnalysisRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOValidatorRules.EgenhoferRelationAnalysis:
                            issueRegistry[nameof(GEOEnums.GEOValidatorRules.EgenhoferRelationAnalysis)] = await GEOEgenhoferRelationAnalysisRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOValidatorRules.GeometryMismatchAnalysis:
                            issueRegistry[nameof(GEOEnums.GEOValidatorRules.GeometryMismatchAnalysis)] = await GEOGeometryMismatchAnalysisRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOValidatorRules.GeometryRelationAnalysis:
                            issueRegistry[nameof(GEOEnums.GEOValidatorRules.GeometryRelationAnalysis)] = await GEOGeometryRelationAnalysisRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOValidatorRules.GeometrySerializationAnalysis:
                            issueRegistry[nameof(GEOEnums.GEOValidatorRules.GeometrySerializationAnalysis)] = await GEOGeometrySerializationAnalysisRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOValidatorRules.GeometryValidityAnalysis:
                            issueRegistry[nameof(GEOEnums.GEOValidatorRules.GeometryValidityAnalysis)] = await GEOGeometryValidityAnalysisRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOValidatorRules.RCC8RelationAnalysis:
                            issueRegistry[nameof(GEOEnums.GEOValidatorRules.RCC8RelationAnalysis)] = await GEORCC8RelationAnalysisRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                        case GEOEnums.GEOValidatorRules.SimpleFeaturesRelationAnalysis:
                            issueRegistry[nameof(GEOEnums.GEOValidatorRules.SimpleFeaturesRelationAnalysis)] = await GEOSimpleFeaturesRelationAnalysisRule.ExecuteRuleAsync(knowledgeContext);
                            break;
                    }

                    OWLEvents.RaiseInfo($"Completed GeoSPARQL rule {rule} => {issueRegistry[rule.ToString()].Count} issues");
                });

                //The issues come out rule by rule, whichever rule finished first
                issues.AddRange(issueRegistry.SelectMany(ir => ir.Value ?? Enumerable.Empty<OWLIssue>()));

                OWLEvents.RaiseInfo($"Completed GeoSPARQL validator on ontology '{ontology.IRI}' => {issues.Count} issues");
            }

            //An empty list tells that the enabled rules found nothing to adjust
            return issues;
        }
        #endregion
    }
}