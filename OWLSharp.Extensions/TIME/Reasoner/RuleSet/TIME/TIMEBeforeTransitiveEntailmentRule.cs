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

using System.Collections.Generic;
using System.Threading.Tasks;
using OWLSharp.Ontology;
using OWLSharp.Reasoner;
using RDFSharp.Model;

namespace OWLSharp.Extensions.TIME
{
    /// <summary>
    /// BEFORE(?I1,?I2) ^ BEFORE(?I2,?I3) -&gt; BEFORE(?I1,?I3)
    /// </summary>
    internal static class TIMEBeforeTransitiveEntailmentRule
    {
        internal static async Task<List<OWLInference>> ExecuteRuleAsync(OWLKnowledgeContext knowledgeContext)
        {
            //The new orderings of both relations of OWL-TIME that say "before"
            List<OWLInference> inferences = new List<OWLInference>();

            //time:before orders any two temporal entities, instants included
            inferences.AddRange(await TIMEReasonerHelper.ComposeRelationsAsync(knowledgeContext, nameof(TIMEBeforeTransitiveEntailmentRule),
                RDFVocabulary.TIME.BEFORE, RDFVocabulary.TIME.BEFORE, RDFVocabulary.TIME.BEFORE));

            //time:intervalBefore orders two proper intervals, as the Allen relation does
            inferences.AddRange(await TIMEReasonerHelper.ComposeRelationsAsync(knowledgeContext, nameof(TIMEBeforeTransitiveEntailmentRule),
                RDFVocabulary.TIME.INTERVAL_BEFORE, RDFVocabulary.TIME.INTERVAL_BEFORE, RDFVocabulary.TIME.INTERVAL_BEFORE));

            //The new orderings go to the reasoner, which merges them at the end of the round
            return inferences;
        }
    }
}
