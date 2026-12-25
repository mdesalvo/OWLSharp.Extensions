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
using System.Collections.Generic;
using System.Threading.Tasks;

namespace OWLSharp.Extensions.SKOS
{
    /// <summary>
    /// XLPREFLABEL(?R,?L) ^ LITERALFORM(?L,?T) -&gt; PREFLABEL(?R,?T)
    /// </summary>
    internal static class SKOSPreferredLabelEntailmentRule
    {
        internal static Task<List<OWLInference>> ExecuteRuleAsync(OWLOntology ontology)
            => SKOSReasonerHelper.EntailPlainLabelsAsync(ontology, nameof(SKOSPreferredLabelEntailmentRule), "XLPREFLABEL(?R,?L) ^ LITERALFORM(?L,?T) -> PREFLABEL(?R,?T)",
                RDFVocabulary.SKOS.SKOSXL.PREF_LABEL, RDFVocabulary.SKOS.PREF_LABEL);
    }
}