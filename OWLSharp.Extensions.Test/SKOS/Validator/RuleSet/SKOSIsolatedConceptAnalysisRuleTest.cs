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
public class SKOSIsolatedConceptAnalysisRuleTest
{
    [TestMethod]
    public async Task ShouldFlagConceptLinkedToNothing()
    {
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareConcept(new OWLNamedIndividual(new RDFResource("ex:Isolated")));
        ontology.DeclareConcept(new OWLNamedIndividual(new RDFResource("ex:LinkedToItself")));
        ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(new OWLObjectProperty(RDFVocabulary.SKOS.EXACT_MATCH),
            new OWLNamedIndividual(new RDFResource("ex:LinkedToItself")), new OWLNamedIndividual(new RDFResource("ex:LinkedToItself"))));

        List<OWLIssue> issues = await SKOSIsolatedConceptAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        Assert.HasCount(2, issues);
        Assert.IsTrue(issues.TrueForAll(issue => issue.Severity == OWLEnums.OWLIssueSeverity.Warning
                                                  && issue.RuleName == SKOSIsolatedConceptAnalysisRule.rulename
                                                  && issue.Description == SKOSIsolatedConceptAnalysisRule.rulesugg));
        Assert.IsTrue(issues.Exists(issue => issue.Suggestion == "SKOS concept 'ex:Isolated' should be in a scheme, in a collection or linked to another concept"));
    }

    [TestMethod]
    public async Task ShouldNotFlagConceptsOfSchemesCollectionsAndRelations()
    {
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareConceptScheme(new OWLNamedIndividual(new RDFResource("ex:Scheme")), [ new OWLNamedIndividual(new RDFResource("ex:InScheme")) ]);
        ontology.DeclareCollection(new OWLNamedIndividual(new RDFResource("ex:Collection")), [ new OWLNamedIndividual(new RDFResource("ex:Member")) ]);
        ontology.DeclareBroaderConcept(new OWLNamedIndividual(new RDFResource("ex:Child")), new OWLNamedIndividual(new RDFResource("ex:Parent")));
        ontology.DeclareMappingConcept(new OWLNamedIndividual(new RDFResource("ex:Left")), new OWLNamedIndividual(new RDFResource("ex:Right")), SKOSEnums.SKOSMappingRelation.CloseMatch);

        Assert.IsEmpty(await SKOSIsolatedConceptAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology)));
    }

    [TestMethod]
    public async Task ShouldReadConceptUnderAllOfItsNames()
    {
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareConcept(new OWLNamedIndividual(new RDFResource("ex:Concept")));
        ontology.DeclareAssertionAxiom(new OWLSameIndividual([ new OWLNamedIndividual(new RDFResource("ex:Concept")), new OWLNamedIndividual(new RDFResource("ex:SameConcept")) ]));

        //Neither name has what the rule looks for: one concept, one issue
        Assert.HasCount(1, await SKOSIsolatedConceptAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology)));

        //What is said of a name holds for the other
        ontology.DeclareConceptScheme(new OWLNamedIndividual(new RDFResource("ex:Scheme")), [ new OWLNamedIndividual(new RDFResource("ex:Concept")) ]);
        Assert.IsEmpty(await SKOSIsolatedConceptAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology)));
    }
}