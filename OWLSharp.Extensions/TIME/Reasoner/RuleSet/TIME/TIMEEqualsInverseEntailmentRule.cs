/*
   Copyright 2014-2024 Marco De Salvo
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
    /// STARTEDBY(?I1,?I2) ^ FINISHEDBY(?I1,?I2) -&gt; EQUALS(?I1,?I2)
    /// </summary>
    internal static class TIMEEqualsInverseEntailmentRule
    {
        internal static async Task<List<OWLInference>> ExecuteRuleAsync(OWLKnowledgeContext knowledgeContext)
        {
            //An interval started and finished by another one shares both its ends with it: the two are equal, read in both directions
            SWRLRule swrlRule = new SWRLRule(
                new RDFPlainLiteral(nameof(TIMEEqualsInverseEntailmentRule)),
                new RDFPlainLiteral("STARTEDBY(?I1,?I2) ^ FINISHEDBY(?I1,?I2) -> EQUALS(?I1,?I2)"),
                new SWRLAntecedent
                {
                    Atoms = new List<SWRLAtom>
                    {
                        new SWRLClassAtom(RDFVocabulary.TIME.INTERVAL.ToEntity<OWLClass>(), new SWRLVariableArgument(new RDFVariable("?I1"))),
                        new SWRLClassAtom(RDFVocabulary.TIME.INTERVAL.ToEntity<OWLClass>(), new SWRLVariableArgument(new RDFVariable("?I2"))),
                        new SWRLObjectPropertyAtom(new OWLObjectProperty(RDFVocabulary.TIME.INTERVAL_STARTED_BY), new SWRLVariableArgument(new RDFVariable("?I1")), new SWRLVariableArgument(new RDFVariable("?I2"))),
                        new SWRLObjectPropertyAtom(new OWLObjectProperty(RDFVocabulary.TIME.INTERVAL_FINISHED_BY), new SWRLVariableArgument(new RDFVariable("?I1")), new SWRLVariableArgument(new RDFVariable("?I2")))
                    },
                    BuiltIns = new List<SWRLBuiltIn>
                    {
                        SWRLBuiltIn.NotEqual(new SWRLVariableArgument(new RDFVariable("?I1")), new SWRLVariableArgument(new RDFVariable("?I2")))
                    }
                },
                new SWRLConsequent
                {
                    Atoms = new List<SWRLAtom>
                    {
                        new SWRLObjectPropertyAtom(new OWLObjectProperty(RDFVocabulary.TIME.INTERVAL_EQUALS), new SWRLVariableArgument(new RDFVariable("?I1")), new SWRLVariableArgument(new RDFVariable("?I2"))),
                        new SWRLObjectPropertyAtom(new OWLObjectProperty(RDFVocabulary.TIME.INTERVAL_EQUALS), new SWRLVariableArgument(new RDFVariable("?I2")), new SWRLVariableArgument(new RDFVariable("?I1")))
                    }
                });

            //The equalities the ontology already asserts, which the SWRL engine gives back too although they are no news
            HashSet<(long, long)> equalsPairs = new HashSet<(long, long)>(
                knowledgeContext.GetObjectAssertions(new OWLObjectProperty(RDFVocabulary.TIME.INTERVAL_EQUALS)).Select(asn =>
                    (asn.SourceIndividualExpression.GetIRI().PatternMemberID, asn.TargetIndividualExpression.GetIRI().PatternMemberID)));

            //The equalities the antecedent binds on the intervals of the ontology
            List<OWLInference> inferences = await swrlRule.ApplyToOntologyAsync(knowledgeContext.Ontology);

            //Only the equalities the ontology does not assert yet are entailed
            inferences.RemoveAll(inf => inf.Axiom is OWLObjectPropertyAssertion equalsAsn
                && equalsPairs.Contains((equalsAsn.SourceIndividualExpression.GetIRI().PatternMemberID, equalsAsn.TargetIndividualExpression.GetIRI().PatternMemberID)));

            //The new equalities go to the reasoner, which merges them at the end of the round
            return inferences;
        }
    }
}