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
using RDFSharp.Model;
using RDFSharp.Query;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;

namespace OWLSharp.Extensions.TIME
{
    /// <summary>
    /// Temporal engine of OWLSharp: it can declare, analyze and correlate OWL-TIME features
    /// </summary>
    public static class TIMEHelper
    {
        #region Helper (Initializer, Declarer)
        /// <summary>
        /// Imports the OWL-TIME, THORS and Gregorian T-BOX into the working ontology
        /// </summary>
        /// <param name="ontology">The ontology opting in to OWL-TIME support</param>
        public static async Task InitializeTIMEAsync(this OWLOntology ontology)
        {
            #region Guards
            if (ontology == null)
                return;
            #endregion

            //Axioms are shared with every initialized ontology and flagged as imports, exactly as ImportAsync does with its cache
            foreach ((string[] importIRIs, OWLOntology embeddedOntology) in await EmbeddedOntologiesLazy.Value)
            {
                //An embedded ontology already imported, by an earlier initialization or by ImportAsync, would get its axioms twice
                if (importIRIs.Any(importIRI => ontology.Imports.Any(import => string.Equals(import.IRI, importIRI, StringComparison.Ordinal))))
                    continue;

                //The import declarations tell exporters and reasoners which ontologies the T-BOX axioms come from
                foreach (string importIRI in importIRIs)
                    ontology.Imports.Add(new OWLImport(new RDFResource(importIRI)));

                //Prefixes are offered to the working ontology only when it has not bound that name already
                foreach (OWLPrefix embeddedPrefix in embeddedOntology.Prefixes.Where(embeddedPrefix => !ontology.Prefixes.Any(prefix => string.Equals(prefix.Name, embeddedPrefix.Name, StringComparison.OrdinalIgnoreCase))))
                    ontology.Prefixes.Add(embeddedPrefix);

                //Flagged as imports, the T-BOX axioms stay out of exports that do not ask for imports
                embeddedOntology.DeclarationAxioms.ForEach(axiom => { axiom.IsImport = true; ontology.DeclarationAxioms.Add(axiom); });
                embeddedOntology.ClassAxioms.ForEach(axiom => { axiom.IsImport = true; ontology.ClassAxioms.Add(axiom); });
                embeddedOntology.ObjectPropertyAxioms.ForEach(axiom => { axiom.IsImport = true; ontology.ObjectPropertyAxioms.Add(axiom); });
                embeddedOntology.DataPropertyAxioms.ForEach(axiom => { axiom.IsImport = true; ontology.DataPropertyAxioms.Add(axiom); });
                embeddedOntology.DatatypeDefinitionAxioms.ForEach(axiom => { axiom.IsImport = true; ontology.DatatypeDefinitionAxioms.Add(axiom); });
                embeddedOntology.KeyAxioms.ForEach(axiom => { axiom.IsImport = true; ontology.KeyAxioms.Add(axiom); });
                embeddedOntology.AssertionAxioms.ForEach(axiom => { axiom.IsImport = true; ontology.AssertionAxioms.Add(axiom); });
                embeddedOntology.AnnotationAxioms.ForEach(axiom => { axiom.IsImport = true; ontology.AnnotationAxioms.Add(axiom); });
            }
        }

        /// <summary>
        /// Reads the given graph into an ontology together with the OWL-TIME, THORS and Gregorian T-BOX
        /// </summary>
        /// <param name="graph">The graph to be read, which gets an anonymous ontology header if it has none</param>
        /// <exception cref="OWLException"></exception>
        public static async Task<OWLOntology> InitializeTIMEAsync(this RDFGraph graph)
        {
            #region Guards
            if (graph == null)
                return null;
            #endregion

            //Ensure to give the ontology header, otherwise the whole ontology reading will fail
            RDFResource ontologyIRI = (RDFResource)(await graph.SelectTriplesAsync(p: RDFVocabulary.RDF.TYPE, o: RDFVocabulary.OWL.ONTOLOGY)).FirstOrDefault()?.Subject;
            if (ontologyIRI == null)
            {
                ontologyIRI = new RDFResource();
                await graph.AddTripleAsync(new RDFTriple(ontologyIRI, RDFVocabulary.RDF.TYPE, RDFVocabulary.OWL.ONTOLOGY));
            }

            //Build a graph with the embedded OWL-TIME ontologies
            RDFGraph vocabularyGraph = await (await (await ReadEmbeddedGraphAsync("time.ttl")).UnionWithAsync(await ReadEmbeddedGraphAsync("gregorian.ttl"))).UnionWithAsync(await ReadEmbeddedGraphAsync("thors.ttl"));

            //Declare their imports, so that initializing the ontology again will not give it the T-BOX twice
            await vocabularyGraph.AddTripleAsync(new RDFTriple(ontologyIRI, RDFVocabulary.OWL.IMPORTS, new RDFResource(RDFVocabulary.TIME.DEREFERENCE_URI)));
            await vocabularyGraph.AddTripleAsync(new RDFTriple(ontologyIRI, RDFVocabulary.OWL.IMPORTS, new RDFResource(RDFVocabulary.TIME.GREG.DEREFERENCE_URI)));
            await vocabularyGraph.AddTripleAsync(new RDFTriple(ontologyIRI, RDFVocabulary.OWL.IMPORTS, new RDFResource(RDFVocabulary.TIME.THORS.DEREFERENCE_URI)));

            //Then give it to the input graph, so that the ontology reading will proceed
            return await OWLOntology.FromRDFGraphAsync(await graph.UnionWithAsync(vocabularyGraph));
        }

        /// <summary>
        /// Injects the A-BOX axioms for declaring the existence of a temporal feature having the given name and the given instant encoding
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static OWLOntology DeclareInstantFeature(this OWLOntology ontology, RDFResource featureUri, TIMEInstant timeInstant)
        {
            #region Guards
            if (featureUri == null)
                throw new OWLException($"Cannot declare temporal instant because given '{nameof(featureUri)}' parameter is null");
            if (timeInstant == null)
                throw new OWLException($"Cannot declare temporal instant because given '{nameof(timeInstant)}' parameter is null");
            #endregion

            ontology.DeclareEntity(new OWLNamedIndividual(featureUri));
            ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
                RDFVocabulary.TIME.HAS_TIME.ToEntity<OWLObjectProperty>(),
                new OWLNamedIndividual(featureUri),
                new OWLNamedIndividual(timeInstant)));
            ontology.DeclareInstantFeatureInternal(timeInstant);

            return ontology;
        }
        internal static OWLOntology DeclareInstantFeatureInternal(this OWLOntology ontology, TIMEInstant timeInstant)
        {
            ontology.DeclareEntity(new OWLNamedIndividual(timeInstant));
            ontology.DeclareAssertionAxiom(new OWLClassAssertion(
                RDFVocabulary.TIME.INSTANT.ToEntity<OWLClass>(),
                new OWLNamedIndividual(timeInstant)));

            //Add knowledge to the A-BOX (time:inXSDDateTimeStamp)
            if (timeInstant.DateTime.HasValue)
            {
                ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
                    RDFVocabulary.TIME.IN_XSD_DATETIMESTAMP.ToEntity<OWLDataProperty>(),
                    new OWLNamedIndividual(timeInstant),
                    new OWLLiteral(new RDFTypedLiteral(XmlConvert.ToString(timeInstant.DateTime.Value.ToUniversalTime(), "yyyy-MM-ddTHH:mm:ssZ"), RDFModelEnums.RDFDatatypes.XSD_DATETIMESTAMP))));
            }

            //Add knowledge to the A-BOX (time:inDateTime)
            if (timeInstant.Description != null)
            {
                ontology.DeclareEntity(new OWLNamedIndividual(timeInstant.Description));
                ontology.DeclareEntity(new OWLNamedIndividual(timeInstant.Description.Coordinate.Metadata.UnitType));
                ontology.DeclareEntity(new OWLNamedIndividual(timeInstant.Description.Coordinate.Metadata.TRS));
                ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
                    RDFVocabulary.TIME.IN_DATETIME.ToEntity<OWLObjectProperty>(),
                    new OWLNamedIndividual(timeInstant),
                    new OWLNamedIndividual(timeInstant.Description)));
                ontology.DeclareAssertionAxiom(new OWLClassAssertion(
                    RDFVocabulary.TIME.GENERAL_DATETIME_DESCRIPTION.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(timeInstant.Description)));
                ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
                    RDFVocabulary.TIME.UNIT_TYPE.ToEntity<OWLObjectProperty>(),
                    new OWLNamedIndividual(timeInstant.Description),
                    new OWLNamedIndividual(timeInstant.Description.Coordinate.Metadata.UnitType)));
                ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
                    RDFVocabulary.TIME.HAS_TRS.ToEntity<OWLObjectProperty>(),
                    new OWLNamedIndividual(timeInstant.Description),
                    new OWLNamedIndividual(timeInstant.Description.Coordinate.Metadata.TRS)));
                ontology.DeclareAssertionAxiom(new OWLClassAssertion(
                    RDFVocabulary.TIME.TEMPORAL_UNIT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(timeInstant.Description.Coordinate.Metadata.UnitType)));
                ontology.DeclareAssertionAxiom(new OWLClassAssertion(
                    RDFVocabulary.TIME.TRS.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(timeInstant.Description.Coordinate.Metadata.TRS)));

                if (timeInstant.Description.Coordinate.Year.HasValue)
                    ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
                        RDFVocabulary.TIME.YEAR.ToEntity<OWLDataProperty>(),
                        new OWLNamedIndividual(timeInstant.Description),
                        new OWLLiteral(new RDFTypedLiteral($"{Convert.ToString(timeInstant.Description.Coordinate.Year, CultureInfo.InvariantCulture)}", RDFModelEnums.RDFDatatypes.XSD_DECIMAL))));
                if (timeInstant.Description.Coordinate.Month.HasValue)
                    ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
                        RDFVocabulary.TIME.MONTH.ToEntity<OWLDataProperty>(),
                        new OWLNamedIndividual(timeInstant.Description),
                        new OWLLiteral(new RDFTypedLiteral($"{Convert.ToString(timeInstant.Description.Coordinate.Month, CultureInfo.InvariantCulture)}", RDFModelEnums.RDFDatatypes.XSD_DECIMAL))));
                if (timeInstant.Description.Coordinate.Day.HasValue)
                    ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
                        RDFVocabulary.TIME.DAY.ToEntity<OWLDataProperty>(),
                        new OWLNamedIndividual(timeInstant.Description),
                        new OWLLiteral(new RDFTypedLiteral($"{Convert.ToString(timeInstant.Description.Coordinate.Day, CultureInfo.InvariantCulture)}", RDFModelEnums.RDFDatatypes.XSD_DECIMAL))));
                if (timeInstant.Description.Coordinate.Hour.HasValue)
                    ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
                        RDFVocabulary.TIME.HOUR.ToEntity<OWLDataProperty>(),
                        new OWLNamedIndividual(timeInstant.Description),
                        new OWLLiteral(new RDFTypedLiteral($"{Convert.ToString(timeInstant.Description.Coordinate.Hour, CultureInfo.InvariantCulture)}", RDFModelEnums.RDFDatatypes.XSD_DECIMAL))));
                if (timeInstant.Description.Coordinate.Minute.HasValue)
                    ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
                        RDFVocabulary.TIME.MINUTE.ToEntity<OWLDataProperty>(),
                        new OWLNamedIndividual(timeInstant.Description),
                        new OWLLiteral(new RDFTypedLiteral($"{Convert.ToString(timeInstant.Description.Coordinate.Minute, CultureInfo.InvariantCulture)}", RDFModelEnums.RDFDatatypes.XSD_DECIMAL))));
                if (timeInstant.Description.Coordinate.Second.HasValue)
                    ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
                        RDFVocabulary.TIME.SECOND.ToEntity<OWLDataProperty>(),
                        new OWLNamedIndividual(timeInstant.Description),
                        new OWLLiteral(new RDFTypedLiteral($"{Convert.ToString(timeInstant.Description.Coordinate.Second, CultureInfo.InvariantCulture)}", RDFModelEnums.RDFDatatypes.XSD_DECIMAL))));

                if (timeInstant.Description.Coordinate.Metadata.MonthOfYear != null)
                {
                    ontology.DeclareEntity(new OWLNamedIndividual(timeInstant.Description.Coordinate.Metadata.MonthOfYear));
                    ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
                        RDFVocabulary.TIME.MONTH_OF_YEAR.ToEntity<OWLObjectProperty>(),
                        new OWLNamedIndividual(timeInstant.Description),
                        new OWLNamedIndividual(timeInstant.Description.Coordinate.Metadata.MonthOfYear)));
                }
                if (timeInstant.Description.Coordinate.Metadata.DayOfWeek != null)
                {
                    ontology.DeclareEntity(new OWLNamedIndividual(timeInstant.Description.Coordinate.Metadata.DayOfWeek));
                    ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
                        RDFVocabulary.TIME.DAY_OF_WEEK.ToEntity<OWLObjectProperty>(),
                        new OWLNamedIndividual(timeInstant.Description),
                        new OWLNamedIndividual(timeInstant.Description.Coordinate.Metadata.DayOfWeek)));
                }
                if (timeInstant.Description.Coordinate.Metadata.DayOfYear.HasValue)
                    ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
                        RDFVocabulary.TIME.DAY_OF_YEAR.ToEntity<OWLDataProperty>(),
                        new OWLNamedIndividual(timeInstant.Description),
                        new OWLLiteral(new RDFTypedLiteral($"{Convert.ToString(timeInstant.Description.Coordinate.Metadata.DayOfYear, CultureInfo.InvariantCulture)}", RDFModelEnums.RDFDatatypes.XSD_NONNEGATIVEINTEGER))));
            }

            //Add knowledge to the A-BOX (time:inTimePosition)
            if (timeInstant.Position != null)
            {
                ontology.DeclareEntity(new OWLNamedIndividual(timeInstant.Position));
                ontology.DeclareEntity(new OWLNamedIndividual(timeInstant.Position.TRS));
                ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
                    RDFVocabulary.TIME.IN_TIME_POSITION.ToEntity<OWLObjectProperty>(),
                    new OWLNamedIndividual(timeInstant),
                    new OWLNamedIndividual(timeInstant.Position)));
                ontology.DeclareAssertionAxiom(new OWLClassAssertion(
                    RDFVocabulary.TIME.TIME_POSITION.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(timeInstant.Position)));
                ontology.DeclareAssertionAxiom(new OWLClassAssertion(
                    RDFVocabulary.TIME.TRS.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(timeInstant.Position.TRS)));
                ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
                    RDFVocabulary.TIME.HAS_TRS.ToEntity<OWLObjectProperty>(),
                    new OWLNamedIndividual(timeInstant.Position),
                    new OWLNamedIndividual(timeInstant.Position.TRS)));

                //OWL-TIME makes time:nominalPosition a string: it holds the IRI of the named interval, so that the reader can still place the instant on it
                if (timeInstant.Position.IsNominal)
                {
                    ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
                        RDFVocabulary.TIME.NOMINAL_POSITION.ToEntity<OWLDataProperty>(),
                        new OWLNamedIndividual(timeInstant.Position),
                        new OWLLiteral(new RDFTypedLiteral(timeInstant.Position.NominalValue.ToString(), RDFModelEnums.RDFDatatypes.XSD_STRING))));
                }
                else
                {
                    ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
                        RDFVocabulary.TIME.NUMERIC_POSITION.ToEntity<OWLDataProperty>(),
                        new OWLNamedIndividual(timeInstant.Position),
                        new OWLLiteral(new RDFTypedLiteral($"{Convert.ToString(timeInstant.Position.NumericValue, CultureInfo.InvariantCulture)}", RDFModelEnums.RDFDatatypes.XSD_DOUBLE))));
                }

                if (timeInstant.Position.PositionalUncertainty != null)
                {
                    ontology.DeclareEntity(new OWLNamedIndividual(timeInstant.Position.PositionalUncertainty));
                    ontology.DeclareEntity(new OWLNamedIndividual(timeInstant.Position.PositionalUncertainty.UnitType));
                    ontology.DeclareAssertionAxiom(new OWLClassAssertion(
                        RDFVocabulary.TIME.DURATION.ToEntity<OWLClass>(),
                        new OWLNamedIndividual(timeInstant.Position.PositionalUncertainty)));
                    ontology.DeclareAssertionAxiom(new OWLClassAssertion(
                        RDFVocabulary.TIME.TEMPORAL_UNIT.ToEntity<OWLClass>(),
                        new OWLNamedIndividual(timeInstant.Position.PositionalUncertainty.UnitType)));
                    ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
                        RDFVocabulary.TIME.THORS.POSITIONAL_UNCERTAINTY.ToEntity<OWLObjectProperty>(),
                        new OWLNamedIndividual(timeInstant.Position),
                        new OWLNamedIndividual(timeInstant.Position.PositionalUncertainty)));
                    ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
                        RDFVocabulary.TIME.UNIT_TYPE.ToEntity<OWLObjectProperty>(),
                        new OWLNamedIndividual(timeInstant.Position.PositionalUncertainty),
                        new OWLNamedIndividual(timeInstant.Position.PositionalUncertainty.UnitType)));
                    ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
                        RDFVocabulary.TIME.NUMERIC_DURATION.ToEntity<OWLDataProperty>(),
                        new OWLNamedIndividual(timeInstant.Position.PositionalUncertainty),
                        new OWLLiteral(new RDFTypedLiteral($"{Convert.ToString(timeInstant.Position.PositionalUncertainty.Value, CultureInfo.InvariantCulture)}", RDFModelEnums.RDFDatatypes.XSD_DOUBLE))));
                }
            }

            return ontology;
        }

        /// <summary>
        /// Injects the A-BOX axioms for declaring the existence of a temporal feature having the given name and the given interval encoding
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static OWLOntology DeclareIntervalFeature(this OWLOntology ontology, RDFResource featureUri, TIMEInterval timeInterval)
        {
            #region Guards
            if (featureUri == null)
                throw new OWLException($"Cannot declare temporal interval because given '{nameof(featureUri)}' parameter is null");
            if (timeInterval == null)
                throw new OWLException($"Cannot declare temporal interval because given '{nameof(timeInterval)}' parameter is null");
            #endregion

            //Add knowledge to the A-BOX
            ontology.DeclareEntity(new OWLNamedIndividual(featureUri));
            ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
                RDFVocabulary.TIME.HAS_TIME.ToEntity<OWLObjectProperty>(),
                new OWLNamedIndividual(featureUri),
                new OWLNamedIndividual(timeInterval)));
            ontology.DeclareIntervalFeatureInternal(timeInterval);

            return ontology;
        }
        internal static OWLOntology DeclareIntervalFeatureInternal(this OWLOntology ontology, TIMEInterval timeInterval)
        {
            //Add knowledge to the A-BOX
            ontology.DeclareEntity(new OWLNamedIndividual(timeInterval));
            ontology.DeclareAssertionAxiom(new OWLClassAssertion(
                RDFVocabulary.TIME.INTERVAL.ToEntity<OWLClass>(),
                new OWLNamedIndividual(timeInterval)));

            //Add knowledge to the A-BOX (time:hasXSDDuration)
            if (timeInterval.TimeSpan.HasValue)
            {
                ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
                    RDFVocabulary.TIME.HAS_XSD_DURATION.ToEntity<OWLDataProperty>(),
                    new OWLNamedIndividual(timeInterval),
                    new OWLLiteral(new RDFTypedLiteral($"{XmlConvert.ToString(timeInterval.TimeSpan.Value)}", RDFModelEnums.RDFDatatypes.XSD_DURATION))));
            }

            //Add knowledge to the A-BOX (time:hasBeginning)
            if (timeInterval.Beginning != null)
            {
                ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
                    RDFVocabulary.TIME.HAS_BEGINNING.ToEntity<OWLObjectProperty>(),
                    new OWLNamedIndividual(timeInterval),
                    new OWLNamedIndividual(timeInterval.Beginning)));
                ontology.DeclareInstantFeatureInternal(timeInterval.Beginning);
            }

            //Add knowledge to the A-BOX (time:hasEnd)
            if (timeInterval.End != null)
            {
                ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
                    RDFVocabulary.TIME.HAS_END.ToEntity<OWLObjectProperty>(),
                    new OWLNamedIndividual(timeInterval),
                    new OWLNamedIndividual(timeInterval.End)));
                ontology.DeclareInstantFeatureInternal(timeInterval.End);
            }

            //Add knowledge to the A-BOX (time:hasDurationDescription)
            if (timeInterval.Description != null)
            {
                ontology.DeclareEntity(new OWLNamedIndividual(timeInterval.Description));
                ontology.DeclareEntity(new OWLNamedIndividual(timeInterval.Description.Extent.Metadata.TRS));
                ontology.DeclareAssertionAxiom(new OWLClassAssertion(
                    RDFVocabulary.TIME.GENERAL_DURATION_DESCRIPTION.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(timeInterval.Description)));
                ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
                    RDFVocabulary.TIME.HAS_DURATION_DESCRIPTION.ToEntity<OWLObjectProperty>(),
                    new OWLNamedIndividual(timeInterval),
                    new OWLNamedIndividual(timeInterval.Description)));
                ontology.DeclareAssertionAxiom(new OWLClassAssertion(
                    RDFVocabulary.TIME.TRS.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(timeInterval.Description.Extent.Metadata.TRS)));
                ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
                    RDFVocabulary.TIME.HAS_TRS.ToEntity<OWLObjectProperty>(),
                    new OWLNamedIndividual(timeInterval.Description),
                    new OWLNamedIndividual(timeInterval.Description.Extent.Metadata.TRS)));

                if (timeInterval.Description.Extent.Years.HasValue)
                    ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
                        RDFVocabulary.TIME.YEARS.ToEntity<OWLDataProperty>(),
                        new OWLNamedIndividual(timeInterval.Description),
                        new OWLLiteral(new RDFTypedLiteral($"{Convert.ToString(timeInterval.Description.Extent.Years, CultureInfo.InvariantCulture)}", RDFModelEnums.RDFDatatypes.XSD_DECIMAL))));
                if (timeInterval.Description.Extent.Months.HasValue)
                    ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
                        RDFVocabulary.TIME.MONTHS.ToEntity<OWLDataProperty>(),
                        new OWLNamedIndividual(timeInterval.Description),
                        new OWLLiteral(new RDFTypedLiteral($"{Convert.ToString(timeInterval.Description.Extent.Months, CultureInfo.InvariantCulture)}", RDFModelEnums.RDFDatatypes.XSD_DECIMAL))));
                if (timeInterval.Description.Extent.Weeks.HasValue)
                    ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
                        RDFVocabulary.TIME.WEEKS.ToEntity<OWLDataProperty>(),
                        new OWLNamedIndividual(timeInterval.Description),
                        new OWLLiteral(new RDFTypedLiteral($"{Convert.ToString(timeInterval.Description.Extent.Weeks, CultureInfo.InvariantCulture)}", RDFModelEnums.RDFDatatypes.XSD_DECIMAL))));
                if (timeInterval.Description.Extent.Days.HasValue)
                    ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
                        RDFVocabulary.TIME.DAYS.ToEntity<OWLDataProperty>(),
                        new OWLNamedIndividual(timeInterval.Description),
                        new OWLLiteral(new RDFTypedLiteral($"{Convert.ToString(timeInterval.Description.Extent.Days, CultureInfo.InvariantCulture)}", RDFModelEnums.RDFDatatypes.XSD_DECIMAL))));
                if (timeInterval.Description.Extent.Hours.HasValue)
                    ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
                        RDFVocabulary.TIME.HOURS.ToEntity<OWLDataProperty>(),
                        new OWLNamedIndividual(timeInterval.Description),
                        new OWLLiteral(new RDFTypedLiteral($"{Convert.ToString(timeInterval.Description.Extent.Hours, CultureInfo.InvariantCulture)}", RDFModelEnums.RDFDatatypes.XSD_DECIMAL))));
                if (timeInterval.Description.Extent.Minutes.HasValue)
                    ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
                        RDFVocabulary.TIME.MINUTES.ToEntity<OWLDataProperty>(),
                        new OWLNamedIndividual(timeInterval.Description),
                        new OWLLiteral(new RDFTypedLiteral($"{Convert.ToString(timeInterval.Description.Extent.Minutes, CultureInfo.InvariantCulture)}", RDFModelEnums.RDFDatatypes.XSD_DECIMAL))));
                if (timeInterval.Description.Extent.Seconds.HasValue)
                    ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
                        RDFVocabulary.TIME.SECONDS.ToEntity<OWLDataProperty>(),
                        new OWLNamedIndividual(timeInterval.Description),
                        new OWLLiteral(new RDFTypedLiteral($"{Convert.ToString(timeInterval.Description.Extent.Seconds, CultureInfo.InvariantCulture)}", RDFModelEnums.RDFDatatypes.XSD_DECIMAL))));
            }

            //Add knowledge to the A-BOX (time:hasDuration)
            if (timeInterval.Duration != null)
            {
                ontology.DeclareEntity(new OWLNamedIndividual(timeInterval.Duration));
                ontology.DeclareEntity(new OWLNamedIndividual(timeInterval.Duration.UnitType));
                ontology.DeclareAssertionAxiom(new OWLClassAssertion(
                    RDFVocabulary.TIME.DURATION.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(timeInterval.Duration)));
                ontology.DeclareAssertionAxiom(new OWLClassAssertion(
                    RDFVocabulary.TIME.TEMPORAL_UNIT.ToEntity<OWLClass>(),
                    new OWLNamedIndividual(timeInterval.Duration.UnitType)));
                ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
                    RDFVocabulary.TIME.HAS_DURATION.ToEntity<OWLObjectProperty>(),
                    new OWLNamedIndividual(timeInterval),
                    new OWLNamedIndividual(timeInterval.Duration)));
                ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
                    RDFVocabulary.TIME.UNIT_TYPE.ToEntity<OWLObjectProperty>(),
                    new OWLNamedIndividual(timeInterval.Duration),
                    new OWLNamedIndividual(timeInterval.Duration.UnitType)));
                ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
                    RDFVocabulary.TIME.NUMERIC_DURATION.ToEntity<OWLDataProperty>(),
                    new OWLNamedIndividual(timeInterval.Duration),
                    new OWLLiteral(new RDFTypedLiteral($"{Convert.ToString(timeInterval.Duration.Value, CultureInfo.InvariantCulture)}", RDFModelEnums.RDFDatatypes.XSD_DOUBLE))));
            }

            return ontology;
        }
        #endregion

        #region Analyzer (Getter)
        /// <summary>
        /// Gets the temporal representation of the given feature
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static List<TIMEEntity> GetTemporalFeature(this OWLOntology ontology, RDFResource featureURI)
        {
            #region Guards
            if (featureURI == null)
                throw new OWLException($"Cannot get temporal dimension of feature because given '{nameof(featureURI)}' parameter is null");
            #endregion

            //The times of the feature, as instants and intervals with all the ontology says about them
            List<TIMEEntity> temporalExtentOfFeature = new List<TIMEEntity>();

            //A missing ontology says nothing about the feature
            if (ontology == null)
                return temporalExtentOfFeature;

            //The assertions are indexed once for the whole feature, however many instants and intervals it has
            TIMEOntologyReader ontologyReader = new TIMEOntologyReader(ontology);

            //time:hasTime leads to the times of the feature, through its sub-properties too (time:hasBeginning, time:hasEnd and those of the vocabulary)
            foreach (RDFResource temporalEntityIRI in ontologyReader.GetRelatedIndividuals(featureURI, RDFVocabulary.TIME.HAS_TIME))
            {
                //An individual asserted a time:Instant is rebuilt with every encoding of its position
                if (ontologyReader.IsIndividualOf(temporalEntityIRI, RDFVocabulary.TIME.INSTANT))
                    temporalExtentOfFeature.Add(ReadInstant(ontologyReader, temporalEntityIRI));

                //An individual asserted a time:Interval is rebuilt with its length, its description and the extremes it asserts
                else if (ontologyReader.IsIndividualOf(temporalEntityIRI, RDFVocabulary.TIME.INTERVAL))
                    temporalExtentOfFeature.Add(ReadInterval(ontologyReader, temporalEntityIRI));
            }

            //The times go back in the order the ontology asserts them
            return temporalExtentOfFeature;
        }

        /// <summary>
        /// Gets the temporal coordinate of the given instant feature, according to the given calendar TRS
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static TIMECoordinate GetCoordinateOfInstant(this OWLOntology ontology, RDFResource timeInstantURI, TIMECalendarReferenceSystem calendarTRS=null)
        {
            #region Guards
            if (timeInstantURI == null)
                throw new OWLException($"Cannot get temporal coordinate of instant because given '{nameof(timeInstantURI)}' parameter is null");
            if (calendarTRS == null)
                calendarTRS = TIMECalendarReferenceSystem.Gregorian;
            #endregion

            //A missing ontology places no instant
            if (ontology == null)
                return null;

            //The instant is rebuilt from one indexing of the assertions, then its most precise encoding gives the coordinate in the requested calendar
            TIMEOntologyReader ontologyReader = new TIMEOntologyReader(ontology);
            return ReadCoordinateOfInstant(ontologyReader, ReadInstant(ontologyReader, timeInstantURI), calendarTRS, new HashSet<long>());
        }

        /// <summary>
        /// Gets the temporal extent of the given interval feature, according to the given calendar TRS
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static TIMEExtent GetExtentOfInterval(this OWLOntology ontology, RDFResource timeIntervalURI, TIMECalendarReferenceSystem calendarTRS=null)
        {
            #region Guards
            if (timeIntervalURI == null)
                throw new OWLException($"Cannot get temporal extent of interval because given '{nameof(timeIntervalURI)}' parameter is null");
            if (calendarTRS == null)
                calendarTRS = TIMECalendarReferenceSystem.Gregorian;
            #endregion

            //A missing ontology measures no interval
            if (ontology == null)
                return null;

            //The interval is measured from one indexing of the assertions, whichever of its encodings gives the length
            TIMEOntologyReader ontologyReader = new TIMEOntologyReader(ontology);
            TIMEInterval timeInterval = new TIMEInterval(timeIntervalURI);

            //An xsd:duration states the length outright
            FillValueOfInterval(ontologyReader, timeInterval);
            if (timeInterval.TimeSpan.HasValue)
                return TIMEConverter.NormalizeExtent(new TIMEExtent(timeInterval.TimeSpan.Value), calendarTRS);

            //A duration description states it field by field
            FillDescriptionOfInterval(ontologyReader, timeInterval);
            if (timeInterval.Description != null)
                return TIMEConverter.NormalizeExtent(timeInterval.Description.Extent, calendarTRS);

            //A numeric duration states it as an amount of one unit
            FillDurationOfInterval(ontologyReader, timeInterval);
            if (timeInterval.Duration != null)
            {
                #region Guards
                //The unit must be in the registry, which knows how much time it spans
                if (!TIMEUnitTypeRegistry.ContainsUnitType(timeInterval.Duration.UnitType))
                    throw new OWLException($"Cannot get extent from interval because UnitType '{timeInterval.Duration.UnitType}' is unknown. Please register it into TIMEUnitTypeRegistry.");
                #endregion

                //The amount is spread over the fields of the requested calendar
                TIMEUnit durationUnit = TIMEUnitTypeRegistry.Instance.UnitTypes[timeInterval.Duration.UnitType.ToString()];
                return TIMEConverter.NormalizeExtent(
                        TIMEConverter.DurationToExtent(timeInterval.Duration.Value, durationUnit, calendarTRS), calendarTRS);
            }

            //Otherwise the interval spans from its beginning to its end, wherever the ontology places them
            TIMECoordinate beginningCoordinate = ReadExtremeCoordinate(ontologyReader, timeIntervalURI, true, calendarTRS);
            TIMECoordinate endCoordinate = ReadExtremeCoordinate(ontologyReader, timeIntervalURI, false, calendarTRS);
            if (beginningCoordinate != null && endCoordinate != null)
                return TIMEConverter.ExtentBetweenCoordinates(beginningCoordinate, endCoordinate, calendarTRS);

            //An interval with no length and no extremes the library can place has no extent
            return null;
        }

        /// <summary>
        /// Gets the temporal coordinate representing the beginning of the given interval feature, according to the given calendar TRS
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static TIMECoordinate GetBeginningOfInterval(this OWLOntology ontology, RDFResource timeIntervalURI, TIMECalendarReferenceSystem calendarTRS=null)
        {
            #region Guards
            if (timeIntervalURI == null)
                throw new OWLException($"Cannot get beginning of interval because given '{nameof(timeIntervalURI)}' parameter is null");
            if (calendarTRS == null)
                calendarTRS = TIMECalendarReferenceSystem.Gregorian;
            #endregion

            //A missing ontology places no beginning; otherwise the beginning comes from one indexing of the assertions
            return ontology == null ? null : ReadExtremeCoordinate(new TIMEOntologyReader(ontology), timeIntervalURI, true, calendarTRS);
        }

        /// <summary>
        /// Gets the temporal coordinate representing the end of the given interval feature, according to the given calendar TRS
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static TIMECoordinate GetEndOfInterval(this OWLOntology ontology, RDFResource timeIntervalURI, TIMECalendarReferenceSystem calendarTRS=null)
        {
            #region Guards
            if (timeIntervalURI == null)
                throw new OWLException($"Cannot get end of interval because given '{nameof(timeIntervalURI)}' parameter is null");
            if (calendarTRS == null)
                calendarTRS = TIMECalendarReferenceSystem.Gregorian;
            #endregion

            //A missing ontology places no end; otherwise the end comes from one indexing of the assertions
            return ontology == null ? null : ReadExtremeCoordinate(new TIMEOntologyReader(ontology), timeIntervalURI, false, calendarTRS);
        }
        #endregion

        #region Utilities
        /// <summary>
        /// Reads the temporal knowledge of an ontology for one question, from one indexing of its assertions.
        /// </summary>
        /// <remarks>The reader lives as long as the question: a later question reads the ontology as it stands then.</remarks>
        private sealed class TIMEOntologyReader
        {
            //The assertions of the ontology indexed by property: each index below reads only the assertions of the property it serves
            private readonly OWLKnowledgeContext knowledgeContext;

            //The members of each class asked about so far, by class: recognizing an instant or an interval does not read the A-BOX again
            private readonly Dictionary<long, HashSet<long>> classMembers = new Dictionary<long, HashSet<long>>();

            //The individuals each individual reaches through an object property read from its subject, by property: a hop along a chain of intervals is a lookup
            private readonly Dictionary<long, ILookup<long, RDFResource>> forwardRelations = new Dictionary<long, ILookup<long, RDFResource>>();

            //The same relations read from their object, by property, for the Allen relations asserted on the other interval
            private readonly Dictionary<long, ILookup<long, RDFResource>> backwardRelations = new Dictionary<long, ILookup<long, RDFResource>>();

            //The literals of each individual for a data property, by property
            private readonly Dictionary<long, ILookup<long, RDFLiteral>> dataValues = new Dictionary<long, ILookup<long, RDFLiteral>>();

            /// <summary>
            /// Prepares the reading of the given ontology.
            /// </summary>
            internal TIMEOntologyReader(OWLOntology ontology)
                //Nothing is read yet: each property and each class is indexed when a question first needs it
                => knowledgeContext = new OWLKnowledgeContext(ontology);

            /// <summary>
            /// Tells whether the given individual is a member of the given class, asserted or entailed through the T-BOX.
            /// </summary>
            internal bool IsIndividualOf(RDFResource individual, RDFResource owlClass)
            {
                //The members of a class are worked out at its first test, then each test is a lookup
                if (!classMembers.TryGetValue(owlClass.PatternMemberID, out HashSet<long> memberIDs))
                {
                    memberIDs = new HashSet<long>(OWLAssertionAxiomHelper.GetIndividualsOf(knowledgeContext.Ontology, owlClass.ToEntity<OWLClass>(), true, knowledgeContext)
                                                                         .Select(member => member.GetIRI().PatternMemberID));
                    classMembers.Add(owlClass.PatternMemberID, memberIDs);
                }

                //The individual must be a member of the class: the range of a property of OWL-TIME never stands for its type
                return memberIDs.Contains(individual.PatternMemberID);
            }

            /// <summary>
            /// Gives the individuals the given one is related to through the given object property, read from its subject or from its object.
            /// </summary>
            internal List<RDFResource> GetRelatedIndividuals(RDFResource individual, RDFResource objectProperty, bool readBackwards=false)
            {
                //Each property is indexed in both directions at its first reading, then each reading is a lookup
                Dictionary<long, ILookup<long, RDFResource>> relations = readBackwards ? backwardRelations : forwardRelations;
                if (!relations.ContainsKey(objectProperty.PatternMemberID))
                    IndexRelations(objectProperty);

                //The related individuals, in the order of the assertions
                return relations[objectProperty.PatternMemberID][individual.PatternMemberID].ToList();
            }

            /// <summary>
            /// Gives the literal the given individual has for the given data property: null when it has none.
            /// </summary>
            internal RDFLiteral GetLiteral(RDFResource individual, RDFResource dataProperty)
            {
                //Each data property is indexed by individual at its first reading, then each reading is a lookup
                if (!dataValues.TryGetValue(dataProperty.PatternMemberID, out ILookup<long, RDFLiteral> literalsByIndividual))
                {
                    literalsByIndividual = knowledgeContext.GetDataAssertions(dataProperty.ToEntity<OWLDataProperty>())
                                                           .ToLookup(assertion => assertion.IndividualExpression.GetIRI().PatternMemberID, assertion => assertion.Literal.GetLiteral());
                    dataValues.Add(dataProperty.PatternMemberID, literalsByIndividual);
                }

                //OWL-TIME allows one value per individual for the properties the library reads: the first one found stands for it
                return literalsByIndividual[individual.PatternMemberID].FirstOrDefault();
            }

            /// <summary>
            /// Gives the number the given individual has for the given data property: null when it has none.
            /// </summary>
            internal double? GetNumber(RDFResource individual, RDFResource dataProperty)
                //A value of another datatype is no quantity: it counts as absent
                => GetLiteral(individual, dataProperty) is RDFTypedLiteral typedLiteral && typedLiteral.HasDecimalDatatype()
                    ? ParseNumber(typedLiteral.Value, individual, dataProperty) : null;

            /// <summary>
            /// Indexes the assertions stating the given object property by the individual on each of their sides.
            /// </summary>
            private void IndexRelations(RDFResource objectProperty)
            {
                //The pairs of related individuals, subject first, each pair once however many assertions state it
                List<RDFResource[]> relatedPairs = new List<RDFResource[]>();
                HashSet<string> relatedPairKeys = new HashSet<string>();

                //A vocabulary may specialize a property of OWL-TIME: the assertions of its sub-properties and equivalent properties state it too
                OWLObjectProperty owlProperty = objectProperty.ToEntity<OWLObjectProperty>();
                foreach (OWLObjectPropertyExpression statingProperty in knowledgeContext.Ontology.GetSubObjectPropertiesOf(owlProperty)
                                                                            .Union(knowledgeContext.Ontology.GetEquivalentObjectProperties(owlProperty))
                                                                            .Prepend(owlProperty))
                {
                    //ObjectInverseOf(P) under the property states it on the assertions of P read the other way round
                    bool statesInverse = statingProperty is OWLObjectInverseOf;
                    foreach (OWLObjectPropertyAssertion assertion in knowledgeContext.GetObjectAssertions(statingProperty))
                    {
                        //The pair is taken in the direction of the property, so that its subject comes first
                        RDFResource subjectIndividual = (statesInverse ? assertion.TargetIndividualExpression : assertion.SourceIndividualExpression).GetIRI();
                        RDFResource objectIndividual = (statesInverse ? assertion.SourceIndividualExpression : assertion.TargetIndividualExpression).GetIRI();
                        if (relatedPairKeys.Add($"{subjectIndividual.PatternMemberID}>{objectIndividual.PatternMemberID}"))
                            relatedPairs.Add(new[] { subjectIndividual, objectIndividual });
                    }
                }

                //The pairs are looked up from their subject when read forward, from their object when read backwards
                forwardRelations.Add(objectProperty.PatternMemberID, relatedPairs.ToLookup(pair => pair[0].PatternMemberID, pair => pair[1]));
                backwardRelations.Add(objectProperty.PatternMemberID, relatedPairs.ToLookup(pair => pair[1].PatternMemberID, pair => pair[0]));
            }
        }

        /// <summary>
        /// Rebuilds the given instant with every encoding of its position the ontology holds.
        /// </summary>
        private static TIMEInstant ReadInstant(TIMEOntologyReader ontologyReader, RDFResource timeInstantURI)
        {
            //The instant keeps its IRI, so that the rebuilt object stands for the individual of the ontology
            TIMEInstant timeInstant = new TIMEInstant(timeInstantURI);

            //An xsd value, a date-time description and a time position may all be there: each one is kept, the coordinate takes the most precise
            FillValueOfInstant(ontologyReader, timeInstant);
            FillDescriptionOfInstant(ontologyReader, timeInstant);
            FillPositionOfInstant(ontologyReader, timeInstant);

            //The instant goes back to the question that reached it
            return timeInstant;
        }

        /// <summary>
        /// Rebuilds the given interval with its length, its description and the extremes it asserts.
        /// </summary>
        private static TIMEInterval ReadInterval(TIMEOntologyReader ontologyReader, RDFResource timeIntervalURI)
        {
            //The interval keeps its IRI, so that the rebuilt object stands for the individual of the ontology
            TIMEInterval timeInterval = new TIMEInterval(timeIntervalURI);

            //Its length may be an xsd:duration, a duration description or a numeric duration: each one is kept
            FillValueOfInterval(ontologyReader, timeInterval);
            FillDescriptionOfInterval(ontologyReader, timeInterval);
            FillDurationOfInterval(ontologyReader, timeInterval);

            //Its extremes are those it asserts: the ones following from Allen relations or descriptions are placed by GetBeginningOfInterval and GetEndOfInterval
            timeInterval.Beginning = ReadAssertedExtremes(ontologyReader, timeIntervalURI, RDFVocabulary.TIME.HAS_BEGINNING).FirstOrDefault();
            timeInterval.End = ReadAssertedExtremes(ontologyReader, timeIntervalURI, RDFVocabulary.TIME.HAS_END).FirstOrDefault();

            //The interval goes back to the question that reached it
            return timeInterval;
        }

        /// <summary>
        /// Reads the xsd value of the given instant, from the most precise of its encodings.
        /// </summary>
        private static void FillValueOfInstant(TIMEOntologyReader ontologyReader, TIMEInstant timeInstant)
        {
            //A stamp carries its offset, a gYear only its year: the first encoding found in this order stands for the instant
            timeInstant.DateTime = ReadDateTime(RDFVocabulary.TIME.IN_XSD_DATETIMESTAMP, RDFModelEnums.RDFDatatypes.XSD_DATETIMESTAMP)
                                    ?? ReadDateTime(RDFVocabulary.TIME.IN_XSD_DATETIME, RDFModelEnums.RDFDatatypes.XSD_DATETIME)
                                    ?? ReadDateTime(RDFVocabulary.TIME.IN_XSD_DATE, RDFModelEnums.RDFDatatypes.XSD_DATE)
                                    ?? ReadDateTime(RDFVocabulary.TIME.IN_XSD_GYEARMONTH, RDFModelEnums.RDFDatatypes.XSD_GYEARMONTH)
                                    ?? ReadDateTime(RDFVocabulary.TIME.IN_XSD_GYEAR, RDFModelEnums.RDFDatatypes.XSD_GYEAR);

            #region Utilities
            DateTime? ReadDateTime(RDFResource dataProperty, RDFModelEnums.RDFDatatypes datatype)
                //A value of another datatype is not the encoding the property carries: it counts as absent
                => ontologyReader.GetLiteral(timeInstant, dataProperty) is RDFTypedLiteral typedLiteral && typedLiteral.Datatype.TargetDatatype.Equals(datatype)
                    ? ParseXSDDateTime(typedLiteral, timeInstant, dataProperty) : null;
            #endregion
        }

        /// <summary>
        /// Reads the date-time description of the given instant.
        /// </summary>
        private static void FillDescriptionOfInstant(TIMEOntologyReader ontologyReader, TIMEInstant timeInstant)
        {
            //time:inDateTime leads to the description, which must be asserted a time:GeneralDateTimeDescription: the first one stands for the instant
            RDFResource descriptionIRI = ontologyReader.GetRelatedIndividuals(timeInstant, RDFVocabulary.TIME.IN_DATETIME)
                                                       .FirstOrDefault(description => ontologyReader.IsIndividualOf(description, RDFVocabulary.TIME.GENERAL_DATETIME_DESCRIPTION));

            //An instant without a description keeps its other encodings
            if (descriptionIRI != null)
                timeInstant.Description = ReadDateTimeDescription(ontologyReader, descriptionIRI);
        }

        /// <summary>
        /// Reads the time position of the given instant, numeric or nominal, with its positional uncertainty.
        /// </summary>
        private static void FillPositionOfInstant(TIMEOntologyReader ontologyReader, TIMEInstant timeInstant)
        {
            //time:inTimePosition leads to the positions, which must be asserted a time:TemporalPosition: the first one with a value stands for the instant
            foreach (RDFResource positionIRI in ontologyReader.GetRelatedIndividuals(timeInstant, RDFVocabulary.TIME.IN_TIME_POSITION)
                                                              .Where(position => ontologyReader.IsIndividualOf(position, RDFVocabulary.TIME.TEMPORAL_POSITION)))
            {
                //A position names its reference system with time:hasTRS; a missing one is taken as the Gregorian calendar
                RDFResource positionTRS = ontologyReader.GetRelatedIndividuals(positionIRI, RDFVocabulary.TIME.HAS_TRS).FirstOrDefault() ?? TIMECalendarReferenceSystem.Gregorian;

                //A time:TimePosition holds a numeric position or a nominal one: the numeric one is read first
                double? numericPosition = ontologyReader.GetNumber(positionIRI, RDFVocabulary.TIME.NUMERIC_POSITION);
                RDFResource nominalPosition = numericPosition.HasValue ? null : ReadNominalPosition(positionIRI);
                TIMEInstantPosition timeInstantPosition = numericPosition.HasValue ? new TIMEInstantPosition(positionIRI, positionTRS, numericPosition.Value)
                                                        : nominalPosition != null ? new TIMEInstantPosition(positionIRI, positionTRS, nominalPosition)
                                                        : null;

                //A position with no value tells nothing: the next one may
                if (timeInstantPosition == null)
                    continue;

                //thors:positionalUncertainty leads to the duration of the uncertainty, which must be asserted a time:Duration
                RDFResource uncertaintyIRI = ontologyReader.GetRelatedIndividuals(positionIRI, RDFVocabulary.TIME.THORS.POSITIONAL_UNCERTAINTY)
                                                           .FirstOrDefault(uncertainty => ontologyReader.IsIndividualOf(uncertainty, RDFVocabulary.TIME.DURATION));
                if (uncertaintyIRI != null)
                    timeInstantPosition.PositionalUncertainty = ReadDuration(ontologyReader, uncertaintyIRI);

                //The first position with a value stands for the instant
                timeInstant.Position = timeInstantPosition;
                return;
            }

            #region Utilities
            RDFResource ReadNominalPosition(RDFResource positionIRI)
            {
                //OWL-TIME makes time:nominalPosition a string: the library writes there the IRI of the interval it names, as an era of an ordinal scale
                string nominalValue = ontologyReader.GetLiteral(positionIRI, RDFVocabulary.TIME.NOMINAL_POSITION)?.Value;
                if (nominalValue != null && Uri.TryCreate(nominalValue, UriKind.Absolute, out _))
                    return new RDFResource(nominalValue);

                //Up to 5.0.x the library wrote time:nominalPosition as an object property: those positions are still read
                return ontologyReader.GetRelatedIndividuals(positionIRI, RDFVocabulary.TIME.NOMINAL_POSITION).FirstOrDefault();
            }
            #endregion
        }

        /// <summary>
        /// Reads the xsd:duration of the given interval.
        /// </summary>
        private static void FillValueOfInterval(TIMEOntologyReader ontologyReader, TIMEInterval timeInterval)
        {
            //A value of another datatype is not the encoding time:hasXSDDuration carries: it counts as absent
            if (!(ontologyReader.GetLiteral(timeInterval, RDFVocabulary.TIME.HAS_XSD_DURATION) is RDFTypedLiteral durationLiteral)
                 || !durationLiteral.Datatype.TargetDatatype.Equals(RDFModelEnums.RDFDatatypes.XSD_DURATION))
                return;

            try
            {
                //The length is read as the TimeSpan of .NET reads an xsd:duration
                timeInterval.TimeSpan = XmlConvert.ToTimeSpan(durationLiteral.Value);
            }
            catch (Exception ex) when (ex is FormatException || ex is OverflowException)
            {
                //A length the TimeSpan of .NET cannot hold counts as absent, so the other encodings of the interval may stand for it
                OWLEvents.RaiseWarning($"Cannot read value '{durationLiteral}' of interval '{timeInterval}' through '{RDFVocabulary.TIME.HAS_XSD_DURATION}': it is ignored");
            }
        }

        /// <summary>
        /// Reads the duration description of the given interval.
        /// </summary>
        private static void FillDescriptionOfInterval(TIMEOntologyReader ontologyReader, TIMEInterval timeInterval)
        {
            //time:hasDurationDescription leads to the description, which must be asserted a time:GeneralDurationDescription: the first one stands for the interval
            RDFResource descriptionIRI = ontologyReader.GetRelatedIndividuals(timeInterval, RDFVocabulary.TIME.HAS_DURATION_DESCRIPTION)
                                                       .FirstOrDefault(description => ontologyReader.IsIndividualOf(description, RDFVocabulary.TIME.GENERAL_DURATION_DESCRIPTION));
            if (descriptionIRI == null)
                return;

            //A description names its calendar with time:hasTRS; time:DurationDescription fixes it to the Gregorian one, which also stands for a missing one
            RDFResource descriptionTRS = ontologyReader.GetRelatedIndividuals(descriptionIRI, RDFVocabulary.TIME.HAS_TRS).FirstOrDefault() ?? TIMECalendarReferenceSystem.Gregorian;
            try
            {
                //Each field the description leaves out stays null
                timeInterval.Description = new TIMEIntervalDescription(descriptionIRI, new TIMEExtent(
                    ontologyReader.GetNumber(descriptionIRI, RDFVocabulary.TIME.YEARS),
                    ontologyReader.GetNumber(descriptionIRI, RDFVocabulary.TIME.MONTHS),
                    ontologyReader.GetNumber(descriptionIRI, RDFVocabulary.TIME.WEEKS),
                    ontologyReader.GetNumber(descriptionIRI, RDFVocabulary.TIME.DAYS),
                    ontologyReader.GetNumber(descriptionIRI, RDFVocabulary.TIME.HOURS),
                    ontologyReader.GetNumber(descriptionIRI, RDFVocabulary.TIME.MINUTES),
                    ontologyReader.GetNumber(descriptionIRI, RDFVocabulary.TIME.SECONDS),
                    new TIMEExtentMetadata(descriptionTRS)));
            }
            catch (OWLException)
            {
                //A negative field makes no length: the description counts as absent, so the other encodings of the interval may stand for it
                OWLEvents.RaiseWarning($"Cannot read duration description '{descriptionIRI}' of interval '{timeInterval}' because it has a negative field: it is ignored");
            }
        }

        /// <summary>
        /// Reads the numeric duration of the given interval.
        /// </summary>
        private static void FillDurationOfInterval(TIMEOntologyReader ontologyReader, TIMEInterval timeInterval)
        {
            //time:hasDuration leads to the durations, which must be asserted a time:Duration: the first readable one stands for the interval
            timeInterval.Duration = ontologyReader.GetRelatedIndividuals(timeInterval, RDFVocabulary.TIME.HAS_DURATION)
                                                  .Where(duration => ontologyReader.IsIndividualOf(duration, RDFVocabulary.TIME.DURATION))
                                                  .Select(duration => ReadDuration(ontologyReader, duration))
                                                  .FirstOrDefault(duration => duration != null);
        }

        /// <summary>
        /// Rebuilds the given time:Duration with its amount and its unit: null when it has no readable amount.
        /// </summary>
        private static TIMEIntervalDuration ReadDuration(TIMEOntologyReader ontologyReader, RDFResource durationIRI)
        {
            //OWL-TIME requires exactly one time:numericDuration: a duration without a readable one says nothing
            double? durationValue = ontologyReader.GetNumber(durationIRI, RDFVocabulary.TIME.NUMERIC_DURATION);
            if (!durationValue.HasValue)
            {
                OWLEvents.RaiseWarning($"Cannot read duration '{durationIRI}' because it has no readable '{RDFVocabulary.TIME.NUMERIC_DURATION}': it is ignored");
                return null;
            }

            //OWL-TIME requires exactly one time:unitType too: a duration missing it is read in seconds
            return new TIMEIntervalDuration(durationIRI)
            {
                UnitType = ontologyReader.GetRelatedIndividuals(durationIRI, RDFVocabulary.TIME.UNIT_TYPE).FirstOrDefault() ?? TIMEUnit.Second,
                Value = durationValue.Value
            };
        }

        /// <summary>
        /// Rebuilds the given time:GeneralDateTimeDescription as a description holding its coordinate: null when its fields make no coordinate.
        /// </summary>
        private static TIMEInstantDescription ReadDateTimeDescription(TIMEOntologyReader ontologyReader, RDFResource descriptionIRI)
        {
            //A description names its calendar with time:hasTRS; time:DateTimeDescription fixes it to the Gregorian one, which also stands for a missing one
            RDFResource descriptionTRS = ontologyReader.GetRelatedIndividuals(descriptionIRI, RDFVocabulary.TIME.HAS_TRS).FirstOrDefault() ?? TIMECalendarReferenceSystem.Gregorian;

            //time:unitType states the precision of the description: a description missing it is taken to the second
            RDFResource descriptionUnitType = ontologyReader.GetRelatedIndividuals(descriptionIRI, RDFVocabulary.TIME.UNIT_TYPE).FirstOrDefault() ?? TIMEUnit.Second;

            //The day of the year travels with the coordinate only as a count of days
            double? dayOfYear = ontologyReader.GetNumber(descriptionIRI, RDFVocabulary.TIME.DAY_OF_YEAR);
            try
            {
                //Each field the description leaves out stays null; the names of the month and of the day of the week travel with the coordinate
                return new TIMEInstantDescription(descriptionIRI, new TIMECoordinate(
                    ReadYear(), ReadMonth(), ReadDay(),
                    ontologyReader.GetNumber(descriptionIRI, RDFVocabulary.TIME.HOUR),
                    ontologyReader.GetNumber(descriptionIRI, RDFVocabulary.TIME.MINUTE),
                    ontologyReader.GetNumber(descriptionIRI, RDFVocabulary.TIME.SECOND),
                    new TIMECoordinateMetadata(descriptionTRS, descriptionUnitType,
                        ontologyReader.GetRelatedIndividuals(descriptionIRI, RDFVocabulary.TIME.MONTH_OF_YEAR).FirstOrDefault(),
                        ontologyReader.GetRelatedIndividuals(descriptionIRI, RDFVocabulary.TIME.DAY_OF_WEEK).FirstOrDefault(),
                        dayOfYear >= 0 ? Convert.ToUInt32(dayOfYear.Value) : (uint?)null)));
            }
            catch (OWLException)
            {
                //A negative field places no instant: the description counts as absent, so the other encodings may stand for it
                OWLEvents.RaiseWarning($"Cannot read date-time description '{descriptionIRI}' because it has a negative field: it is ignored");
                return null;
            }

            #region Utilities
            double? ReadYear()
            {
                //A year is an xsd:gYear, a plain number or a time:generalYear reaching beyond the years of xsd
                if (!(ontologyReader.GetLiteral(descriptionIRI, RDFVocabulary.TIME.YEAR) is RDFTypedLiteral yearLiteral))
                    return null;
                switch (yearLiteral.Datatype.TargetDatatype)
                {
                    //An xsd:gYear is read as an xsd date, offset included
                    case RDFModelEnums.RDFDatatypes.XSD_GYEAR:
                        return ParseXSDDateTime(yearLiteral, descriptionIRI, RDFVocabulary.TIME.YEAR)?.Year;
                    //A time:generalYear is a signed count of years
                    case RDFModelEnums.RDFDatatypes.TIME_GENERALYEAR:
                        return ParseNumber(yearLiteral.Value, descriptionIRI, RDFVocabulary.TIME.YEAR);
                    //Any other datatype gives a year only as a number
                    default:
                        return ontologyReader.GetNumber(descriptionIRI, RDFVocabulary.TIME.YEAR);
                }
            }
            double? ReadMonth()
            {
                //A month is an xsd:gMonth, a plain number or a time:generalMonth reaching beyond the 12 months of xsd
                if (!(ontologyReader.GetLiteral(descriptionIRI, RDFVocabulary.TIME.MONTH) is RDFTypedLiteral monthLiteral))
                    return null;
                switch (monthLiteral.Datatype.TargetDatatype)
                {
                    //An xsd:gMonth is read as an xsd date
                    case RDFModelEnums.RDFDatatypes.XSD_GMONTH:
                        return ParseXSDDateTime(monthLiteral, descriptionIRI, RDFVocabulary.TIME.MONTH)?.Month;
                    //A time:generalMonth writes its number after 2 dashes, as xsd:gMonth does
                    case RDFModelEnums.RDFDatatypes.TIME_GENERALMONTH:
                        return ParseNumber(monthLiteral.Value.Replace("--", string.Empty), descriptionIRI, RDFVocabulary.TIME.MONTH);
                    //Any other datatype gives a month only as a number
                    default:
                        return ontologyReader.GetNumber(descriptionIRI, RDFVocabulary.TIME.MONTH);
                }
            }
            double? ReadDay()
            {
                //A day is an xsd:gDay, a plain number or a time:generalDay reaching beyond the 31 days of xsd
                if (!(ontologyReader.GetLiteral(descriptionIRI, RDFVocabulary.TIME.DAY) is RDFTypedLiteral dayLiteral))
                    return null;
                switch (dayLiteral.Datatype.TargetDatatype)
                {
                    //An xsd:gDay is read as an xsd date
                    case RDFModelEnums.RDFDatatypes.XSD_GDAY:
                        return ParseXSDDateTime(dayLiteral, descriptionIRI, RDFVocabulary.TIME.DAY)?.Day;
                    //A time:generalDay writes its number after 3 dashes, as xsd:gDay does
                    case RDFModelEnums.RDFDatatypes.TIME_GENERALDAY:
                        return ParseNumber(dayLiteral.Value.Replace("---", string.Empty), descriptionIRI, RDFVocabulary.TIME.DAY);
                    //Any other datatype gives a day only as a number
                    default:
                        return ontologyReader.GetNumber(descriptionIRI, RDFVocabulary.TIME.DAY);
                }
            }
            #endregion
        }

        /// <summary>
        /// Gives the instants the given interval asserts as its beginning or its end, rebuilt with their encodings.
        /// </summary>
        private static IEnumerable<TIMEInstant> ReadAssertedExtremes(TIMEOntologyReader ontologyReader, RDFResource timeIntervalURI, RDFResource extremeProperty)
            //time:hasBeginning or time:hasEnd leads to the extremes, which must be asserted a time:Instant
            => ontologyReader.GetRelatedIndividuals(timeIntervalURI, extremeProperty)
                             .Where(extreme => ontologyReader.IsIndividualOf(extreme, RDFVocabulary.TIME.INSTANT))
                             .Select(extreme => ReadInstant(ontologyReader, extreme));

        /// <summary>
        /// Gives the coordinate of the beginning or of the end of the given interval, widened by the positional uncertainty of the instant marking it.
        /// </summary>
        private static TIMECoordinate ReadExtremeCoordinate(TIMEOntologyReader ontologyReader, RDFResource timeIntervalURI, bool isBeginning, TIMECalendarReferenceSystem calendarTRS)
        {
            //The extreme is the instant the ontology places there, directly, through a date-time description or through the Allen relations
            TIMEInstant extremeInstant = isBeginning ? FindBeginningOfInterval(ontologyReader, timeIntervalURI, new HashSet<long>())
                                                     : FindEndOfInterval(ontologyReader, timeIntervalURI, new HashSet<long>());
            TIMECoordinate extremeCoordinate = extremeInstant == null ? null : ReadCoordinateOfInstant(ontologyReader, extremeInstant, calendarTRS, new HashSet<long>());
            if (extremeCoordinate == null)
                return null;

            //An uncertain position widens the interval, so that it holds the whole grey zone: the beginning moves earlier, the end later
            TIMEIntervalDuration positionalUncertainty = extremeInstant.Position?.PositionalUncertainty;
            return positionalUncertainty == null ? extremeCoordinate : ShiftCoordinate(extremeCoordinate, positionalUncertainty, isBeginning, calendarTRS);
        }

        /// <summary>
        /// Finds the instant marking the beginning of the given interval: null when the ontology does not place it.
        /// </summary>
        private static TIMEInstant FindBeginningOfInterval(TIMEOntologyReader ontologyReader, RDFResource timeIntervalURI, HashSet<long> visitedIntervalIDs)
        {
            //An interval met again along the Allen relations has given all it can; one set serves both extremes, since a chain reaching
            //an interval for its beginning and for its end would make it last no time
            if (!visitedIntervalIDs.Add(timeIntervalURI.PatternMemberID))
                return null;

            //The beginning the interval asserts comes first, provided it has an encoding to read
            TIMEInstant beginningInstant = ReadAssertedExtremes(ontologyReader, timeIntervalURI, RDFVocabulary.TIME.HAS_BEGINNING).FirstOrDefault(HasEncoding);
            if (beginningInstant != null)
                return beginningInstant;

            //A time:DateTimeInterval begins where the shortest element of its date-time description begins
            beginningInstant = ReadDescribedExtreme(ontologyReader, timeIntervalURI, true);
            if (beginningInstant != null)
                return beginningInstant;

            //Equal intervals begin together, as do 2 intervals one of which starts the other: the relation counts from either side of the assertion
            foreach (RDFResource coBeginningInterval in new[] { RDFVocabulary.TIME.INTERVAL_EQUALS, RDFVocabulary.TIME.INTERVAL_STARTS, RDFVocabulary.TIME.INTERVAL_STARTED_BY }
                         .SelectMany(allenRelation => ontologyReader.GetRelatedIndividuals(timeIntervalURI, allenRelation)
                                                                    .Concat(ontologyReader.GetRelatedIndividuals(timeIntervalURI, allenRelation, true))))
            {
                //The first of them with a known beginning gives it
                beginningInstant = FindBeginningOfInterval(ontologyReader, coBeginningInterval, visitedIntervalIDs);
                if (beginningInstant != null)
                    return beginningInstant;
            }

            //An interval begins when the one it is met by ends: time:intervalMetBy leaving the interval counts as time:intervalMeets reaching it
            foreach (RDFResource meetingInterval in ontologyReader.GetRelatedIndividuals(timeIntervalURI, RDFVocabulary.TIME.INTERVAL_MET_BY)
                                                                 .Concat(ontologyReader.GetRelatedIndividuals(timeIntervalURI, RDFVocabulary.TIME.INTERVAL_MEETS, true)))
            {
                //The first of them with a known end gives it
                beginningInstant = FindEndOfInterval(ontologyReader, meetingInterval, visitedIntervalIDs);
                if (beginningInstant != null)
                    return beginningInstant;
            }

            //Nothing in the ontology places the beginning of the interval
            return null;
        }

        /// <summary>
        /// Finds the instant marking the end of the given interval: null when the ontology does not place it.
        /// </summary>
        private static TIMEInstant FindEndOfInterval(TIMEOntologyReader ontologyReader, RDFResource timeIntervalURI, HashSet<long> visitedIntervalIDs)
        {
            //An interval met again along the Allen relations has given all it can (see FindBeginningOfInterval for the set shared by both extremes)
            if (!visitedIntervalIDs.Add(timeIntervalURI.PatternMemberID))
                return null;

            //The end the interval asserts comes first, provided it has an encoding to read
            TIMEInstant endInstant = ReadAssertedExtremes(ontologyReader, timeIntervalURI, RDFVocabulary.TIME.HAS_END).FirstOrDefault(HasEncoding);
            if (endInstant != null)
                return endInstant;

            //A time:DateTimeInterval ends where the shortest element of its date-time description ends
            endInstant = ReadDescribedExtreme(ontologyReader, timeIntervalURI, false);
            if (endInstant != null)
                return endInstant;

            //Equal intervals end together, as do 2 intervals one of which finishes the other: the relation counts from either side of the assertion
            foreach (RDFResource coEndingInterval in new[] { RDFVocabulary.TIME.INTERVAL_EQUALS, RDFVocabulary.TIME.INTERVAL_FINISHES, RDFVocabulary.TIME.INTERVAL_FINISHED_BY }
                         .SelectMany(allenRelation => ontologyReader.GetRelatedIndividuals(timeIntervalURI, allenRelation)
                                                                    .Concat(ontologyReader.GetRelatedIndividuals(timeIntervalURI, allenRelation, true))))
            {
                //The first of them with a known end gives it
                endInstant = FindEndOfInterval(ontologyReader, coEndingInterval, visitedIntervalIDs);
                if (endInstant != null)
                    return endInstant;
            }

            //An interval ends when the one it meets begins: time:intervalMeets leaving the interval counts as time:intervalMetBy reaching it
            foreach (RDFResource metInterval in ontologyReader.GetRelatedIndividuals(timeIntervalURI, RDFVocabulary.TIME.INTERVAL_MEETS)
                                                             .Concat(ontologyReader.GetRelatedIndividuals(timeIntervalURI, RDFVocabulary.TIME.INTERVAL_MET_BY, true)))
            {
                //The first of them with a known beginning gives it
                endInstant = FindBeginningOfInterval(ontologyReader, metInterval, visitedIntervalIDs);
                if (endInstant != null)
                    return endInstant;
            }

            //Nothing in the ontology places the end of the interval
            return null;
        }

        /// <summary>
        /// Tells whether the given instant has an encoding its coordinate can be read from.
        /// </summary>
        private static bool HasEncoding(TIMEInstant timeInstant)
            //An instant asserted without value, description or position marks an extreme the library cannot place
            => timeInstant.DateTime.HasValue || timeInstant.Description != null || timeInstant.Position != null;

        /// <summary>
        /// Gives the beginning or the end of the given time:DateTimeInterval as OWL-TIME places them, at the limits of the shortest element of its date-time description.
        /// </summary>
        private static TIMEInstant ReadDescribedExtreme(TIMEOntologyReader ontologyReader, RDFResource timeIntervalURI, bool isBeginning)
        {
            //time:hasDateTimeDescription leads to the description, which must be asserted a time:GeneralDateTimeDescription
            RDFResource descriptionIRI = ontologyReader.GetRelatedIndividuals(timeIntervalURI, RDFVocabulary.TIME.HAS_DATETIME_DESCRIPTION)
                                                       .FirstOrDefault(description => ontologyReader.IsIndividualOf(description, RDFVocabulary.TIME.GENERAL_DATETIME_DESCRIPTION));
            TIMEInstantDescription intervalDescription = descriptionIRI == null ? null : ReadDateTimeDescription(ontologyReader, descriptionIRI);

            //A description without a year places nothing on the time line
            if (intervalDescription?.Coordinate.Year == null)
                return null;

            //The interval begins where its description does; it ends one unit of the precision of the description later
            TIMECoordinate extremeCoordinate = isBeginning ? intervalDescription.Coordinate
                                                           : GetEndOfDescribedPeriod(intervalDescription.Coordinate, ontologyReader.GetRelatedIndividuals(descriptionIRI, RDFVocabulary.TIME.UNIT_TYPE).FirstOrDefault());

            //The extreme is an instant of no IRI of its own, described by the coordinate it falls on
            return new TIMEInstant(new RDFResource()) { Description = new TIMEInstantDescription(new RDFResource(), extremeCoordinate) };
        }

        /// <summary>
        /// Gives the coordinate where the period described by the given coordinate ends, one unit of its precision after its beginning.
        /// </summary>
        private static TIMECoordinate GetEndOfDescribedPeriod(TIMECoordinate periodCoordinate, RDFResource assertedUnitType)
        {
            //The period is counted in the calendar of its description; a calendar the registry does not know is counted as the Gregorian one
            TIMECalendarReferenceSystem periodCalendarTRS = TIMEReferenceSystemRegistry.GetTRS(periodCoordinate.Metadata.TRS) as TIMECalendarReferenceSystem ?? TIMECalendarReferenceSystem.Gregorian;

            //The fields the description leaves out start from their first value, as the period does
            double[] periodFields = { periodCoordinate.Year.Value, periodCoordinate.Month ?? 1, periodCoordinate.Day ?? 1,
                                      periodCoordinate.Hour ?? 0, periodCoordinate.Minute ?? 0, periodCoordinate.Second ?? 0 };

            //The precision is the time:unitType of the description when it names a field the description has (a week counts 7 days), its finest field otherwise
            TIMEUnit precisionUnit = assertedUnitType != null && TIMEUnitTypeRegistry.Instance.UnitTypes.TryGetValue(assertedUnitType.ToString(), out TIMEUnit registeredUnit)
                                       && HasField(registeredUnit.UnitType) ? registeredUnit : GetFinestFieldUnit();

            //The period lasts one unit of its precision: the field of that unit moves on, the calendar carries the overflow into the coarser fields
            periodFields[(int)precisionUnit.UnitType - 1] += precisionUnit.ScaleFactor;
            return TIMEConverter.NormalizeCoordinate(new TIMECoordinate(periodFields[0], periodFields[1], periodFields[2], periodFields[3], periodFields[4], periodFields[5],
                new TIMECoordinateMetadata(periodCalendarTRS, precisionUnit)), periodCalendarTRS);

            #region Utilities
            bool HasField(TIMEEnums.TIMEUnitType unitType)
            {
                //Each unit of the registry counts one of the 6 fields of a coordinate
                switch (unitType)
                {
                    //A year precision needs the year, always there
                    case TIMEEnums.TIMEUnitType.Year: return true;
                    //A month precision needs the month
                    case TIMEEnums.TIMEUnitType.Month: return periodCoordinate.Month.HasValue;
                    //A day precision, weeks included, needs the day
                    case TIMEEnums.TIMEUnitType.Day: return periodCoordinate.Day.HasValue;
                    //An hour precision needs the hour
                    case TIMEEnums.TIMEUnitType.Hour: return periodCoordinate.Hour.HasValue;
                    //A minute precision needs the minute
                    case TIMEEnums.TIMEUnitType.Minute: return periodCoordinate.Minute.HasValue;
                    //A second precision needs the second
                    case TIMEEnums.TIMEUnitType.Second: return periodCoordinate.Second.HasValue;
                    //No other unit counts a field of a coordinate
                    default: return false;
                }
            }
            TIMEUnit GetFinestFieldUnit()
                //The shortest element of the description is its finest field, from the second up to the year
                => periodCoordinate.Second.HasValue ? TIMEUnit.Second
                 : periodCoordinate.Minute.HasValue ? TIMEUnit.Minute
                 : periodCoordinate.Hour.HasValue ? TIMEUnit.Hour
                 : periodCoordinate.Day.HasValue ? TIMEUnit.Day
                 : periodCoordinate.Month.HasValue ? TIMEUnit.Month
                 : TIMEUnit.Year;
            #endregion
        }

        /// <summary>
        /// Gives the coordinate of the given instant in the given calendar, converted from the calendar its encoding is written in.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        private static TIMECoordinate ReadCoordinateOfInstant(TIMEOntologyReader ontologyReader, TIMEInstant timeInstant, TIMECalendarReferenceSystem calendarTRS, HashSet<long> visitedIntervalIDs)
        {
            //An xsd value is a date of the Gregorian calendar, proleptic before 1582 as xsd is: it is converted to the requested calendar
            if (timeInstant.DateTime.HasValue)
                return TIMEConverter.ConvertCoordinate(new TIMECoordinate(timeInstant.DateTime.Value), TIMECalendarReferenceSystem.Gregorian, calendarTRS);

            //A description is written in the calendar its time:hasTRS names
            if (timeInstant.Description != null)
            {
                //A calendar the registry knows is converted through the Julian Date
                TIMECalendarReferenceSystem descriptionCalendarTRS = TIMEReferenceSystemRegistry.GetTRS(timeInstant.Description.Coordinate.Metadata.TRS) as TIMECalendarReferenceSystem;
                if (descriptionCalendarTRS != null)
                    return TIMEConverter.ConvertCoordinate(timeInstant.Description.Coordinate, descriptionCalendarTRS, calendarTRS);

                //A calendar it does not know cannot be placed on the Julian Date: the fields are read in the requested calendar as they stand
                OWLEvents.RaiseWarning($"Cannot convert description '{timeInstant.Description}' of instant '{timeInstant}' because its calendar '{timeInstant.Description.Coordinate.Metadata.TRS}' is not registered: its fields are read in '{calendarTRS}'");
                return TIMEConverter.NormalizeCoordinate(timeInstant.Description.Coordinate, calendarTRS);
            }

            //A position is read on its own reference system
            if (timeInstant.Position != null)
            {
                //A nominal position names an interval, often an era of an ordinal scale: the instant falls on its beginning
                if (timeInstant.Position.IsNominal)
                {
                    TIMEInstant namedBeginning = FindBeginningOfInterval(ontologyReader, timeInstant.Position.NominalValue, visitedIntervalIDs);
                    return namedBeginning == null ? null : ReadCoordinateOfInstant(ontologyReader, namedBeginning, calendarTRS, visitedIntervalIDs);
                }

                #region Guards
                //A numeric position needs its scale in the registry, which knows its origin and its unit
                if (!TIMEReferenceSystemRegistry.ContainsTRS(timeInstant.Position.TRS))
                    throw new OWLException($"Cannot get coordinate from instant because TRS '{timeInstant.Position.TRS}' is unknown. Please register it as a positional TRS into TIMEReferenceSystemRegistry.");
                if (TIMEReferenceSystemRegistry.Instance.TRS[timeInstant.Position.TRS.ToString()] is TIMECalendarReferenceSystem)
                    throw new OWLException($"Cannot get coordinate from instant because TRS '{timeInstant.Position.TRS}' is required to be a positional TRS, instead it has been registered as a calendar TRS into TIMEReferenceSystemRegistry.");
                #endregion

                //The number counts units from the origin of its scale, which places it in the requested calendar
                TIMEPositionReferenceSystem positionTRS = (TIMEPositionReferenceSystem)TIMEReferenceSystemRegistry.Instance.TRS[timeInstant.Position.TRS.ToString()];
                return TIMEConverter.NormalizeCoordinate(
                         TIMEConverter.PositionToCoordinate(timeInstant.Position.NumericValue, positionTRS, calendarTRS), calendarTRS);
            }

            //An instant with no encoding the library reads has no coordinate
            return null;
        }

        /// <summary>
        /// Moves the given coordinate earlier or later by the given duration, counted on the Julian Date.
        /// </summary>
        private static TIMECoordinate ShiftCoordinate(TIMECoordinate coordinate, TIMEIntervalDuration shift, bool earlier, TIMECalendarReferenceSystem calendarTRS)
        {
            //The unit of the duration must be in the registry, which tells how much time it spans: an unknown one widens nothing
            if (!TIMEUnitTypeRegistry.Instance.UnitTypes.TryGetValue(shift.UnitType.ToString(), out TIMEUnit shiftUnit))
            {
                OWLEvents.RaiseWarning($"Cannot apply uncertainty '{shift}' because its unit '{shift.UnitType}' is not registered: it is ignored");
                return coordinate;
            }

            try
            {
                //The duration becomes days of the calendar, the unit of the Julian Date
                double shiftDays = TIMEConverter.ExtentToDuration(TIMEConverter.DurationToExtent(Math.Abs(shift.Value), shiftUnit, calendarTRS), TIMEUnit.Day, calendarTRS);

                //The coordinate moves on the Julian Date, where every calendar with an epoch counts the same days
                double julianDay = TIMEConverter.CoordinateToPosition(coordinate, TIMEPositionReferenceSystem.JulianDate, calendarTRS);
                return TIMEConverter.NormalizeCoordinate(
                         TIMEConverter.PositionToCoordinate(earlier ? julianDay - shiftDays : julianDay + shiftDays, TIMEPositionReferenceSystem.JulianDate, calendarTRS), calendarTRS);
            }
            catch (OWLException)
            {
                //A calendar without epoch has no place on the Julian Date: the extreme stays where its instant is
                OWLEvents.RaiseWarning($"Cannot apply uncertainty '{shift}' because calendar '{calendarTRS}' declares no epoch: it is ignored");
                return coordinate;
            }
        }

        /// <summary>
        /// Gives the DateTime of the given xsd date or time literal: null when the DateTime of .NET cannot hold it.
        /// </summary>
        private static DateTime? ParseXSDDateTime(RDFTypedLiteral xsdLiteral, RDFResource individual, RDFResource dataProperty)
        {
            try
            {
                //The value is kept in UTC, as a TIMEInstant built on a DateTime is
                return XmlConvert.ToDateTime(xsdLiteral.Value, XmlDateTimeSerializationMode.Utc);
            }
            catch (FormatException)
            {
                //A value .NET cannot hold counts as absent, so the other encodings of the individual may stand for it
                OWLEvents.RaiseWarning($"Cannot read value '{xsdLiteral}' of '{individual}' through '{dataProperty}': it is ignored");
                return null;
            }
        }

        /// <summary>
        /// Gives the number written in the given lexical form: null when it is no number.
        /// </summary>
        private static double? ParseNumber(string lexicalForm, RDFResource individual, RDFResource dataProperty)
        {
            //The number is read in the invariant culture, as xsd writes it
            if (double.TryParse(lexicalForm, NumberStyles.Float, CultureInfo.InvariantCulture, out double number))
                return number;

            //A value that is no number counts as absent, so the other encodings of the individual may stand for it
            OWLEvents.RaiseWarning($"Cannot read value '{lexicalForm}' of '{individual}' through '{dataProperty}': it is ignored");
            return null;
        }

        [ExcludeFromCodeCoverage]
        internal static RDFResource GetMonthOfYear(int? month)
        {
            if (!month.HasValue)
                return null;

            switch (month)
            {
                case  1: return RDFVocabulary.TIME.GREG.JANUARY;
                case  2: return RDFVocabulary.TIME.GREG.FEBRUARY;
                case  3: return RDFVocabulary.TIME.GREG.MARCH;
                case  4: return RDFVocabulary.TIME.GREG.APRIL;
                case  5: return RDFVocabulary.TIME.GREG.MAY;
                case  6: return RDFVocabulary.TIME.GREG.JUNE;
                case  7: return RDFVocabulary.TIME.GREG.JULY;
                case  8: return RDFVocabulary.TIME.GREG.AUGUST;
                case  9: return RDFVocabulary.TIME.GREG.SEPTEMBER;
                case 10: return RDFVocabulary.TIME.GREG.OCTOBER;
                case 11: return RDFVocabulary.TIME.GREG.NOVEMBER;
                case 12: return RDFVocabulary.TIME.GREG.DECEMBER;
                default: return null;
            }
        }

        [ExcludeFromCodeCoverage]
        internal static RDFResource GetDayOfWeek(DayOfWeek dayOfWeek)
        {
            switch (dayOfWeek)
            {
                case DayOfWeek.Sunday:    return RDFVocabulary.TIME.SUNDAY;
                case DayOfWeek.Monday:    return RDFVocabulary.TIME.MONDAY;
                case DayOfWeek.Tuesday:   return RDFVocabulary.TIME.TUESDAY;
                case DayOfWeek.Wednesday: return RDFVocabulary.TIME.WEDNESDAY;
                case DayOfWeek.Thursday:  return RDFVocabulary.TIME.THURSDAY;
                case DayOfWeek.Friday:    return RDFVocabulary.TIME.FRIDAY;
                case DayOfWeek.Saturday:  return RDFVocabulary.TIME.SATURDAY;
                default:                  return null;
            }
        }

        //Parses a Turtle copy embedded under the logical name fixed in the csproj, byte-identical to the published file
        private static async Task<RDFGraph> ReadEmbeddedGraphAsync(string resourceFileName)
        {
            //The resource exists by construction: the build embeds every file of TIME/Ontologies under this name
            using (Stream resourceStream = typeof(TIMEHelper).Assembly.GetManifestResourceStream($"OWLSharp.Extensions.TIME.Ontologies.{resourceFileName}"))
                return await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, resourceStream);
        }

        //The embedded T-BOX is parsed once per process, since the copies never change. Gregorian is read together with OWL-TIME
        //because its months and days are typed with OWL-TIME classes, which the RDF loader recognizes only when declared in the
        //same graph. THORS stays apart: RDFSharp takes blank nodes for IRIs in isIRI, so its anonymous inverses of OWL-TIME
        //properties would reach OWLSharp as named object properties and abort the whole load
        private static readonly Lazy<Task<(string[] ImportIRIs, OWLOntology Ontology)[]>> EmbeddedOntologiesLazy = new Lazy<Task<(string[] ImportIRIs, OWLOntology Ontology)[]>>(async () =>
        {
            //The two ontologies handed to every initialization, each with the imports it stands for: OWL-TIME with Gregorian, then THORS
            return new (string[] ImportIRIs, OWLOntology Ontology)[]
            {
                (new[] { RDFVocabulary.TIME.DEREFERENCE_URI, RDFVocabulary.TIME.GREG.DEREFERENCE_URI },
                 await OWLOntology.FromRDFGraphAsync(await (await ReadEmbeddedGraphAsync("time.ttl")).UnionWithAsync(await ReadEmbeddedGraphAsync("gregorian.ttl")))),
                (new[] { RDFVocabulary.TIME.THORS.DEREFERENCE_URI },
                 await OWLOntology.FromRDFGraphAsync(await ReadEmbeddedGraphAsync("thors.ttl")))
            };
        }, LazyThreadSafetyMode.ExecutionAndPublication);
        #endregion
    }
}