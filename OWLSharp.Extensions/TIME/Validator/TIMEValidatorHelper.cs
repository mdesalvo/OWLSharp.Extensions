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

namespace OWLSharp.Extensions.TIME
{
    /// <summary>
    /// Detects the pairs of OWL-TIME entities on which two temporal relations clash, for the OWL-TIME validator rules.
    /// </summary>
    internal static class TIMEValidatorHelper
    {
        /// <summary>
        /// Flags every pair "?I1 propertyA ?I2" also found in "?I1 propertyB ?I2" (or "?I2 propertyB ?I1" when invertB is set), with I1 and I2 distinct.
        /// </summary>
        internal static List<OWLIssue> CheckRelationClash(OWLKnowledgeContext knowledgeContext, string ruleName, string ruleSuggestion,
            RDFResource propertyA, RDFResource propertyB, bool invertB, string entityKindPlural, string clashPhrase)
        {
            //The clashes found, one per pair of entities
            List<OWLIssue> issues = new List<OWLIssue>();

            //The pairs held by the relation B, read in the direction the clash compares them with the relation A
            HashSet<(long, long)> bPairs = new HashSet<(long, long)>(
                knowledgeContext.GetObjectAssertions(new OWLObjectProperty(propertyB)).Select(asn => invertB
                    ? (asn.TargetIndividualExpression.GetIRI().PatternMemberID, asn.SourceIndividualExpression.GetIRI().PatternMemberID)
                    : (asn.SourceIndividualExpression.GetIRI().PatternMemberID, asn.TargetIndividualExpression.GetIRI().PatternMemberID)));

            //Every pair held by the relation A clashes if the relation B holds it too
            foreach (OWLObjectPropertyAssertion aAsn in knowledgeContext.GetObjectAssertions(new OWLObjectProperty(propertyA)))
            {
                //?I1 and ?I2 are the entities the relation A puts in order
                RDFResource i1 = aAsn.SourceIndividualExpression.GetIRI();
                RDFResource i2 = aAsn.TargetIndividualExpression.GetIRI();

                //An entity related to itself is no pair of entities to adjust
                if (i1.Equals(i2))
                    continue;

                //The relation B holding the same pair makes the two entities clash
                if (bPairs.Contains((i1.PatternMemberID, i2.PatternMemberID)))
                    issues.Add(new OWLIssue(
                        OWLEnums.OWLIssueSeverity.Error,
                        ruleName,
                        ruleSuggestion,
                        $"TIME {entityKindPlural} '{i1}' and '{i2}' should be adjusted to not clash on temporal relations ({clashPhrase})"));
            }

            //The clashes go to the validator, which reports them under the rule
            return issues;
        }
    }
}
