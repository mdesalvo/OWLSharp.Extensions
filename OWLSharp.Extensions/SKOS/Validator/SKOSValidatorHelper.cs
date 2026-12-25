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
using OWLSharp.Validator;
using RDFSharp.Model;
using System.Collections.Generic;
using System.Linq;

namespace OWLSharp.Extensions.SKOS
{
    /// <summary>
    /// Detects the pairs of SKOS concepts on which two semantic relations clash, for the SKOS validator rules.
    /// </summary>
    internal static class SKOSValidatorHelper
    {
        //The relation that holds each SKOS semantic relation backwards: a link asserted with it counts from the other concept.
        //broader and narrower are inverses of each other, as are their transitive super-properties and the hierarchical mappings;
        //the associative relation and the close, exact and related mappings are symmetric, so each one holds itself backwards
        private static readonly Dictionary<RDFResource, RDFResource> InverseRelations = new Dictionary<RDFResource, RDFResource>
        {
            { RDFVocabulary.SKOS.BROADER, RDFVocabulary.SKOS.NARROWER },
            { RDFVocabulary.SKOS.NARROWER, RDFVocabulary.SKOS.BROADER },
            { RDFVocabulary.SKOS.BROADER_TRANSITIVE, RDFVocabulary.SKOS.NARROWER_TRANSITIVE },
            { RDFVocabulary.SKOS.NARROWER_TRANSITIVE, RDFVocabulary.SKOS.BROADER_TRANSITIVE },
            { RDFVocabulary.SKOS.BROAD_MATCH, RDFVocabulary.SKOS.NARROW_MATCH },
            { RDFVocabulary.SKOS.NARROW_MATCH, RDFVocabulary.SKOS.BROAD_MATCH },
            { RDFVocabulary.SKOS.RELATED, RDFVocabulary.SKOS.RELATED },
            { RDFVocabulary.SKOS.RELATED_MATCH, RDFVocabulary.SKOS.RELATED_MATCH },
            { RDFVocabulary.SKOS.CLOSE_MATCH, RDFVocabulary.SKOS.CLOSE_MATCH },
            { RDFVocabulary.SKOS.EXACT_MATCH, RDFVocabulary.SKOS.EXACT_MATCH }
        };

        //The SKOS semantic relations that SKOS declares transitive: the getters follow their links to the end, so the rules do too.
        //A chain of plain skos:broader links is no skos:broader link: reaching it through skos:broaderTransitive is the reasoner's job
        private static readonly HashSet<RDFResource> TransitiveRelations = new HashSet<RDFResource>
        {
            RDFVocabulary.SKOS.BROADER_TRANSITIVE,
            RDFVocabulary.SKOS.NARROWER_TRANSITIVE,
            RDFVocabulary.SKOS.EXACT_MATCH
        };

        /// <summary>
        /// Flags every pair "?C1 propertyA ?C2" also found in "?C1 propertyB ?C2" (or "?C2 propertyB ?C1" when invertB is set), with C1 and C2 distinct concepts.
        /// </summary>
        internal static List<OWLIssue> CheckRelationClash(OWLKnowledgeContext knowledgeContext, string ruleName, string ruleSuggestion, OWLEnums.OWLIssueSeverity severity,
            RDFResource propertyA, RDFResource propertyB, bool invertB, string clashPhrase)
        {
            //The clashes found, one per pair of concepts
            List<OWLIssue> issues = new List<OWLIssue>();

            //Only the concepts of the vocabulary are compared, whatever else its relations link
            HashSet<RDFResource> concepts = ReadConcepts(knowledgeContext);

            //Both relations are read as the getters read them, so a clash is found whichever way its links are asserted
            Dictionary<RDFResource, HashSet<RDFResource>> aLinks = ReadConceptLinks(knowledgeContext, propertyA);
            Dictionary<RDFResource, HashSet<RDFResource>> bLinks = ReadConceptLinks(knowledgeContext, propertyB);

            //The pairs reported so far: a clash read from both concepts of the pair, as with a symmetric relation, is one defect
            Dictionary<RDFResource, HashSet<RDFResource>> reportedLinks = new Dictionary<RDFResource, HashSet<RDFResource>>();

            //Every pair held by the relation A is a clash if the relation B holds it too, reported in the order its links are first met
            foreach (KeyValuePair<RDFResource, HashSet<RDFResource>> conceptALinks in aLinks)
                foreach (RDFResource linkedConcept in conceptALinks.Value)
                {
                    //A pair already reported from its other concept is the same defect
                    if (Clashes(conceptALinks.Key, linkedConcept) && !HasLink(reportedLinks, linkedConcept, conceptALinks.Key))
                    {
                        //The pair is remembered from the concept it is reported from
                        if (!reportedLinks.TryGetValue(conceptALinks.Key, out HashSet<RDFResource> reportedConcepts))
                            reportedLinks.Add(conceptALinks.Key, reportedConcepts = new HashSet<RDFResource>());
                        reportedConcepts.Add(linkedConcept);

                        //The issue names the pair in the order it was met, as the clashing relations link it: an error if the pair breaks
                        //an integrity condition of SKOS, a warning if it only goes against good practice
                        issues.Add(new OWLIssue(
                            severity,
                            ruleName,
                            ruleSuggestion,
                            $"SKOS concepts '{conceptALinks.Key}' and '{linkedConcept}' should be adjusted to not clash on {clashPhrase}"));
                    }
                }

            //The clashes go to the validator, which reports them under the rule
            return issues;

            #region Utilities
            //Tells whether the relation A and the relation B hold on the given pair of distinct concepts
            bool Clashes(RDFResource c1, RDFResource c2)
                => !c1.Equals(c2)
                    && concepts.Contains(c1)
                    && concepts.Contains(c2)
                    && HasLink(aLinks, c1, c2)
                    && (invertB ? HasLink(bLinks, c2, c1) : HasLink(bLinks, c1, c2));

            //Tells whether the given relation links the first concept to the second
            bool HasLink(Dictionary<RDFResource, HashSet<RDFResource>> links, RDFResource fromConcept, RDFResource toConcept)
                => links.TryGetValue(fromConcept, out HashSet<RDFResource> linkedConcepts) && linkedConcepts.Contains(toConcept);
            #endregion
        }

        /// <summary>
        /// Gives the concepts of the vocabulary.
        /// </summary>
        internal static HashSet<RDFResource> ReadConcepts(OWLKnowledgeContext knowledgeContext)
            //Only the individuals typed as skos:Concept count: the domain of a SKOS relation never makes a concept of its subject
            => new HashSet<RDFResource>(OWLAssertionAxiomHelper.GetIndividualsOf(knowledgeContext.Ontology,
                RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(), true, knowledgeContext).Select(concept => concept.GetIRI()));

        /// <summary>
        /// Gives the concepts which are not among the given individuals under any of their names, each concept once.
        /// </summary>
        internal static List<RDFResource> ReadConceptsLeftOut(OWLKnowledgeContext knowledgeContext, HashSet<RDFResource> individuals)
        {
            //The concepts left out, under the first of their names
            List<RDFResource> conceptsLeftOut = new List<RDFResource>();

            //owl:sameAs gives a concept more names, such as the DBpedia one of a grape: what the ontology says of one name holds for all,
            //so the names are looked up together and never again
            HashSet<RDFResource> visitedNames = new HashSet<RDFResource>();
            foreach (OWLIndividualExpression concept in OWLAssertionAxiomHelper.GetIndividualsOf(knowledgeContext.Ontology,
                         RDFVocabulary.SKOS.CONCEPT.ToEntity<OWLClass>(), true, knowledgeContext).Where(concept => !visitedNames.Contains(concept.GetIRI())))
            {
                //The concept is left out when none of its names is among the individuals
                List<RDFResource> conceptNames = knowledgeContext.GetEqualityClass(concept).ConvertAll(name => name.GetIRI());
                visitedNames.UnionWith(conceptNames);
                if (!conceptNames.Exists(individuals.Contains))
                    conceptsLeftOut.Add(concept.GetIRI());
            }

            //The concepts left out go to the rules on what a concept lacks
            return conceptsLeftOut;
        }

        /// <summary>
        /// Gives the schemes each concept is a top concept of, by concept.
        /// </summary>
        internal static ILookup<RDFResource, RDFResource> ReadTopConceptSchemes(OWLKnowledgeContext knowledgeContext)
        {
            //skos:hasTopConcept names the scheme first, its inverse skos:topConceptOf names the concept first
            List<OWLObjectPropertyAssertion> topConceptOfAsns = knowledgeContext.GetObjectAssertions(new OWLObjectProperty(RDFVocabulary.SKOS.TOP_CONCEPT_OF));
            List<OWLObjectPropertyAssertion> hasTopConceptAsns = knowledgeContext.GetObjectAssertions(new OWLObjectProperty(RDFVocabulary.SKOS.HAS_TOP_CONCEPT));

            //A top concept stated in both ways gets its scheme twice, which no rule counts
            return topConceptOfAsns.Select(asn => new { Concept = asn.SourceIndividualExpression.GetIRI(), Scheme = asn.TargetIndividualExpression.GetIRI() })
                                   .Concat(hasTopConceptAsns.Select(asn => new { Concept = asn.TargetIndividualExpression.GetIRI(), Scheme = asn.SourceIndividualExpression.GetIRI() }))
                                   .ToLookup(top => top.Concept, top => top.Scheme);
        }

        /// <summary>
        /// Gives the schemes each concept belongs to, by concept.
        /// </summary>
        internal static ILookup<RDFResource, RDFResource> ReadConceptSchemes(OWLKnowledgeContext knowledgeContext)
            //A top concept belongs to its scheme even when no skos:inScheme says it (S7), as the getters of the concepts of a scheme read it
            => knowledgeContext.GetObjectAssertions(new OWLObjectProperty(RDFVocabulary.SKOS.IN_SCHEME))
                .Select(asn => new { Concept = asn.SourceIndividualExpression.GetIRI(), Scheme = asn.TargetIndividualExpression.GetIRI() })
                .Concat(ReadTopConceptSchemes(knowledgeContext).SelectMany(topSchemes => topSchemes, (topSchemes, scheme) => new { Concept = topSchemes.Key, Scheme = scheme }))
                .ToLookup(membership => membership.Concept, membership => membership.Scheme);

        /// <summary>
        /// Gives the concepts that the given SKOS semantic relation links to each concept, its inverse and its transitivity included.
        /// </summary>
        internal static Dictionary<RDFResource, HashSet<RDFResource>> ReadConceptLinks(OWLKnowledgeContext knowledgeContext, RDFResource property)
        {
            //The links asserted with the relation, by the concept they start from
            List<OWLObjectPropertyAssertion> forwardAsns = knowledgeContext.GetObjectAssertions(new OWLObjectProperty(property));
            ILookup<long, RDFResource> forwardLinks = forwardAsns.ToLookup(asn => asn.SourceIndividualExpression.GetIRI().PatternMemberID, asn => asn.TargetIndividualExpression.GetIRI());

            //The links asserted with its inverse, by the concept they end on: "?C2 narrower ?C1" links ?C1 to ?C2 as skos:broader does
            List<OWLObjectPropertyAssertion> backwardAsns = knowledgeContext.GetObjectAssertions(new OWLObjectProperty(InverseRelations[property]));
            ILookup<long, RDFResource> backwardLinks = backwardAsns.ToLookup(asn => asn.TargetIndividualExpression.GetIRI().PatternMemberID, asn => asn.SourceIndividualExpression.GetIRI());

            //Each concept a link starts from, in either reading, gets the concepts it reaches: all along the chain for a transitive relation
            Dictionary<RDFResource, HashSet<RDFResource>> links = new Dictionary<RDFResource, HashSet<RDFResource>>();
            foreach (RDFResource concept in forwardAsns.Select(asn => asn.SourceIndividualExpression.GetIRI())
                                                       .Concat(backwardAsns.Select(asn => asn.TargetIndividualExpression.GetIRI())))
            {
                //A concept met again, by another of its links, already holds all of them
                if (!links.ContainsKey(concept))
                    links.Add(concept, new HashSet<RDFResource>(TransitiveRelations.Contains(property)
                        ? SKOSHelper.GetTransitiveClosure(concept, forwardLinks, backwardLinks)
                        : forwardLinks[concept.PatternMemberID].Concat(backwardLinks[concept.PatternMemberID])));
            }

            //Concepts that no link starts from are left out: they hold no pair of the relation to compare
            return links;
        }
    }
}