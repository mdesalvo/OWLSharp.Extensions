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
public class SKOSTopConceptAnalysisRuleTest
{
    [TestMethod]
    [DataRow(true, false)]
    [DataRow(false, false)]
    [DataRow(true, true)]
    public async Task ShouldFlagTopConceptWithBroaderConceptOfItsScheme(bool isTopConceptOf, bool transitive)
    {
        //The SKOS Reference gives this vocabulary as consistent but against the convention (example 8)
        OWLNamedIndividual scheme = new OWLNamedIndividual(new RDFResource("ex:Scheme"));
        OWLNamedIndividual top = new OWLNamedIndividual(new RDFResource("ex:Top"));
        OWLNamedIndividual parent = new OWLNamedIndividual(new RDFResource("ex:Parent"));
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareConceptScheme(scheme, [ parent ]);
        ontology.DeclareBroaderConcept(top, parent, transitive);
        ontology.DeclareAssertionAxiom(isTopConceptOf
            ? new OWLObjectPropertyAssertion(new OWLObjectProperty(RDFVocabulary.SKOS.TOP_CONCEPT_OF), top, scheme)
            : new OWLObjectPropertyAssertion(new OWLObjectProperty(RDFVocabulary.SKOS.HAS_TOP_CONCEPT), scheme, top));

        List<OWLIssue> issues = await SKOSTopConceptAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.HasCount(1, issues);
        Assert.AreEqual(OWLEnums.OWLIssueSeverity.Warning, issues[0].Severity);
        Assert.AreEqual(SKOSTopConceptAnalysisRule.rulename, issues[0].RuleName);
        Assert.AreEqual(SKOSTopConceptAnalysisRule.rulesugg, issues[0].Description);
        Assert.AreEqual("SKOS concept 'ex:Top' should not be a top concept of scheme 'ex:Scheme', since it has a broader concept there", issues[0].Suggestion);
    }

    [TestMethod]
    public async Task ShouldNotFlagTopConceptWithBroaderConceptOfAnotherScheme()
    {
        OWLNamedIndividual top = new OWLNamedIndividual(new RDFResource("ex:Top"));
        OWLNamedIndividual parent = new OWLNamedIndividual(new RDFResource("ex:Parent"));
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareConceptScheme(new OWLNamedIndividual(new RDFResource("ex:AnotherScheme")), [ parent ]);
        ontology.DeclareBroaderConcept(top, parent);
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(new OWLObjectProperty(RDFVocabulary.SKOS.TOP_CONCEPT_OF), top, new OWLNamedIndividual(new RDFResource("ex:Scheme"))));

        Assert.IsEmpty(await SKOSTopConceptAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology)));
    }
}