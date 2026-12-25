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
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OWLSharp.Extensions.SKOS;
using OWLSharp.Ontology;
using OWLSharp.Validator;
using RDFSharp.Model;

namespace OWLSharp.Extensions.Test.SKOS;

[TestClass]
public class SKOSMissingPreferredLabelAnalysisRuleTest
{
    [TestMethod]
    public async Task ShouldFlagConceptsWithoutPreferredLabel()
    {
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareConcept(new OWLNamedIndividual(new RDFResource("ex:Labelled")), [ new OWLLiteral(new RDFPlainLiteral("labelled", "en")) ]);
        ontology.DeclareLabel(new OWLNamedIndividual(new RDFResource("ex:Label")), new OWLLiteral(new RDFPlainLiteral("XL labelled", "en")));
        ontology.DeclarePreferredLabel(new OWLNamedIndividual(new RDFResource("ex:XLLabelled")), new OWLNamedIndividual(new RDFResource("ex:Label")));
        //A SKOS-XL label without a literal form gives no text
        ontology.DeclarePreferredLabel(new OWLNamedIndividual(new RDFResource("ex:XLWithoutText")), new OWLNamedIndividual(new RDFResource("ex:EmptyLabel")));
        //An alternative label does not stand for the preferred one
        ontology.DeclareConcept(new OWLNamedIndividual(new RDFResource("ex:OnlyAlternative")));
        ontology.DeclareAnnotationAxiom(new OWLAnnotationAssertion(new OWLAnnotationProperty(RDFVocabulary.SKOS.ALT_LABEL), new RDFResource("ex:OnlyAlternative"), new OWLLiteral(new RDFPlainLiteral("alternative", "en"))));

        List<OWLIssue> issues = await SKOSMissingPreferredLabelAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.HasCount(2, issues);
        Assert.IsTrue(issues.TrueForAll(issue => issue.Severity == OWLEnums.OWLIssueSeverity.Warning
                                                  && issue.RuleName == SKOSMissingPreferredLabelAnalysisRule.rulename
                                                  && issue.Description == SKOSMissingPreferredLabelAnalysisRule.rulesugg));
        Assert.IsTrue(issues.Exists(issue => issue.Suggestion == "SKOS concept 'ex:XLWithoutText' should be given a preferred label"));
        Assert.IsTrue(issues.Exists(issue => issue.Suggestion == "SKOS concept 'ex:OnlyAlternative' should be given a preferred label"));
    }

    [TestMethod]
    public async Task ShouldReadConceptUnderAllOfItsNames()
    {
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareConcept(new OWLNamedIndividual(new RDFResource("ex:Concept")));
        ontology.DeclareAssertionAxiom(new OWLSameIndividual([ new OWLNamedIndividual(new RDFResource("ex:Concept")), new OWLNamedIndividual(new RDFResource("ex:SameConcept")) ]));

        //Neither name has what the rule looks for: one concept, one issue
        Assert.HasCount(1, await SKOSMissingPreferredLabelAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology)));

        //What is said of a name holds for the other
        ontology.DeclareConcept(new OWLNamedIndividual(new RDFResource("ex:Concept")), [ new OWLLiteral(new RDFPlainLiteral("concept", "en")) ]);
        Assert.IsEmpty(await SKOSMissingPreferredLabelAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology)));
    }
}