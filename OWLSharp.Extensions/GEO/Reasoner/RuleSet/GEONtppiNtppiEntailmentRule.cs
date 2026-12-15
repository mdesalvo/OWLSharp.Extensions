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

namespace OWLSharp.Extensions.GEO
{
    /// <summary>
    /// RCC8NTPPI(?F1,?F2) ^ RCC8NTPPI(?F2,?F3) -&gt; RCC8NTPPI(?F1,?F3)
    /// </summary>
    internal static class GEONtppiNtppiEntailmentRule
    {
        internal static Task<List<OWLInference>> ExecuteRuleAsync(OWLKnowledgeContext knowledgeContext)
            => GEOReasonerHelper.ComposeRelationsAsync(knowledgeContext, nameof(GEONtppiNtppiEntailmentRule),
                RDFVocabulary.GEOSPARQL.RCC8NTPPI, RDFVocabulary.GEOSPARQL.RCC8NTPPI, RDFVocabulary.GEOSPARQL.RCC8NTPPI);
    }
}