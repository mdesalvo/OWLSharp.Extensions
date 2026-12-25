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
public class SKOSSchemeMappingAnalysisRuleTest
{
    [TestMethod]
    [DataRow(SKOSEnums.SKOSMappingRelation.ExactMatch)]
    [DataRow(SKOSEnums.SKOSMappingRelation.CloseMatch)]
    [DataRow(SKOSEnums.SKOSMappingRelation.BroadMatch)]
    [DataRow(SKOSEnums.SKOSMappingRelation.NarrowMatch)]
    [DataRow(SKOSEnums.SKOSMappingRelation.RelatedMatch)]
    public async Task ShouldFlagMappingInsideScheme(SKOSEnums.SKOSMappingRelation mappingRelation)
    {
        OWLNamedIndividual left = new OWLNamedIndividual(new RDFResource("ex:Left"));
        OWLNamedIndividual right = new OWLNamedIndividual(new RDFResource("ex:Right"));
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareConceptScheme(new OWLNamedIndividual(new RDFResource("ex:Scheme")), [ left, right ]);
        ontology.DeclareMappingConcept(left, right, mappingRelation);

        List<OWLIssue> issues = await SKOSSchemeMappingAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology));

        //The helper asserts the other direction too, which is the same defect
        Assert.HasCount(1, issues);
        Assert.AreEqual(OWLEnums.OWLIssueSeverity.Warning, issues[0].Severity);
        Assert.AreEqual(SKOSSchemeMappingAnalysisRule.rulename, issues[0].RuleName);
        Assert.AreEqual(SKOSSchemeMappingAnalysisRule.rulesugg, issues[0].Description);
        Assert.Contains("of scheme 'ex:Scheme'", issues[0].Suggestion);
    }

    [TestMethod]
    public async Task ShouldNotFlagMappingBetweenSchemes()
    {
        OWLNamedIndividual left = new OWLNamedIndividual(new RDFResource("ex:Left"));
        OWLNamedIndividual right = new OWLNamedIndividual(new RDFResource("ex:Right"));
        OWLOntology ontology = new OWLOntology();
        ontology.DeclareConceptScheme(new OWLNamedIndividual(new RDFResource("ex:Scheme")), [ left ]);
        ontology.DeclareConceptScheme(new OWLNamedIndividual(new RDFResource("ex:AnotherScheme")), [ right ]);
        ontology.DeclareMappingConcept(left, right, SKOSEnums.SKOSMappingRelation.ExactMatch);

        Assert.IsEmpty(await SKOSSchemeMappingAnalysisRule.ExecuteRuleAsync(new OWLKnowledgeContext(ontology)));
    }
}