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
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace OWLSharp.Extensions.GEO
{
    /// <summary>
    /// Flags the serializations of geometries and the W3C coordinates that the spatial queries cannot read.
    /// </summary>
    internal static class GEOGeometrySerializationAnalysisRule
    {
        //The name the issues of this rule are reported under
        internal static readonly string rulename = nameof(GEOEnums.GEOValidatorRules.GeometrySerializationAnalysis);

        //The spatial queries read the coordinates as degrees of longitude and latitude: those of another reference system would place the feature elsewhere
        internal const string rulesuggCRS = "There should not be GeoSPARQL geometries with a serialization in a reference system other than WGS84";

        //The literal may follow a form of GeoSPARQL that this library does not support, as a reference system IRI before the WKT: it is not called malformed
        internal const string rulesuggUnreadable = "There should not be GeoSPARQL geometries with a serialization that cannot be read as WKT or GML";

        //The W3C coordinates are a point written in 2 halves: both are needed, as degrees within their range
        internal const string rulesuggPosition = "There should not be features with W3C coordinates that cannot be read as WGS84 degrees (geo:lat, geo:long)";

        /// <summary>
        /// Reports one issue per serialization and per pair of W3C coordinates that gives no WGS84 geometry.
        /// </summary>
        internal static Task<List<OWLIssue>> ExecuteRuleAsync(OWLKnowledgeContext knowledgeContext)
        {
            //The serializations to adjust: warnings, since the spatial queries go on as if the geometry were not there
            List<OWLIssue> issues = new List<OWLIssue>();

            //Each serialization is read on its own: a readable WKT does not excuse the GML next to it, which other tools may read
            foreach (RDFResource serializationProperty in new[] { RDFVocabulary.GEOSPARQL.AS_WKT, RDFVocabulary.GEOSPARQL.AS_GML })
                foreach (OWLDataPropertyAssertion serializationAsn in knowledgeContext.GetDataAssertions(new OWLDataProperty(serializationProperty)))
                {
                    try
                    {
                        //The serialization passes the same reading as in a spatial query, so the rule flags exactly what a query would ignore
                        GEOHelper.ParseAndValidateWGS84Geometry((RDFTypedLiteral)serializationAsn.Literal.GetLiteral());
                    }
                    catch (OWLException)
                    {
                        //The literal names its reference system: the coordinates have to be converted
                        issues.Add(new OWLIssue(
                            OWLEnums.OWLIssueSeverity.Warning,
                            rulename,
                            rulesuggCRS,
                            $"GEO geometry '{serializationAsn.IndividualExpression.GetIRI()}' should have its {GEOValidatorHelper.GetShortName(serializationProperty)} serialization converted to WGS84, longitude first: '{serializationAsn.Literal.Value}'"));
                    }
                    catch (Exception)
                    {
                        //The literal gives no shape at all, as with a typing error or a ring that does not close
                        issues.Add(new OWLIssue(
                            OWLEnums.OWLIssueSeverity.Warning,
                            rulename,
                            rulesuggUnreadable,
                            $"GEO geometry '{serializationAsn.IndividualExpression.GetIRI()}' should have its {GEOValidatorHelper.GetShortName(serializationProperty)} serialization rewritten, since it cannot be read: '{serializationAsn.Literal.Value}'"));
                    }
                }

            //The W3C coordinates of a feature pass the same reading too, half a position included
            GEOHelper.GEOGeometryReader geometryReader = new GEOHelper.GEOGeometryReader(knowledgeContext);
            foreach (RDFResource featureUri in geometryReader.latitudes.Concat(geometryReader.longitudes).Select(coordinates => coordinates.Key).Distinct())
            {
                //Coordinates giving no point leave the feature without the position they were written for
                if (geometryReader.GetPosition(featureUri) == null)
                    issues.Add(new OWLIssue(
                        OWLEnums.OWLIssueSeverity.Warning,
                        rulename,
                        rulesuggPosition,
                        $"GEO feature '{featureUri}' should have its W3C coordinates rewritten as one latitude and one longitude in decimal degrees"));
            }

            //The serializations go to the validator, which reports them under this rule
            return Task.FromResult(issues);
        }
    }
}