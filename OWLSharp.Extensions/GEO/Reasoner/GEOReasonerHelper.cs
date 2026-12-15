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

namespace OWLSharp.Extensions.GEO
{
    /// <summary>
    /// Derives the RCC8 relations of the GeoSPARQL reasoner rules: compositions, inverses and symmetries.
    /// </summary>
    internal static class GEOReasonerHelper
    {
        /// <summary>
        /// Entails "?F1 propertyResult ?F3" from "?F1 propertyR1 ?F2" and "?F2 propertyR2 ?F3", with F1, F2, F3 pairwise distinct.
        /// </summary>
        internal static Task<List<OWLInference>> ComposeRelationsAsync(OWLKnowledgeContext knowledgeContext, string ruleName,
            RDFResource propertyR1, RDFResource propertyR2, RDFResource propertyResult)
        {
            //The new pairs of the resulting relation, which the reasoner merges into the ontology
            List<OWLInference> inferences = new List<OWLInference>();

            //The pairs the resulting relation already holds: a composition reached again, by the ontology or by another middle feature, is no news
            HashSet<(long, long)> resultPairs = new HashSet<(long, long)>(
                knowledgeContext.GetObjectAssertions(new OWLObjectProperty(propertyResult)).Select(asn =>
                    (asn.SourceIndividualExpression.GetIRI().PatternMemberID, asn.TargetIndividualExpression.GetIRI().PatternMemberID)));

            //The R2 assertions by their source feature, to join them against the R1 assertions on the shared middle feature (?F2)
            ILookup<long, RDFResource> r2BySource = knowledgeContext.GetObjectAssertions(new OWLObjectProperty(propertyR2)).ToLookup(
                asn => asn.SourceIndividualExpression.GetIRI().PatternMemberID,
                asn => asn.TargetIndividualExpression.GetIRI());

            //Every R1 assertion "?F1 propertyR1 ?F2" opens the chains that start from ?F1 and go through ?F2
            foreach (OWLObjectPropertyAssertion r1Asn in knowledgeContext.GetObjectAssertions(new OWLObjectProperty(propertyR1)))
            {
                //?F1 is where the chain starts, ?F2 the middle feature it goes through
                RDFResource f1 = r1Asn.SourceIndividualExpression.GetIRI();
                RDFResource f2 = r1Asn.TargetIndividualExpression.GetIRI();

                //Every R2 assertion leaving ?F2 closes one chain on its target ?F3
                foreach (RDFResource f3 in r2BySource[f2.PatternMemberID])
                {
                    //A feature related to itself through the chain tells nothing about how two regions lie
                    if (f1.Equals(f2) || f1.Equals(f3) || f2.Equals(f3))
                        continue;

                    //The pair is entailed when the resulting relation does not hold it yet
                    if (resultPairs.Add((f1.PatternMemberID, f3.PatternMemberID)))
                        inferences.Add(new OWLInference(ruleName,
                            new OWLObjectPropertyAssertion(new OWLObjectProperty(propertyResult), new OWLNamedIndividual(f1), new OWLNamedIndividual(f3))));
                }
            }

            //The new pairs go to the reasoner, which drops those found by more rules of the round before merging them
            return Task.FromResult(inferences);
        }

        /// <summary>
        /// Entails "?F2 propertyReversed ?F1" from "?F1 property ?F2": the inverse of a relation (the relation itself when it is symmetric).
        /// </summary>
        internal static Task<List<OWLInference>> ReverseRelationAsync(OWLKnowledgeContext knowledgeContext, string ruleName,
            RDFResource property, RDFResource propertyReversed)
        {
            //The new pairs of the reversed relation, which the reasoner merges into the ontology
            List<OWLInference> inferences = new List<OWLInference>();

            //The pairs the reversed relation already holds, asserted or reversed from another assertion: they are no news
            HashSet<(long, long)> reversedPairs = new HashSet<(long, long)>(
                knowledgeContext.GetObjectAssertions(new OWLObjectProperty(propertyReversed)).Select(asn =>
                    (asn.SourceIndividualExpression.GetIRI().PatternMemberID, asn.TargetIndividualExpression.GetIRI().PatternMemberID)));

            //Every assertion "?F1 property ?F2" says how ?F2 lies with respect to ?F1 too
            foreach (OWLObjectPropertyAssertion asn in knowledgeContext.GetObjectAssertions(new OWLObjectProperty(property)))
            {
                //?F1 is the subject of the assertion, ?F2 its object
                RDFResource f1 = asn.SourceIndividualExpression.GetIRI();
                RDFResource f2 = asn.TargetIndividualExpression.GetIRI();

                //A feature related to itself has nothing to read backwards
                if (f1.Equals(f2))
                    continue;

                //The pair read backwards is entailed when the reversed relation does not hold it yet
                if (reversedPairs.Add((f2.PatternMemberID, f1.PatternMemberID)))
                    inferences.Add(new OWLInference(ruleName,
                        new OWLObjectPropertyAssertion(new OWLObjectProperty(propertyReversed), new OWLNamedIndividual(f2), new OWLNamedIndividual(f1))));
            }

            //The new pairs go to the reasoner, which drops those found by more rules of the round before merging them
            return Task.FromResult(inferences);
        }
    }
}