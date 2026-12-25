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

namespace OWLSharp.Extensions.SKOS
{
    /// <summary>
    /// SKOSEnums represents a collector for all the enumerations used by the "OWLSharp.Extensions.SKOS" namespace
    /// </summary>
    public static class SKOSEnums
    {
        /// <summary>
        /// SKOSValidatorRules represents an enumeration for supported SKOS/SKOS-XL validator rules
        /// </summary>
        public enum SKOSValidatorRules
        {
            /// <summary>
            /// Concepts should not assume the same value for alternative labels and preferred/hidden labels (SKOS, SKOS-XL)
            /// </summary>
            AlternativeLabelAnalysis = 1,
            /// <summary>
            /// Concepts should not assume the same value for hidden labels and preferred/alternative labels (SKOS, SKOS-XL)
            /// </summary>
            HiddenLabelAnalysis = 2,
            /// <summary>
            /// Concepts should not have more than one preferred label per language tag (SKOS S14, SKOS-XL)
            /// </summary>
            PreferredLabelAnalysis = 3,
            /// <summary>
            /// Concepts should not assume the same value for notations under the same schema (SKOS)
            /// </summary>
            NotationAnalysis = 4,
            /// <summary>
            /// Concepts should not clash hierarchical relations with associative or mapping relations (SKOS)
            /// </summary>
            BroaderConceptAnalysis = 5,
            /// <summary>
            /// Concepts should not clash hierarchical relations with associative or mapping relations (SKOS)
            /// </summary>
            NarrowerConceptAnalysis = 6,
            /// <summary>
            /// Concepts should not clash mapping relations with associative relations or skos:exactMatch with skos:broadMatch/skos:narrowMatch (SKOS S46)
            /// </summary>
            CloseOrExactMatchConceptAnalysis = 7,
            /// <summary>
            /// Concepts should not clash associative relations with hierarchical or mapping relations (SKOS)
            /// </summary>
            RelatedConceptAnalysis = 8,
            /// <summary>
            /// Labels should not assume more than one literal form (SKOS-XL)
            /// </summary>
            LiteralFormAnalysis = 9,
            /// <summary>
            /// Concepts should not have cyclic hierarchical relations (e.g., A broader B and B broader A)
            /// </summary>
            HierarchyCycleAnalysis = 10,
            /// <summary>
            /// Concepts should have at least one preferred label (SKOS, SKOS-XL)
            /// </summary>
            MissingPreferredLabelAnalysis = 11,
            /// <summary>
            /// Concepts should be in a scheme, in a collection or linked to another concept (SKOS)
            /// </summary>
            IsolatedConceptAnalysis = 12,
            /// <summary>
            /// Top concepts of a scheme should not have a broader concept in the same scheme (SKOS, section 4.6.3)
            /// </summary>
            TopConceptAnalysis = 13,
            /// <summary>
            /// Concepts of the same scheme should not be linked by mapping relations (SKOS, section 10.6.1)
            /// </summary>
            SchemeMappingAnalysis = 14
        }

        /// <summary>
        /// SKOSReasonerRules represents an enumeration for supported SKOS-XL reasoner rules
        /// </summary>
        public enum SKOSReasonerRules
        {
            /// <summary>
            /// skosxl:prefLabel(?R,?L) ^ skosxl:literalForm(?L,?T) -&gt; skos:prefLabel(?R,?T) (SKOS-XL S55)
            /// </summary>
            PreferredLabelEntailment = 1,
            /// <summary>
            /// skosxl:altLabel(?R,?L) ^ skosxl:literalForm(?L,?T) -&gt; skos:altLabel(?R,?T) (SKOS-XL S56)
            /// </summary>
            AlternativeLabelEntailment = 2,
            /// <summary>
            /// skosxl:hiddenLabel(?R,?L) ^ skosxl:literalForm(?L,?T) -&gt; skos:hiddenLabel(?R,?T) (SKOS-XL S57)
            /// </summary>
            HiddenLabelEntailment = 3
        }

        /// <summary>
        /// SKOSMappingRelation represents an enumeration for supported SKOS mapping relations between concepts of different schemes
        /// </summary>
        public enum SKOSMappingRelation
        {
            /// <summary>
            /// States that the mapped concepts can be used interchangeably across schemes (skos:exactMatch)
            /// </summary>
            ExactMatch = 1,
            /// <summary>
            /// States that the mapped concepts are sufficiently similar to be used interchangeably in some applications (skos:closeMatch)
            /// </summary>
            CloseMatch = 2,
            /// <summary>
            /// States that the right concept, of another scheme, has a broader meaning than the left concept (skos:broadMatch)
            /// </summary>
            BroadMatch = 3,
            /// <summary>
            /// States that the right concept, of another scheme, has a narrower meaning than the left concept (skos:narrowMatch)
            /// </summary>
            NarrowMatch = 4,
            /// <summary>
            /// States that the mapped concepts are associatively related in another scheme (skos:relatedMatch)
            /// </summary>
            RelatedMatch = 5
        }
    }
}