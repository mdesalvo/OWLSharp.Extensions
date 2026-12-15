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
using System.Linq;
using System.Threading.Tasks;
using OWLSharp.Ontology;
using OWLSharp.Reasoner;
using RDFSharp.Model;
using RDFSharp.Query;

namespace OWLSharp.Extensions.TIME
{
    /// <summary>
    /// ERA(?E) ^ NEXTERA(?B1,?E) ^ PREVIOUSERA(?B2,?E) -&gt; BEFORE(?B1,?B2)
    /// </summary>
    internal static class THORSEraBoundaryBeforeEntailmentRule
    {
        internal static async Task<List<OWLInference>> ExecuteRuleAsync(OWLKnowledgeContext knowledgeContext)
        {
            //An era is a proper interval: the boundary it begins at comes before the boundary it ends at
            SWRLRule swrlRule = new SWRLRule(
                new RDFPlainLiteral(nameof(THORSEraBoundaryBeforeEntailmentRule)),
                new RDFPlainLiteral("ERA(?E) ^ NEXTERA(?B1,?E) ^ PREVIOUSERA(?B2,?E) -> BEFORE(?B1,?B2)"),
                new SWRLAntecedent
                {
                    Atoms = new List<SWRLAtom>
                    {
                        new SWRLClassAtom(
                            RDFVocabulary.TIME.THORS.ERA.ToEntity<OWLClass>(),
                            new SWRLVariableArgument(new RDFVariable("?E"))),
                        new SWRLObjectPropertyAtom(
                            new OWLObjectProperty(RDFVocabulary.TIME.THORS.NEXT_ERA), 
                            new SWRLVariableArgument(new RDFVariable("?B1")),
                            new SWRLVariableArgument(new RDFVariable("?E"))),
                        new SWRLObjectPropertyAtom(
                            new OWLObjectProperty(RDFVocabulary.TIME.THORS.PREVIOUS_ERA),
                            new SWRLVariableArgument(new RDFVariable("?B2")),
                            new SWRLVariableArgument(new RDFVariable("?E")))
                    },
                    BuiltIns = new List<SWRLBuiltIn>
                    {
                        SWRLBuiltIn.NotEqual(
                            new SWRLVariableArgument(new RDFVariable("?B1")),
                            new SWRLVariableArgument(new RDFVariable("?B2")))
                    }
                },
                new SWRLConsequent
                {
                    Atoms = new List<SWRLAtom>
                    {
                        new SWRLObjectPropertyAtom(
                            new OWLObjectProperty(RDFVocabulary.TIME.BEFORE),
                            new SWRLVariableArgument(new RDFVariable("?B1")),
                            new SWRLVariableArgument(new RDFVariable("?B2")))
                    }
                });

            //The orderings of boundaries the ontology already asserts, which the SWRL engine gives back too although they are no news
            HashSet<(long, long)> beforePairs = new HashSet<(long, long)>(
                knowledgeContext.GetObjectAssertions(new OWLObjectProperty(RDFVocabulary.TIME.BEFORE)).Select(asn =>
                    (asn.SourceIndividualExpression.GetIRI().PatternMemberID, asn.TargetIndividualExpression.GetIRI().PatternMemberID)));

            //The orderings the antecedent binds on the eras of the ontology
            List<OWLInference> inferences = await swrlRule.ApplyToOntologyAsync(knowledgeContext.Ontology);

            //Only the orderings the ontology does not assert yet are entailed
            inferences.RemoveAll(inf => inf.Axiom is OWLObjectPropertyAssertion beforeAsn
                && beforePairs.Contains((beforeAsn.SourceIndividualExpression.GetIRI().PatternMemberID, beforeAsn.TargetIndividualExpression.GetIRI().PatternMemberID)));

            //The new orderings go to the reasoner, which merges them at the end of the round
            return inferences;
        }
    }
}