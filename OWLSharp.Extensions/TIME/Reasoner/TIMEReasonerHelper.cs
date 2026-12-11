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
using System.Linq;
using System.Threading.Tasks;

namespace OWLSharp.Extensions.TIME
{
    /// <summary>
    /// Composes the temporal relations of the OWL-TIME reasoner rules: Allen compositions and transitivity of a single relation.
    /// </summary>
    internal static class TIMEReasonerHelper
    {
        /// <summary>
        /// Entails "?I1 propertyResult ?I3" from "?I1 propertyR1 ?I2" and "?I2 propertyR2 ?I3", with I1, I2, I3 pairwise distinct.
        /// </summary>
        internal static Task<List<OWLInference>> ComposeRelationsAsync(OWLKnowledgeContext knowledgeContext, string ruleName,
            RDFResource propertyR1, RDFResource propertyR2, RDFResource propertyResult, bool alsoInverse = false)
        {
            //The new pairs of the resulting relation, which the reasoner merges into the ontology
            List<OWLInference> inferences = new List<OWLInference>();

            //The pairs the resulting relation already holds: a composition reached again, by the ontology or by another middle interval, is no news.
            //Without them a closed chain of N intervals would hand the reasoner about N^3/6 known pairs at each round, to be discarded after.
            HashSet<(long, long)> resultPairs = new HashSet<(long, long)>(
                knowledgeContext.GetObjectAssertions(new OWLObjectProperty(propertyResult)).Select(asn =>
                    (asn.SourceIndividualExpression.GetIRI().PatternMemberID, asn.TargetIndividualExpression.GetIRI().PatternMemberID)));

            //The R2 assertions by their source individual, to join them against the R1 assertions on the shared middle individual (?I2)
            ILookup<long, RDFResource> r2BySource = knowledgeContext.GetObjectAssertions(new OWLObjectProperty(propertyR2)).ToLookup(
                asn => asn.SourceIndividualExpression.GetIRI().PatternMemberID,
                asn => asn.TargetIndividualExpression.GetIRI());

            //Every R1 assertion "?I1 propertyR1 ?I2" opens the chains that start from ?I1 and go through ?I2
            foreach (OWLObjectPropertyAssertion r1Asn in knowledgeContext.GetObjectAssertions(new OWLObjectProperty(propertyR1)))
            {
                //?I1 is where the chain starts, ?I2 the middle interval it goes through
                RDFResource i1 = r1Asn.SourceIndividualExpression.GetIRI();
                RDFResource i2 = r1Asn.TargetIndividualExpression.GetIRI();

                //Every R2 assertion leaving ?I2 closes one chain on its target ?I3
                foreach (RDFResource i3 in r2BySource[i2.PatternMemberID])
                {
                    //An interval related to itself through the chain tells nothing about the order of two intervals
                    if (i1.Equals(i2) || i1.Equals(i3) || i2.Equals(i3))
                        continue;

                    //The pair is entailed when the resulting relation does not hold it yet
                    if (resultPairs.Add((i1.PatternMemberID, i3.PatternMemberID)))
                        inferences.Add(new OWLInference(ruleName,
                            new OWLObjectPropertyAssertion(
                                new OWLObjectProperty(propertyResult),
                                new OWLNamedIndividual(i1),
                                new OWLNamedIndividual(i3))));

                    //A symmetric resulting relation (as time:intervalEquals) also holds the pair read backwards
                    if (alsoInverse && resultPairs.Add((i3.PatternMemberID, i1.PatternMemberID)))
                        inferences.Add(new OWLInference(ruleName,
                            new OWLObjectPropertyAssertion(
                                new OWLObjectProperty(propertyResult),
                                new OWLNamedIndividual(i3),
                                new OWLNamedIndividual(i1))));
                }
            }

            //The new pairs go to the reasoner, which drops those found by more rules of the round before merging them
            return Task.FromResult(inferences);
        }
    }
}
