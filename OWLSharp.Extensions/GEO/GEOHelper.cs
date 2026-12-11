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

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using NetTopologySuite.Geometries;
using NetTopologySuite.IO;
using NetTopologySuite.IO.GML2;
using OWLSharp.Ontology;
using ProjNet.CoordinateSystems.Transformations;
using RDFSharp.Model;
using RDFSharp.Query;

namespace OWLSharp.Extensions.GEO
{
    /// <summary>
    /// Spatial engine of OWLSharp: it can declare, analyze and correlate GeoSPARQL features georeferenced as WGS84 geometries
    /// </summary>
    public static class GEOHelper
    {
        // WGS84 uses LON/LAT coordinates
        // LON => X (West/East,  -180->180)
        // LAT => Y (North/South, -90->90)

        internal static readonly ThreadLocal<WKTReader> WKTReaderTLS = new ThreadLocal<WKTReader>(() => new WKTReader());
        internal static readonly ThreadLocal<WKTWriter> WKTWriterTLS = new ThreadLocal<WKTWriter>(() => new WKTWriter());
        internal static readonly ThreadLocal<GMLReader> GMLReaderTLS = new ThreadLocal<GMLReader>(() => new GMLReader());
        internal static readonly ThreadLocal<GMLWriter> GMLWriterTLS = new ThreadLocal<GMLWriter>(() => new GMLWriter());
        internal static WKTReader WKTReader => WKTReaderTLS.Value;
        internal static WKTWriter WKTWriter => WKTWriterTLS.Value;
        internal static GMLReader GMLReader => GMLReaderTLS.Value;
        internal static GMLWriter GMLWriter => GMLWriterTLS.Value;

        #region Methods

        #region Helper (Initializer, Declarer, Getter)
        /// <summary>
        /// Imports the GeoSPARQL and Simple Features T-BOX into the working ontology from the copies embedded in this library
        /// </summary>
        /// <param name="ontology">The ontology opting in to GeoSPARQL support</param>
        public static async Task InitializeGEOAsync(this OWLOntology ontology)
        {
            //A null ontology has nothing to opt in...
            if (ontology == null)
                return;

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
        /// Injects the A-BOX axioms for declaring the existence of a geospatial feature having the given name and the given point encoding
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static OWLOntology DeclarePointFeature(this OWLOntology ontology, OWLNamedIndividual featureUri, GEOPoint geoPoint, bool isDefaultGeometry=true)
        {
            #region Guards
            if (featureUri == null)
                throw new OWLException($"Cannot declare point feature because given '{nameof(featureUri)}' parameter is null");
            if (geoPoint == null)
                throw new OWLException($"Cannot declare point feature because given '{nameof(geoPoint)}' parameter is null");
            #endregion

            ontology.DeclareEntity(featureUri);
            ontology.DeclareEntity(new OWLNamedIndividual(geoPoint));
            ontology.DeclareAssertionAxiom(new OWLClassAssertion(
                RDFVocabulary.GEOSPARQL.FEATURE.ToEntity<OWLClass>(),
                featureUri));
            ontology.DeclareAssertionAxiom(new OWLClassAssertion(
                RDFVocabulary.GEOSPARQL.GEOMETRY.ToEntity<OWLClass>(),
                new OWLNamedIndividual(geoPoint)));
            ontology.DeclareAssertionAxiom(new OWLClassAssertion(
                RDFVocabulary.GEOSPARQL.SF.POINT.ToEntity<OWLClass>(),
                new OWLNamedIndividual(geoPoint)));
            ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
                isDefaultGeometry ? RDFVocabulary.GEOSPARQL.DEFAULT_GEOMETRY.ToEntity<OWLObjectProperty>()
                                  : new OWLObjectProperty(RDFVocabulary.GEOSPARQL.HAS_GEOMETRY),
                featureUri,
                new OWLNamedIndividual(geoPoint)));
            ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
                RDFVocabulary.GEOSPARQL.AS_WKT.ToEntity<OWLDataProperty>(),
                new OWLNamedIndividual(geoPoint),
                new OWLLiteral(new RDFTypedLiteral(geoPoint.ToWKT(), RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT))));
            ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
                RDFVocabulary.GEOSPARQL.AS_GML.ToEntity<OWLDataProperty>(),
                new OWLNamedIndividual(geoPoint),
                new OWLLiteral(new RDFTypedLiteral(geoPoint.ToGML(), RDFModelEnums.RDFDatatypes.GEOSPARQL_GML))));

            return ontology;
        }

        /// <summary>
        /// Injects the A-BOX axioms for declaring the existence of a geospatial feature having the given name and the given linestring encoding
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static OWLOntology DeclareLineFeature(this OWLOntology ontology, OWLNamedIndividual featureUri, GEOLine geoLine, bool isDefaultGeometry=true)
        {
            #region Guards
            if (featureUri == null)
                throw new OWLException($"Cannot declare line feature because given '{nameof(featureUri)}' parameter is null");
            if (geoLine == null)
                throw new OWLException($"Cannot declare line feature because given '{nameof(geoLine)}' parameter is null");
            #endregion

            ontology.DeclareEntity(featureUri);
            ontology.DeclareEntity(new OWLNamedIndividual(geoLine));
            ontology.DeclareAssertionAxiom(new OWLClassAssertion(
                RDFVocabulary.GEOSPARQL.FEATURE.ToEntity<OWLClass>(),
                featureUri));
            ontology.DeclareAssertionAxiom(new OWLClassAssertion(
                RDFVocabulary.GEOSPARQL.GEOMETRY.ToEntity<OWLClass>(),
                new OWLNamedIndividual(geoLine)));
            ontology.DeclareAssertionAxiom(new OWLClassAssertion(
                RDFVocabulary.GEOSPARQL.SF.LINESTRING.ToEntity<OWLClass>(),
                new OWLNamedIndividual(geoLine)));
            ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
                isDefaultGeometry ? RDFVocabulary.GEOSPARQL.DEFAULT_GEOMETRY.ToEntity<OWLObjectProperty>()
                                  : new OWLObjectProperty(RDFVocabulary.GEOSPARQL.HAS_GEOMETRY),
                featureUri,
                new OWLNamedIndividual(geoLine)));
            ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
                RDFVocabulary.GEOSPARQL.AS_WKT.ToEntity<OWLDataProperty>(),
                new OWLNamedIndividual(geoLine),
                new OWLLiteral(new RDFTypedLiteral(geoLine.ToWKT(), RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT))));
            ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
                RDFVocabulary.GEOSPARQL.AS_GML.ToEntity<OWLDataProperty>(),
                new OWLNamedIndividual(geoLine),
                new OWLLiteral(new RDFTypedLiteral(geoLine.ToGML(), RDFModelEnums.RDFDatatypes.GEOSPARQL_GML))));

            return ontology;
        }

        /// <summary>
        /// Injects the A-BOX axioms for declaring the existence of a geospatial feature having the given name and the given polygon encoding
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static OWLOntology DeclareAreaFeature(this OWLOntology ontology, OWLNamedIndividual featureUri, GEOArea geoArea, bool isDefaultGeometry=true)
        {
            #region Guards
            if (featureUri == null)
                throw new OWLException($"Cannot declare area feature because given '{nameof(featureUri)}' parameter is null");
            if (geoArea == null)
                throw new OWLException($"Cannot declare area feature because given '{nameof(geoArea)}' parameter is null");
            #endregion

            ontology.DeclareEntity(featureUri);
            ontology.DeclareEntity(new OWLNamedIndividual(geoArea));
            ontology.DeclareAssertionAxiom(new OWLClassAssertion(
                RDFVocabulary.GEOSPARQL.FEATURE.ToEntity<OWLClass>(),
                featureUri));
            ontology.DeclareAssertionAxiom(new OWLClassAssertion(
                RDFVocabulary.GEOSPARQL.GEOMETRY.ToEntity<OWLClass>(),
                new OWLNamedIndividual(geoArea)));
            ontology.DeclareAssertionAxiom(new OWLClassAssertion(
                RDFVocabulary.GEOSPARQL.SF.POLYGON.ToEntity<OWLClass>(),
                new OWLNamedIndividual(geoArea)));
            ontology.DeclareAssertionAxiom(new OWLObjectPropertyAssertion(
                isDefaultGeometry ? RDFVocabulary.GEOSPARQL.DEFAULT_GEOMETRY.ToEntity<OWLObjectProperty>()
                                  : new OWLObjectProperty(RDFVocabulary.GEOSPARQL.HAS_GEOMETRY),
                featureUri,
                new OWLNamedIndividual(geoArea)));
            ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
                RDFVocabulary.GEOSPARQL.AS_WKT.ToEntity<OWLDataProperty>(),
                new OWLNamedIndividual(geoArea),
                new OWLLiteral(new RDFTypedLiteral(geoArea.ToWKT(), RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT))));
            ontology.DeclareAssertionAxiom(new OWLDataPropertyAssertion(
                RDFVocabulary.GEOSPARQL.AS_GML.ToEntity<OWLDataProperty>(),
                new OWLNamedIndividual(geoArea),
                new OWLLiteral(new RDFTypedLiteral(geoArea.ToGML(), RDFModelEnums.RDFDatatypes.GEOSPARQL_GML))));

            return ontology;
        }

        /// <summary>
        /// Gets the spatial dimension of the given GeoSPARQL feature from the working ontology.<br/>
        /// It is usually a single entity encoding the default geometry, but it may also contain the secondary geometries.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static async Task<List<GEOEntity>> GetSpatialFeatureAsync(this OWLOntology ontology, OWLNamedIndividual featureURI)
        {
            #region Guards
            if (featureURI == null)
                throw new OWLException($"Cannot get spatial dimension of feature because given '{nameof(featureURI)}' parameter is null");
            #endregion

            List<GEOEntity> spatialExtentOfFeature = new List<GEOEntity>();
            Dictionary<string,List<Geometry>> featuresWithGeometry = await GetFeaturesWithGeometriesAsync(ontology, featureURI.GetIRI());
            if (featuresWithGeometry.TryGetValue(featureURI.GetIRI().ToString(), out List<Geometry> featureGeometries))
            {
                foreach (Geometry wgs84Geom in featureGeometries)
                {
                    RDFResource geometryUri = new RDFResource((string)wgs84Geom.UserData);
                    switch (wgs84Geom)
                    {
                        case Point wgs84Point:
                            spatialExtentOfFeature.Add(new GEOPoint(geometryUri, (wgs84Point.Coordinate.X,wgs84Point.Coordinate.Y)));
                            break;
                        case LineString wgs84Line:
                            spatialExtentOfFeature.Add(new GEOLine(geometryUri, wgs84Line.Coordinates.Select(c => (c.X,c.Y)).ToArray()));
                            break;
                        case Polygon wgs84Area:
                            spatialExtentOfFeature.Add(new GEOArea(geometryUri, wgs84Area.Coordinates.Select(c => (c.X,c.Y)).ToArray()));
                            break;
                    }
                }
            }
            return spatialExtentOfFeature;
        }
        #endregion

        #region Analyzer (Distance, Length, Area)
        /// <summary>
        /// Gets the spatial distance, expressed in meters, between the given GeoSPARQL features from the working ontology.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static async Task<double?> GetDistanceBetweenFeaturesAsync(OWLOntology ontology, OWLNamedIndividual fromFeatureUri, OWLNamedIndividual toFeatureUri)
        {
            #region Guards
            if (ontology == null)
                throw new OWLException($"Cannot get distance between features because given '{nameof(ontology)}' parameter is null");
            if (fromFeatureUri == null)
                throw new OWLException($"Cannot get distance between features because given '{nameof(fromFeatureUri)}' parameter is null");
            if (toFeatureUri == null)
                throw new OWLException($"Cannot get distance between features because given '{nameof(toFeatureUri)}' parameter is null");
            #endregion

            GEOGeometryReader geometryReader = new GEOGeometryReader(ontology);

            //Collect WGS84 geometries of "From" feature
            Geometry defaultGeometryFrom = geometryReader.GetDefaultGeometry(fromFeatureUri.GetIRI());
            List<Geometry> geometriesFrom = geometryReader.GetSecondaryGeometries(fromFeatureUri.GetIRI());
            if (defaultGeometryFrom != null)
                geometriesFrom.Insert(0, defaultGeometryFrom);

            //Collect WGS84 geometries of "To" feature
            Geometry defaultGeometryTo = geometryReader.GetDefaultGeometry(toFeatureUri.GetIRI());
            List<Geometry> geometriesTo = geometryReader.GetSecondaryGeometries(toFeatureUri.GetIRI());
            if (defaultGeometryTo != null)
                geometriesTo.Insert(0, defaultGeometryTo);

            //Perform spatial analysis between collected geometries (calibrate minimum distance)
            double? featuresDistance = double.MaxValue;
            geometriesFrom.ForEach(fromGeom =>
            {
                geometriesTo.ForEach(toGeom =>
                {
                    //Measure on a dynamic LAEA centered halfway between the two geometries, as geof:distance does in RDFSharp
                    (double centerLon, double centerLat) = RDFGeoConverter.GetDynamicLAEACenter(fromGeom, toGeom);
                    (MathTransform forward, _) = RDFGeoConverter.CreateDynamicLAEATransforms(centerLon, centerLat);
                    double tempDistance = RDFGeoConverter.ApplyTransform(fromGeom, forward).Distance(RDFGeoConverter.ApplyTransform(toGeom, forward));
                    if (tempDistance < featuresDistance)
                        featuresDistance = tempDistance;
                });
            });

            //Give null in case distance could not be calculated (no available geometries from any sides)
            return featuresDistance is double.MaxValue ? null : featuresDistance;
        }

        /// <summary>
        /// Gets the spatial distance, expressed in meters, between the given GeoSPARQL feature and the given GeoSPARQL literal from the working ontology.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static async Task<double?> GetDistanceBetweenFeaturesAsync(OWLOntology ontology, OWLNamedIndividual fromFeatureUri, OWLLiteral toFeatureLiteral)
        {
            #region Guards
            if (ontology == null)
                throw new OWLException($"Cannot get distance between features because given '{nameof(ontology)}' parameter is null");
            if (fromFeatureUri == null)
                throw new OWLException($"Cannot get distance between features because given '{nameof(fromFeatureUri)}' parameter is null");
            if (toFeatureLiteral == null)
                throw new OWLException($"Cannot get distance between features because given '{nameof(toFeatureLiteral)}' parameter is null");
            if (!(toFeatureLiteral.GetLiteral() is RDFTypedLiteral toFeatureTypedLiteral) || !toFeatureTypedLiteral.HasGeographicDatatype())
                throw new OWLException($"Cannot get distance between features because given '{nameof(toFeatureLiteral)}' parameter is not a geographic typed literal");
            #endregion

            GEOGeometryReader geometryReader = new GEOGeometryReader(ontology);

            //Collect WGS84 geometries of "From" feature
            Geometry defaultGeometryFrom = geometryReader.GetDefaultGeometry(fromFeatureUri.GetIRI());
            List<Geometry> geometriesFrom = geometryReader.GetSecondaryGeometries(fromFeatureUri.GetIRI());
            if (defaultGeometryFrom != null)
                geometriesFrom.Insert(0, defaultGeometryFrom);

            //Transform "To" feature into WGS84 geometry
            Geometry wgs84GeometryTo = ParseAndValidateWGS84Geometry(toFeatureTypedLiteral);

            //Perform spatial analysis between collected geometries (calibrate minimum distance)
            double? featuresDistance = double.MaxValue;
            geometriesFrom.ForEach(fromGeom =>
            {
                //Measure on a dynamic LAEA centered halfway between the two geometries, as geof:distance does in RDFSharp
                (double centerLon, double centerLat) = RDFGeoConverter.GetDynamicLAEACenter(fromGeom, wgs84GeometryTo);
                (MathTransform forward, _) = RDFGeoConverter.CreateDynamicLAEATransforms(centerLon, centerLat);
                double tempDistance = RDFGeoConverter.ApplyTransform(fromGeom, forward).Distance(RDFGeoConverter.ApplyTransform(wgs84GeometryTo, forward));
                if (tempDistance < featuresDistance)
                    featuresDistance = tempDistance;
            });

            //Give null in case distance could not be calculated (no available geometries)
            return featuresDistance is double.MaxValue ? null : featuresDistance;
        }

        /// <summary>
        /// Gets the spatial distance, expressed in meters, between the given GeoSPARQL literals.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static async Task<double?> GetDistanceBetweenFeaturesAsync(OWLLiteral fromFeatureLiteral, OWLLiteral toFeatureLiteral)
        {
            #region Guards
            if (fromFeatureLiteral == null)
                throw new OWLException($"Cannot get distance between features because given '{nameof(fromFeatureLiteral)}' parameter is null");
            if (!(fromFeatureLiteral.GetLiteral() is RDFTypedLiteral fromFeatureTypedLiteral) || !fromFeatureTypedLiteral.HasGeographicDatatype())
                throw new OWLException($"Cannot get distance between features because given '{nameof(fromFeatureLiteral)}' parameter is not a geographic typed literal");
            if (toFeatureLiteral == null)
                throw new OWLException($"Cannot get distance between features because given '{nameof(toFeatureLiteral)}' parameter is null");
            if (!(toFeatureLiteral.GetLiteral() is RDFTypedLiteral toFeatureTypedLiteral) || !toFeatureTypedLiteral.HasGeographicDatatype())
                throw new OWLException($"Cannot get distance between features because given '{nameof(toFeatureLiteral)}' parameter is not a geographic typed literal");
            #endregion

            //Transform "From" feature into WGS84 geometry
            Geometry wgs84GeometryFrom = ParseAndValidateWGS84Geometry(fromFeatureTypedLiteral);

            //Transform "To" feature into WGS84 geometry
            Geometry wgs84GeometryTo = ParseAndValidateWGS84Geometry(toFeatureTypedLiteral);

            //Measure on a dynamic LAEA centered halfway between the two geometries, as geof:distance does in RDFSharp
            (double centerLon, double centerLat) = RDFGeoConverter.GetDynamicLAEACenter(wgs84GeometryFrom, wgs84GeometryTo);
            (MathTransform forward, _) = RDFGeoConverter.CreateDynamicLAEATransforms(centerLon, centerLat);
            return await Task.FromResult(RDFGeoConverter.ApplyTransform(wgs84GeometryFrom, forward).Distance(RDFGeoConverter.ApplyTransform(wgs84GeometryTo, forward)));
        }

        /// <summary>
        /// Gets the spatial length, expressed in meters, of the given GeoSPARQL feature from the working ontology.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static async Task<double?> GetLengthOfFeatureAsync(OWLOntology ontology, OWLNamedIndividual featureUri)
        {
            #region Guards
            if (ontology == null)
                throw new OWLException($"Cannot get length of feature because given '{nameof(ontology)}' parameter is null");
            if (featureUri == null)
                throw new OWLException($"Cannot get length of feature because given '{nameof(featureUri)}' parameter is null");
            #endregion

            GEOGeometryReader geometryReader = new GEOGeometryReader(ontology);

            //Collect WGS84 geometries of feature
            Geometry defaultGeometry = geometryReader.GetDefaultGeometry(featureUri.GetIRI());
            List<Geometry> geometries = geometryReader.GetSecondaryGeometries(featureUri.GetIRI());
            if (defaultGeometry != null)
                geometries.Insert(0, defaultGeometry);

            //Perform spatial analysis between collected geometries (calibrate maximum length)
            double? featureLength = double.MinValue;
            geometries.ForEach(geom =>
            {
                //Measure each geometry on a dynamic LAEA centered on it, where the length keeps its metric precision
                (MathTransform forward, _) = RDFGeoConverter.CreateDynamicLAEATransforms(geom.Centroid.X, geom.Centroid.Y);
                double tempLength = RDFGeoConverter.ApplyTransform(geom, forward).Length;
                if (tempLength > featureLength)
                    featureLength = tempLength;
            });

            //Give null in case length could not be calculated (no available geometries)
            return featureLength is double.MinValue ? null : featureLength;
        }

        /// <summary>
        /// Gets the spatial length, expressed in meters, of the given GeoSPARQL literal.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static async Task<double?> GetLengthOfFeatureAsync(OWLLiteral featureLiteral)
        {
            #region Guards
            if (featureLiteral == null)
                throw new OWLException($"Cannot get length of feature because given '{nameof(featureLiteral)}' parameter is null");
            if (!(featureLiteral.GetLiteral() is RDFTypedLiteral featureTypedLiteral) || !featureTypedLiteral.HasGeographicDatatype())
                throw new OWLException($"Cannot get length of feature because given '{nameof(featureLiteral)}' parameter is not a geographic typed literal");
            #endregion

            //Transform feature into WGS84 geometry
            Geometry wgs84Geometry = ParseAndValidateWGS84Geometry(featureTypedLiteral);

            //Measure the geometry on a dynamic LAEA centered on it, where the length keeps its metric precision
            (MathTransform forward, _) = RDFGeoConverter.CreateDynamicLAEATransforms(wgs84Geometry.Centroid.X, wgs84Geometry.Centroid.Y);
            return await Task.FromResult(RDFGeoConverter.ApplyTransform(wgs84Geometry, forward).Length);
        }

        /// <summary>
        /// Gets the spatial length, expressed in square meters, of the given GeoSPARQL feature from the working ontology.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static async Task<double?> GetAreaOfFeatureAsync(OWLOntology ontology, OWLNamedIndividual featureUri)
        {
            #region Guards
            if (ontology == null)
                throw new OWLException($"Cannot get area of feature because given '{nameof(ontology)}' parameter is null");
            if (featureUri == null)
                throw new OWLException($"Cannot get area of feature because given '{nameof(featureUri)}' parameter is null");
            #endregion

            GEOGeometryReader geometryReader = new GEOGeometryReader(ontology);

            //Collect WGS84 geometries of feature
            Geometry defaultGeometry = geometryReader.GetDefaultGeometry(featureUri.GetIRI());
            List<Geometry> geometries = geometryReader.GetSecondaryGeometries(featureUri.GetIRI());
            if (defaultGeometry != null)
                geometries.Insert(0, defaultGeometry);

            //Perform spatial analysis between collected geometries (calibrate maximum area)
            double? featureArea = double.MinValue;
            geometries.ForEach(geom =>
            {
                //Measure each geometry on a dynamic LAEA centered on it, where the area keeps its metric precision
                (MathTransform forward, _) = RDFGeoConverter.CreateDynamicLAEATransforms(geom.Centroid.X, geom.Centroid.Y);
                double tempArea = RDFGeoConverter.ApplyTransform(geom, forward).Area;
                if (tempArea > featureArea)
                    featureArea = tempArea;
            });

            //Give null in case area could not be calculated (no available geometries)
            return featureArea is double.MinValue ? null : featureArea;
        }

        /// <summary>
        /// Gets the spatial area, expressed in square meters, of the given GeoSPARQL literal.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static async Task<double?> GetAreaOfFeatureAsync(OWLLiteral featureLiteral)
        {
            #region Guards
            if (featureLiteral == null)
                throw new OWLException($"Cannot get area of feature because given '{nameof(featureLiteral)}' parameter is null");
            if (!(featureLiteral.GetLiteral() is RDFTypedLiteral featureTypedLiteral) || !featureTypedLiteral.HasGeographicDatatype())
                throw new OWLException($"Cannot get area of feature because given '{nameof(featureLiteral)}' parameter is not a geographic typed literal");
            #endregion

            //Transform feature into WGS84 geometry
            Geometry wgs84Geometry = ParseAndValidateWGS84Geometry(featureTypedLiteral);

            //Measure the geometry on a dynamic LAEA centered on it, where the area keeps its metric precision
            (MathTransform forward, _) = RDFGeoConverter.CreateDynamicLAEATransforms(wgs84Geometry.Centroid.X, wgs84Geometry.Centroid.Y);
            return await Task.FromResult(RDFGeoConverter.ApplyTransform(wgs84Geometry, forward).Area);
        }
        #endregion

        #region Analyzer (Boundary, Buffer, Centroid, ConvexHull, Envelope)
        /// <summary>
        /// Gets the spatial boundary polygon, expressed as a WGS84-georeferenced WKT literal, of the given GeoSPARQL feature from the working ontology.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static async Task<OWLLiteral> GetBoundaryOfFeatureAsync(OWLOntology ontology, OWLNamedIndividual featureUri)
            => WrapNullableLiteral(await AnalyzeFeatureAsync(ontology, featureUri?.GetIRI(), GEOEnums.GeoAnalysis.Boundary));

        /// <summary>
        /// Gets the spatial boundary polygon, expressed as a WGS84-georeferenced WKT literal, of the given GeoSPARQL literal.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static async Task<OWLLiteral> GetBoundaryOfFeatureAsync(OWLLiteral featureLiteral)
            => WrapNullableLiteral(await AnalyzeLiteralAsync(featureLiteral?.GetLiteral() as RDFTypedLiteral, GEOEnums.GeoAnalysis.Boundary));

        /// <summary>
        /// Gets the spatial buffer polygon, expressed as a WGS84-georeferenced WKT literal, of the given GeoSPARQL feature from the working ontology.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static async Task<OWLLiteral> GetBufferAroundFeatureAsync(OWLOntology ontology, OWLNamedIndividual featureUri, double bufferMeters)
            => WrapNullableLiteral(await AnalyzeFeatureAsync(ontology, featureUri?.GetIRI(), GEOEnums.GeoAnalysis.Buffer, bufferMeters));

        /// <summary>
        /// Gets the spatial buffer polygon, expressed as a WGS84-georeferenced WKT literal, of the given GeoSPARQL literal.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static async Task<OWLLiteral> GetBufferAroundFeatureAsync(OWLLiteral featureLiteral, double bufferMeters)
            => WrapNullableLiteral(await AnalyzeLiteralAsync(featureLiteral?.GetLiteral() as RDFTypedLiteral, GEOEnums.GeoAnalysis.Buffer, bufferMeters));

        /// <summary>
        /// Gets the spatial centroid point, expressed as a WGS84-georeferenced WKT literal, of the given GeoSPARQL feature from the working ontology.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static async Task<OWLLiteral> GetCentroidOfFeatureAsync(OWLOntology ontology, OWLNamedIndividual featureUri)
            => WrapNullableLiteral(await AnalyzeFeatureAsync(ontology, featureUri?.GetIRI(), GEOEnums.GeoAnalysis.Centroid));

        /// <summary>
        /// Gets the spatial centroid point, expressed as a WGS84-georeferenced WKT literal, of the given GeoSPARQL literal.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static async Task<OWLLiteral> GetCentroidOfFeatureAsync(OWLLiteral featureLiteral)
            => WrapNullableLiteral(await AnalyzeLiteralAsync(featureLiteral?.GetLiteral() as RDFTypedLiteral, GEOEnums.GeoAnalysis.Centroid));

        /// <summary>
        /// Gets the spatial convex hull polygon, expressed as a WGS84-georeferenced WKT literal, of the given GeoSPARQL feature from the working ontology.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static async Task<OWLLiteral> GetConvexHullOfFeatureAsync(OWLOntology ontology, OWLNamedIndividual featureUri)
            => WrapNullableLiteral(await AnalyzeFeatureAsync(ontology, featureUri?.GetIRI(), GEOEnums.GeoAnalysis.ConvexHull));

        /// <summary>
        /// Gets the spatial convex hull polygon, expressed as a WGS84-georeferenced WKT literal, of the given GeoSPARQL literal.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static async Task<OWLLiteral> GetConvexHullOfFeatureAsync(OWLLiteral featureLiteral)
            => WrapNullableLiteral(await AnalyzeLiteralAsync(featureLiteral?.GetLiteral() as RDFTypedLiteral, GEOEnums.GeoAnalysis.ConvexHull));

        /// <summary>
        /// Gets the spatial envelope (bounding box) polygon, expressed as a WGS84-georeferenced WKT literal, of the given GeoSPARQL feature from the working ontology.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static async Task<OWLLiteral> GetEnvelopeOfFeatureAsync(OWLOntology ontology, OWLNamedIndividual featureUri)
            => WrapNullableLiteral(await AnalyzeFeatureAsync(ontology, featureUri?.GetIRI(), GEOEnums.GeoAnalysis.Envelope));

        /// <summary>
        /// Gets the spatial envelope (bounding box) polygon, expressed as a WGS84-georeferenced WKT literal, of the given GeoSPARQL literal.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static async Task<OWLLiteral> GetEnvelopeOfFeatureAsync(OWLLiteral featureLiteral)
            => WrapNullableLiteral(await AnalyzeLiteralAsync(featureLiteral?.GetLiteral() as RDFTypedLiteral, GEOEnums.GeoAnalysis.Envelope));
        #endregion

        #region Analyzer (Proximity, Direction, Interaction)
        /// <summary>
        /// Gets the features in proximity of the given GeoSPARQL feature from the working ontology.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static async Task<List<OWLNamedIndividual>> GetFeaturesNearBy(OWLOntology ontology, OWLNamedIndividual featureUri, double distanceMeters)
        {
            #region Guards
            if (ontology == null)
                throw new OWLException($"Cannot get features within distance because given '{nameof(ontology)}' parameter is null");
            if (featureUri == null)
                throw new OWLException($"Cannot get features within distance because given '{nameof(featureUri)}' parameter is null");
            #endregion

            //Get centroid of feature
            OWLLiteral centroidOfFeatureLit = await GetCentroidOfFeatureAsync(ontology, featureUri);
            if (centroidOfFeatureLit == null)
                return null;
            RDFTypedLiteral centroidOfFeature = (RDFTypedLiteral)centroidOfFeatureLit.GetLiteral();

            //Create WGS84 geometry from centroid of feature
            Geometry wgs84CentroidOfFeature = ParseAndValidateWGS84Geometry(centroidOfFeature);

            //Create dynamic LAEA centered on centroid of feature for accurate distance calculation
            (MathTransform forward, _) = RDFGeoConverter.CreateDynamicLAEATransforms(wgs84CentroidOfFeature.Centroid.X, wgs84CentroidOfFeature.Centroid.Y);
            Geometry lazCentroidOfFeature = RDFGeoConverter.ApplyTransform(wgs84CentroidOfFeature, forward);

            //Retrieve WKT/GML serialization of features
            Dictionary<string,List<Geometry>> featuresWithGeometry = await ontology.GetFeaturesWithGeometriesAsync();

            //Perform spatial analysis between collected geometries:
            //iterate geometries and collect those within given radius
            List<RDFResource> featuresWithinDistance = new List<RDFResource>();
            foreach (KeyValuePair<string,List<Geometry>> featureWithGeometry in featuresWithGeometry)
            {
                //Obviously exclude the given feature itself
                if (string.Equals(featureWithGeometry.Key, featureUri.GetIRI().ToString()))
                    continue;

                foreach (Geometry geometryOfFeature in featureWithGeometry.Value)
                {
                    Geometry lazGeometryOfFeature = RDFGeoConverter.ApplyTransform(geometryOfFeature, forward);
                    if (lazGeometryOfFeature.IsWithinDistance(lazCentroidOfFeature, distanceMeters))
                    {
                        featuresWithinDistance.Add(new RDFResource(featureWithGeometry.Key));
                    }
                }
            }

            return RDFQueryUtilities.RemoveDuplicates(featuresWithinDistance).Select(r => new OWLNamedIndividual(r)).ToList();
        }

        /// <summary>
        /// Gets the features in proximity of the given GeoSPARQL literal.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static async Task<List<OWLNamedIndividual>> GetFeaturesNearBy(OWLOntology ontology, OWLLiteral featureLiteral, double distanceMeters)
        {
            #region Guards
            if (ontology == null)
                throw new OWLException($"Cannot get features within distance because given '{nameof(ontology)}' parameter is null");
            if (featureLiteral == null)
                throw new OWLException($"Cannot get features within distance because given '{nameof(featureLiteral)}' parameter is null");
            if (!(featureLiteral.GetLiteral() is RDFTypedLiteral featureTypedLiteral) || !featureTypedLiteral.HasGeographicDatatype())
                throw new OWLException($"Cannot get features within distance because given '{nameof(featureLiteral)}' parameter is not a geographic typed literal");
            #endregion

            //Transform feature into WGS84 geometry
            Geometry wgs84Geometry = ParseAndValidateWGS84Geometry(featureTypedLiteral);

            //Create dynamic LAEA centered on centroid of feature for accurate distance calculation
            Point wgs84Centroid = wgs84Geometry.Centroid;
            (MathTransform forward, _) = RDFGeoConverter.CreateDynamicLAEATransforms(wgs84Centroid.X, wgs84Centroid.Y);
            Geometry lazCentroidOfFeature = RDFGeoConverter.ApplyTransform(wgs84Centroid, forward);

            //Retrieve WKT/GML serialization of features
            Dictionary<string,List<Geometry>> featuresWithGeometry = await ontology.GetFeaturesWithGeometriesAsync();

            //Perform spatial analysis between collected geometries:
            //iterate geometries and collect those within given radius
            List<RDFResource> featuresWithinDistance = new List<RDFResource>();
            foreach (KeyValuePair<string,List<Geometry>> featureWithGeometry in featuresWithGeometry)
            {
                foreach (Geometry geometryOfFeature in featureWithGeometry.Value)
                {
                    Geometry lazGeometryOfFeature = RDFGeoConverter.ApplyTransform(geometryOfFeature, forward);
                    if (lazGeometryOfFeature.IsWithinDistance(lazCentroidOfFeature, distanceMeters))
                        featuresWithinDistance.Add(new RDFResource(featureWithGeometry.Key));
                }
            }

            return RDFQueryUtilities.RemoveDuplicates(featuresWithinDistance).Select(r => new OWLNamedIndividual(r)).ToList();
        }

        /// <summary>
        /// Gets the features in direction of the given GeoSPARQL feature from the working ontology.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static async Task<List<OWLNamedIndividual>> GetFeaturesDirectionAsync(OWLOntology ontology, OWLNamedIndividual featureUri, GEOEnums.GeoDirections geoDirection)
        {
            #region Guards
            if (ontology == null)
                throw new OWLException($"Cannot get features direction because given '{nameof(ontology)}' parameter is null");
            if (featureUri == null)
                throw new OWLException($"Cannot get features direction because given '{nameof(featureUri)}' parameter is null");
            #endregion

            GEOGeometryReader geometryReader = new GEOGeometryReader(ontology);

            //Analyze default geometry of feature
            Geometry defaultGeometry = geometryReader.GetDefaultGeometry(featureUri.GetIRI());
            if (defaultGeometry != null)
            {
                //Create dynamic LAEA centered on the feature: an azimuthal projection keeps the true directions from its center
                (MathTransform forward, _) = RDFGeoConverter.CreateDynamicLAEATransforms(defaultGeometry.Centroid.X, defaultGeometry.Centroid.Y);
                Geometry lazDefaultGeometry = RDFGeoConverter.ApplyTransform(defaultGeometry, forward);

                //Retrieve WKT/GML serialization of features
                Dictionary<string, List<Geometry>> featuresWithGeometry = await ontology.GetFeaturesWithGeometriesAsync();

                //Perform spatial analysis between collected geometries
                List<RDFResource> featuresDirection = new List<RDFResource>();
                foreach (KeyValuePair<string, List<Geometry>> featureWithGeometry in featuresWithGeometry)
                {
                    //Obviously exclude the given feature itself
                    if (string.Equals(featureWithGeometry.Key, featureUri.GetIRI().ToString()))
                        continue;

                    foreach (Geometry geometryOfFeature in featureWithGeometry.Value)
                    {
                        //Every other feature goes on the plane of the given one, so north stays the north of its meridian
                        if (RDFGeoConverter.ApplyTransform(geometryOfFeature, forward).Coordinates.Any(c1 => lazDefaultGeometry.Coordinates.Any(c2 => MatchCoordinates(c1, c2, geoDirection))))
                            featuresDirection.Add(new RDFResource(featureWithGeometry.Key));
                    }
                }

                return RDFQueryUtilities.RemoveDuplicates(featuresDirection).Select(r => new OWLNamedIndividual(r)).ToList();
            }

            //Analyze secondary geometries of feature
            List<Geometry> secondaryGeometries = geometryReader.GetSecondaryGeometries(featureUri.GetIRI());
            if (secondaryGeometries.Count > 0)
            {
                //Create dynamic LAEA centered on the first secondary geometry, as the derived geometries of the feature do
                (MathTransform forward, _) = RDFGeoConverter.CreateDynamicLAEATransforms(secondaryGeometries[0].Centroid.X, secondaryGeometries[0].Centroid.Y);
                List<Geometry> lazSecondaryGeometries = secondaryGeometries.Select(secondaryGeometry => RDFGeoConverter.ApplyTransform(secondaryGeometry, forward)).ToList();

                //Retrieve WKT/GML serialization of features
                Dictionary<string, List<Geometry>> featuresWithGeometry = await ontology.GetFeaturesWithGeometriesAsync();

                //Perform spatial analysis between collected geometries
                List<RDFResource> featuresDirection = new List<RDFResource>();
                foreach (KeyValuePair<string, List<Geometry>> featureWithGeometry in featuresWithGeometry)
                {
                    //Obviously exclude the given feature itself
                    if (string.Equals(featureWithGeometry.Key, featureUri.GetIRI().ToString()))
                        continue;

                    foreach (Geometry geometryOfFeature in featureWithGeometry.Value)
                    {
                        //Every other feature goes on the plane of the given one, so north stays the north of its meridian
                        if (RDFGeoConverter.ApplyTransform(geometryOfFeature, forward).Coordinates.Any(c1 => lazSecondaryGeometries.Any(lazSecondaryGeometry => lazSecondaryGeometry.Coordinates.Any(c2 => MatchCoordinates(c1, c2, geoDirection)))))
                            featuresDirection.Add(new RDFResource(featureWithGeometry.Key));
                    }
                }

                return RDFQueryUtilities.RemoveDuplicates(featuresDirection).Select(r => new OWLNamedIndividual(r)).ToList();
            }

            return null;
        }

        /// <summary>
        /// Gets the features in direction of the given GeoSPARQL literal.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static async Task<List<OWLNamedIndividual>> GetFeaturesDirectionAsync(OWLOntology ontology, OWLLiteral featureLiteral, GEOEnums.GeoDirections geoDirection)
        {
            #region Guards
            if (ontology == null)
                throw new OWLException($"Cannot get features direction because given '{nameof(ontology)}' parameter is null");
            if (featureLiteral == null)
                throw new OWLException($"Cannot get features direction because given '{nameof(featureLiteral)}' parameter is null");
            if (!(featureLiteral.GetLiteral() is RDFTypedLiteral featureTypedLiteral) || !featureTypedLiteral.HasGeographicDatatype())
                throw new OWLException($"Cannot get features direction because given '{nameof(featureLiteral)}' parameter is not a geographic typed literal");
            #endregion

            //Transform feature into geometry
            Geometry wgs84Geometry = ParseAndValidateWGS84Geometry(featureTypedLiteral);

            //Create dynamic LAEA centered on the literal: an azimuthal projection keeps the true directions from its center
            (MathTransform forward, _) = RDFGeoConverter.CreateDynamicLAEATransforms(wgs84Geometry.Centroid.X, wgs84Geometry.Centroid.Y);
            Geometry lazGeometry = RDFGeoConverter.ApplyTransform(wgs84Geometry, forward);

            //Retrieve WKT/GML serialization of features
            Dictionary<string, List<Geometry>> featuresWithGeometry = await ontology.GetFeaturesWithGeometriesAsync();

            //Perform spatial analysis between collected geometries
            List<RDFResource> featuresDirection = new List<RDFResource>();
            foreach (KeyValuePair<string, List<Geometry>> featureWithGeometry in featuresWithGeometry)
            {
                foreach (Geometry geometryOfFeature in featureWithGeometry.Value)
                {
                    //Every feature goes on the plane of the literal, so north stays the north of its meridian
                    if (RDFGeoConverter.ApplyTransform(geometryOfFeature, forward).Coordinates.Any(c1 => lazGeometry.Coordinates.Any(c2 => MatchCoordinates(c1, c2, geoDirection))))
                        featuresDirection.Add(new RDFResource(featureWithGeometry.Key));
                }
            }

            return RDFQueryUtilities.RemoveDuplicates(featuresDirection).Select(r => new OWLNamedIndividual(r)).ToList();
        }

        /// <summary>
        /// Gets the features interacting with the given GeoSPARQL feature (crossedBy) from the working ontology.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static async Task<List<OWLNamedIndividual>> GetFeaturesCrossedByAsync(OWLOntology ontology, OWLNamedIndividual featureUri)
        {
            #region Guards
            if (ontology == null)
                throw new OWLException($"Cannot get features interaction because given '{nameof(ontology)}' parameter is null");
            if (featureUri == null)
                throw new OWLException($"Cannot get features interaction because given '{nameof(featureUri)}' parameter is null");
            #endregion

            GEOGeometryReader geometryReader = new GEOGeometryReader(ontology);

            //Analyze default geometry of feature
            Geometry defaultGeometry = geometryReader.GetDefaultGeometry(featureUri.GetIRI());
            if (defaultGeometry != null)
            {
                //Retrieve WKT/GML serialization of features
                Dictionary<string, List<Geometry>> featuresWithGeometry = await ontology.GetFeaturesWithGeometriesAsync();

                //Perform spatial analysis between collected geometries
                List<RDFResource> featuresInteraction = new List<RDFResource>();
                foreach (KeyValuePair<string, List<Geometry>> featureWithGeometry in featuresWithGeometry)
                {
                    //Obviously exclude the given feature itself
                    if (string.Equals(featureWithGeometry.Key, featureUri.GetIRI().ToString()))
                        continue;

                    foreach (Geometry geometryOfFeature in featureWithGeometry.Value)
                    {
                        if (EvaluateSpatialRelation(defaultGeometry, geometryOfFeature, GEOEnums.GeoSpatialRelation.Crosses))
                            featuresInteraction.Add(new RDFResource(featureWithGeometry.Key));
                    }
                }

                return RDFQueryUtilities.RemoveDuplicates(featuresInteraction).Select(r => new OWLNamedIndividual(r)).ToList();
            }

            //Analyze secondary geometries of feature
            List<Geometry> secondaryGeometries = geometryReader.GetSecondaryGeometries(featureUri.GetIRI());
            if (secondaryGeometries.Count > 0)
            {
                //Retrieve WKT/GML serialization of features
                Dictionary<string, List<Geometry>> featuresWithGeometry = await ontology.GetFeaturesWithGeometriesAsync();

                //Perform spatial analysis between collected geometries
                List<RDFResource> featuresInteraction = new List<RDFResource>();
                foreach (KeyValuePair<string, List<Geometry>> featureWithGeometry in featuresWithGeometry)
                {
                    //Obviously exclude the given feature itself
                    if (string.Equals(featureWithGeometry.Key, featureUri.GetIRI().ToString()))
                        continue;

                    foreach (Geometry geometryOfFeature in featureWithGeometry.Value)
                    {
                        if (secondaryGeometries.Any(sg => EvaluateSpatialRelation(sg, geometryOfFeature, GEOEnums.GeoSpatialRelation.Crosses)))
                            featuresInteraction.Add(new RDFResource(featureWithGeometry.Key));
                    }
                }

                return RDFQueryUtilities.RemoveDuplicates(featuresInteraction).Select(r => new OWLNamedIndividual(r)).ToList();
            }

            return null;
        }

        /// <summary>
        /// Gets the features interacting with the given GeoSPARQL literal (crossedBy).
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static async Task<List<OWLNamedIndividual>> GetFeaturesCrossedByAsync(OWLOntology ontology, OWLLiteral featureLiteral)
        {
            #region Guards
            if (ontology == null)
                throw new OWLException($"Cannot get features interaction because given '{nameof(ontology)}' parameter is null");
            if (featureLiteral == null)
                throw new OWLException($"Cannot get features interaction because given '{nameof(featureLiteral)}' parameter is null");
            if (!(featureLiteral.GetLiteral() is RDFTypedLiteral featureTypedLiteral) || !featureTypedLiteral.HasGeographicDatatype())
                throw new OWLException($"Cannot get features interaction because given '{nameof(featureLiteral)}' parameter is not a geographic typed literal");
            #endregion

            //Transform feature into geometry
            Geometry wgs84Geometry = ParseAndValidateWGS84Geometry(featureTypedLiteral);

            //Retrieve WKT/GML serialization of features
            Dictionary<string, List<Geometry>> featuresWithGeometry = await ontology.GetFeaturesWithGeometriesAsync();

            //Perform spatial analysis between collected geometries
            List<RDFResource> featuresDirectionOf = new List<RDFResource>();
            foreach (KeyValuePair<string, List<Geometry>> featureWithGeometry in featuresWithGeometry)
            {
                foreach (Geometry geometryOfFeature in featureWithGeometry.Value)
                {
                    if (EvaluateSpatialRelation(wgs84Geometry, geometryOfFeature, GEOEnums.GeoSpatialRelation.Crosses))
                        featuresDirectionOf.Add(new RDFResource(featureWithGeometry.Key));
                }
            }

            return RDFQueryUtilities.RemoveDuplicates(featuresDirectionOf).Select(r => new OWLNamedIndividual(r)).ToList();
        }

        /// <summary>
        /// Gets the features interacting with the given GeoSPARQL feature (touchedBy) from the working ontology.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static async Task<List<OWLNamedIndividual>> GetFeaturesTouchedByAsync(OWLOntology ontology, OWLNamedIndividual featureUri)
        {
            #region Guards
            if (ontology == null)
                throw new OWLException($"Cannot get features interaction because given '{nameof(ontology)}' parameter is null");
            if (featureUri == null)
                throw new OWLException($"Cannot get features interaction because given '{nameof(featureUri)}' parameter is null");
            #endregion

            GEOGeometryReader geometryReader = new GEOGeometryReader(ontology);

            //Analyze default geometry of feature
            Geometry defaultGeometry = geometryReader.GetDefaultGeometry(featureUri.GetIRI());
            if (defaultGeometry != null)
            {
                //Retrieve WKT/GML serialization of features
                Dictionary<string, List<Geometry>> featuresWithGeometry = await ontology.GetFeaturesWithGeometriesAsync();

                //Perform spatial analysis between collected geometries
                List<RDFResource> featuresInteraction = new List<RDFResource>();
                foreach (KeyValuePair<string, List<Geometry>> featureWithGeometry in featuresWithGeometry)
                {
                    //Obviously exclude the given feature itself
                    if (string.Equals(featureWithGeometry.Key, featureUri.GetIRI().ToString()))
                        continue;

                    foreach (Geometry geometryOfFeature in featureWithGeometry.Value)
                    {
                        if (EvaluateSpatialRelation(defaultGeometry, geometryOfFeature, GEOEnums.GeoSpatialRelation.Touches))
                            featuresInteraction.Add(new RDFResource(featureWithGeometry.Key));
                    }
                }

                return RDFQueryUtilities.RemoveDuplicates(featuresInteraction).Select(r => new OWLNamedIndividual(r)).ToList();
            }

            //Analyze secondary geometries of feature
            List<Geometry> secondaryGeometries = geometryReader.GetSecondaryGeometries(featureUri.GetIRI());
            if (secondaryGeometries.Count > 0)
            {
                //Retrieve WKT/GML serialization of features
                Dictionary<string, List<Geometry>> featuresWithGeometry = await ontology.GetFeaturesWithGeometriesAsync();

                //Perform spatial analysis between collected geometries
                List<RDFResource> featuresInteraction = new List<RDFResource>();
                foreach (KeyValuePair<string, List<Geometry>> featureWithGeometry in featuresWithGeometry)
                {
                    //Obviously exclude the given feature itself
                    if (string.Equals(featureWithGeometry.Key, featureUri.GetIRI().ToString()))
                        continue;

                    foreach (Geometry geometryOfFeature in featureWithGeometry.Value)
                    {
                        if (secondaryGeometries.Any(sg => EvaluateSpatialRelation(sg, geometryOfFeature, GEOEnums.GeoSpatialRelation.Touches)))
                            featuresInteraction.Add(new RDFResource(featureWithGeometry.Key));
                    }
                }

                return RDFQueryUtilities.RemoveDuplicates(featuresInteraction).Select(r => new OWLNamedIndividual(r)).ToList();
            }

            return null;
        }

        /// <summary>
        /// Gets the features interacting with the given GeoSPARQL literal (touchedBy).
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static async Task<List<OWLNamedIndividual>> GetFeaturesTouchedByAsync(OWLOntology ontology, OWLLiteral featureLiteral)
        {
            #region Guards
            if (ontology == null)
                throw new OWLException($"Cannot get features interaction because given '{nameof(ontology)}' parameter is null");
            if (featureLiteral == null)
                throw new OWLException($"Cannot get features interaction because given '{nameof(featureLiteral)}' parameter is null");
            if (!(featureLiteral.GetLiteral() is RDFTypedLiteral featureTypedLiteral) || !featureTypedLiteral.HasGeographicDatatype())
                throw new OWLException($"Cannot get features interaction because given '{nameof(featureLiteral)}' parameter is not a geographic typed literal");
            #endregion

            //Transform feature into geometry
            Geometry wgs84Geometry = ParseAndValidateWGS84Geometry(featureTypedLiteral);

            //Retrieve WKT/GML serialization of features
            Dictionary<string, List<Geometry>> featuresWithGeometry = await ontology.GetFeaturesWithGeometriesAsync();

            //Perform spatial analysis between collected geometries
            List<RDFResource> featuresDirectionOf = new List<RDFResource>();
            foreach (KeyValuePair<string, List<Geometry>> featureWithGeometry in featuresWithGeometry)
            {
                foreach (Geometry geometryOfFeature in featureWithGeometry.Value)
                {
                    if (EvaluateSpatialRelation(wgs84Geometry, geometryOfFeature, GEOEnums.GeoSpatialRelation.Touches))
                        featuresDirectionOf.Add(new RDFResource(featureWithGeometry.Key));
                }
            }

            return RDFQueryUtilities.RemoveDuplicates(featuresDirectionOf).Select(r => new OWLNamedIndividual(r)).ToList();
        }

        /// <summary>
        /// Gets the features interacting with the given GeoSPARQL feature (overlappedBy) from the working ontology.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static async Task<List<OWLNamedIndividual>> GetFeaturesOverlappedByAsync(OWLOntology ontology, OWLNamedIndividual featureUri)
        {
            #region Guards
            if (ontology == null)
                throw new OWLException($"Cannot get features interaction because given '{nameof(ontology)}' parameter is null");
            if (featureUri == null)
                throw new OWLException($"Cannot get features interaction because given '{nameof(featureUri)}' parameter is null");
            #endregion

            GEOGeometryReader geometryReader = new GEOGeometryReader(ontology);

            //Analyze default geometry of feature
            Geometry defaultGeometry = geometryReader.GetDefaultGeometry(featureUri.GetIRI());
            if (defaultGeometry != null)
            {
                //Retrieve WKT/GML serialization of features
                Dictionary<string, List<Geometry>> featuresWithGeometry = await ontology.GetFeaturesWithGeometriesAsync();

                //Perform spatial analysis between collected geometries
                List<RDFResource> featuresInteraction = new List<RDFResource>();
                foreach (KeyValuePair<string, List<Geometry>> featureWithGeometry in featuresWithGeometry)
                {
                    //Obviously exclude the given feature itself
                    if (string.Equals(featureWithGeometry.Key, featureUri.GetIRI().ToString()))
                        continue;

                    foreach (Geometry geometryOfFeature in featureWithGeometry.Value)
                    {
                        if (EvaluateSpatialRelation(defaultGeometry, geometryOfFeature, GEOEnums.GeoSpatialRelation.Overlaps))
                            featuresInteraction.Add(new RDFResource(featureWithGeometry.Key));
                    }
                }

                return RDFQueryUtilities.RemoveDuplicates(featuresInteraction).Select(r => new OWLNamedIndividual(r)).ToList();
            }

            //Analyze secondary geometries of feature
            List<Geometry> secondaryGeometries = geometryReader.GetSecondaryGeometries(featureUri.GetIRI());
            if (secondaryGeometries.Count > 0)
            {
                //Retrieve WKT/GML serialization of features
                Dictionary<string, List<Geometry>> featuresWithGeometry = await ontology.GetFeaturesWithGeometriesAsync();

                //Perform spatial analysis between collected geometries
                List<RDFResource> featuresInteraction = new List<RDFResource>();
                foreach (KeyValuePair<string, List<Geometry>> featureWithGeometry in featuresWithGeometry)
                {
                    //Obviously exclude the given feature itself
                    if (string.Equals(featureWithGeometry.Key, featureUri.GetIRI().ToString()))
                        continue;

                    foreach (Geometry geometryOfFeature in featureWithGeometry.Value)
                    {
                        if (secondaryGeometries.Any(sg => EvaluateSpatialRelation(sg, geometryOfFeature, GEOEnums.GeoSpatialRelation.Overlaps)))
                            featuresInteraction.Add(new RDFResource(featureWithGeometry.Key));
                    }
                }

                return RDFQueryUtilities.RemoveDuplicates(featuresInteraction).Select(r => new OWLNamedIndividual(r)).ToList();
            }

            return null;
        }

        /// <summary>
        /// Gets the features interacting with the given GeoSPARQL literal (overlappedBy).
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static async Task<List<OWLNamedIndividual>> GetFeaturesOverlappedByAsync(OWLOntology ontology, OWLLiteral featureLiteral)
        {
            #region Guards
            if (ontology == null)
                throw new OWLException($"Cannot get features interaction because given '{nameof(ontology)}' parameter is null");
            if (featureLiteral == null)
                throw new OWLException($"Cannot get features interaction because given '{nameof(featureLiteral)}' parameter is null");
            if (!(featureLiteral.GetLiteral() is RDFTypedLiteral featureTypedLiteral) || !featureTypedLiteral.HasGeographicDatatype())
                throw new OWLException($"Cannot get features interaction because given '{nameof(featureLiteral)}' parameter is not a geographic typed literal");
            #endregion

            //Transform feature into geometry
            Geometry wgs84Geometry = ParseAndValidateWGS84Geometry(featureTypedLiteral);

            //Retrieve WKT/GML serialization of features
            Dictionary<string, List<Geometry>> featuresWithGeometry = await ontology.GetFeaturesWithGeometriesAsync();

            //Perform spatial analysis between collected geometries
            List<RDFResource> featuresDirectionOf = new List<RDFResource>();
            foreach (KeyValuePair<string, List<Geometry>> featureWithGeometry in featuresWithGeometry)
            {
                foreach (Geometry geometryOfFeature in featureWithGeometry.Value)
                {
                    if (EvaluateSpatialRelation(wgs84Geometry, geometryOfFeature, GEOEnums.GeoSpatialRelation.Overlaps))
                        featuresDirectionOf.Add(new RDFResource(featureWithGeometry.Key));
                }
            }

            return RDFQueryUtilities.RemoveDuplicates(featuresDirectionOf).Select(r => new OWLNamedIndividual(r)).ToList();
        }

        /// <summary>
        /// Gets the features interacting with the given GeoSPARQL feature (within) from the working ontology.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static async Task<List<OWLNamedIndividual>> GetFeaturesWithinAsync(OWLOntology ontology, OWLNamedIndividual featureUri)
        {
            #region Guards
            if (ontology == null)
                throw new OWLException($"Cannot get features interaction because given '{nameof(ontology)}' parameter is null");
            if (featureUri == null)
                throw new OWLException($"Cannot get features interaction because given '{nameof(featureUri)}' parameter is null");
            #endregion

            GEOGeometryReader geometryReader = new GEOGeometryReader(ontology);

            //Analyze default geometry of feature
            Geometry defaultGeometry = geometryReader.GetDefaultGeometry(featureUri.GetIRI());
            if (defaultGeometry != null)
            {
                //Retrieve WKT/GML serialization of features
                Dictionary<string, List<Geometry>> featuresWithGeometry = await ontology.GetFeaturesWithGeometriesAsync();

                //Perform spatial analysis between collected geometries
                List<RDFResource> featuresInteraction = new List<RDFResource>();
                foreach (KeyValuePair<string, List<Geometry>> featureWithGeometry in featuresWithGeometry)
                {
                    //Obviously exclude the given feature itself
                    if (string.Equals(featureWithGeometry.Key, featureUri.GetIRI().ToString()))
                        continue;

                    foreach (Geometry geometryOfFeature in featureWithGeometry.Value)
                    {
                        if (EvaluateSpatialRelation(defaultGeometry, geometryOfFeature, GEOEnums.GeoSpatialRelation.Contains))
                            featuresInteraction.Add(new RDFResource(featureWithGeometry.Key));
                    }
                }

                return RDFQueryUtilities.RemoveDuplicates(featuresInteraction).Select(r => new OWLNamedIndividual(r)).ToList();
            }

            //Analyze secondary geometries of feature
            List<Geometry> secondaryGeometries = geometryReader.GetSecondaryGeometries(featureUri.GetIRI());
            if (secondaryGeometries.Count > 0)
            {
                //Retrieve WKT/GML serialization of features
                Dictionary<string, List<Geometry>> featuresWithGeometry = await ontology.GetFeaturesWithGeometriesAsync();

                //Perform spatial analysis between collected geometries
                List<RDFResource> featuresInteraction = new List<RDFResource>();
                foreach (KeyValuePair<string, List<Geometry>> featureWithGeometry in featuresWithGeometry)
                {
                    //Obviously exclude the given feature itself
                    if (string.Equals(featureWithGeometry.Key, featureUri.GetIRI().ToString()))
                        continue;

                    foreach (Geometry geometryOfFeature in featureWithGeometry.Value)
                        if (secondaryGeometries.Any(sg => EvaluateSpatialRelation(sg, geometryOfFeature, GEOEnums.GeoSpatialRelation.Contains)))
                        {
                            featuresInteraction.Add(new RDFResource(featureWithGeometry.Key));
                        }
                }

                return RDFQueryUtilities.RemoveDuplicates(featuresInteraction).Select(r => new OWLNamedIndividual(r)).ToList();
            }

            return null;
        }

        /// <summary>
        /// Gets the features interacting with the given GeoSPARQL literal (within).
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static async Task<List<OWLNamedIndividual>> GetFeaturesWithinAsync(OWLOntology ontology, OWLLiteral featureLiteral)
        {
            #region Guards
            if (ontology == null)
                throw new OWLException($"Cannot get features interaction because given '{nameof(ontology)}' parameter is null");
            if (featureLiteral == null)
                throw new OWLException($"Cannot get features interaction because given '{nameof(featureLiteral)}' parameter is null");
            if (!(featureLiteral.GetLiteral() is RDFTypedLiteral featureTypedLiteral) || !featureTypedLiteral.HasGeographicDatatype())
                throw new OWLException($"Cannot get features interaction because given '{nameof(featureLiteral)}' parameter is not a geographic typed literal");
            #endregion

            //Transform feature into geometry
            Geometry wgs84Geometry = ParseAndValidateWGS84Geometry(featureTypedLiteral);

            //Retrieve WKT/GML serialization of features
            Dictionary<string, List<Geometry>> featuresWithGeometry = await ontology.GetFeaturesWithGeometriesAsync();

            //Perform spatial analysis between collected geometries
            List<RDFResource> featuresDirectionOf = new List<RDFResource>();
            foreach (KeyValuePair<string, List<Geometry>> featureWithGeometry in featuresWithGeometry)
            {
                foreach (Geometry geometryOfFeature in featureWithGeometry.Value)
                {
                    if (EvaluateSpatialRelation(wgs84Geometry, geometryOfFeature, GEOEnums.GeoSpatialRelation.Contains))
                        featuresDirectionOf.Add(new RDFResource(featureWithGeometry.Key));
                }
            }

            return RDFQueryUtilities.RemoveDuplicates(featuresDirectionOf).Select(r => new OWLNamedIndividual(r)).ToList();
        }

        /// <summary>
        /// Gets the features interacting with the given GeoSPARQL feature (intersectedBy) from the working ontology.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static async Task<List<OWLNamedIndividual>> GetFeaturesIntersectedByAsync(OWLOntology ontology, OWLNamedIndividual featureUri)
        {
            #region Guards
            if (ontology == null)
                throw new OWLException($"Cannot get features interaction because given '{nameof(ontology)}' parameter is null");
            if (featureUri == null)
                throw new OWLException($"Cannot get features interaction because given '{nameof(featureUri)}' parameter is null");
            #endregion

            GEOGeometryReader geometryReader = new GEOGeometryReader(ontology);

            //Analyze default geometry of feature
            Geometry defaultGeometry = geometryReader.GetDefaultGeometry(featureUri.GetIRI());
            if (defaultGeometry != null)
            {
                //Retrieve WKT/GML serialization of features
                Dictionary<string, List<Geometry>> featuresWithGeometry = await ontology.GetFeaturesWithGeometriesAsync();

                //Perform spatial analysis between collected geometries
                List<RDFResource> featuresInteraction = new List<RDFResource>();
                foreach (KeyValuePair<string, List<Geometry>> featureWithGeometry in featuresWithGeometry)
                {
                    //Obviously exclude the given feature itself
                    if (string.Equals(featureWithGeometry.Key, featureUri.GetIRI().ToString()))
                        continue;

                    foreach (Geometry geometryOfFeature in featureWithGeometry.Value)
                    {
                        if (EvaluateSpatialRelation(defaultGeometry, geometryOfFeature, GEOEnums.GeoSpatialRelation.Intersects))
                            featuresInteraction.Add(new RDFResource(featureWithGeometry.Key));
                    }
                }

                return RDFQueryUtilities.RemoveDuplicates(featuresInteraction).Select(r => new OWLNamedIndividual(r)).ToList();
            }

            //Analyze secondary geometries of feature
            List<Geometry> secondaryGeometries = geometryReader.GetSecondaryGeometries(featureUri.GetIRI());
            if (secondaryGeometries.Count > 0)
            {
                //Retrieve WKT/GML serialization of features
                Dictionary<string, List<Geometry>> featuresWithGeometry = await ontology.GetFeaturesWithGeometriesAsync();

                //Perform spatial analysis between collected geometries
                List<RDFResource> featuresInteraction = new List<RDFResource>();
                foreach (KeyValuePair<string, List<Geometry>> featureWithGeometry in featuresWithGeometry)
                {
                    //Obviously exclude the given feature itself
                    if (string.Equals(featureWithGeometry.Key, featureUri.GetIRI().ToString()))
                        continue;

                    foreach (Geometry geometryOfFeature in featureWithGeometry.Value)
                    {
                        if (secondaryGeometries.Any(sg => EvaluateSpatialRelation(sg, geometryOfFeature, GEOEnums.GeoSpatialRelation.Intersects)))
                            featuresInteraction.Add(new RDFResource(featureWithGeometry.Key));
                    }
                }

                return RDFQueryUtilities.RemoveDuplicates(featuresInteraction).Select(r => new OWLNamedIndividual(r)).ToList();
            }

            return null;
        }

        /// <summary>
        /// Gets the features interacting with the given GeoSPARQL literal (intersectedBy).
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static async Task<List<OWLNamedIndividual>> GetFeaturesIntersectedByAsync(OWLOntology ontology, OWLLiteral featureLiteral)
        {
            #region Guards
            if (ontology == null)
                throw new OWLException($"Cannot get features interaction because given '{nameof(ontology)}' parameter is null");
            if (featureLiteral == null)
                throw new OWLException($"Cannot get features interaction because given '{nameof(featureLiteral)}' parameter is null");
            if (!(featureLiteral.GetLiteral() is RDFTypedLiteral featureTypedLiteral) || !featureTypedLiteral.HasGeographicDatatype())
                throw new OWLException($"Cannot get features interaction because given '{nameof(featureLiteral)}' parameter is not a geographic typed literal");
            #endregion

            //Transform feature into geometry
            Geometry wgs84Geometry = ParseAndValidateWGS84Geometry(featureTypedLiteral);

            //Retrieve WKT/GML serialization of features
            Dictionary<string, List<Geometry>> featuresWithGeometry = await ontology.GetFeaturesWithGeometriesAsync();

            //Perform spatial analysis between collected geometries
            List<RDFResource> featuresIntersectedBy = new List<RDFResource>();
            foreach (KeyValuePair<string, List<Geometry>> featureWithGeometry in featuresWithGeometry)
            {
                foreach (Geometry geometryOfFeature in featureWithGeometry.Value)
                {
                    if (EvaluateSpatialRelation(wgs84Geometry, geometryOfFeature, GEOEnums.GeoSpatialRelation.Intersects))
                        featuresIntersectedBy.Add(new RDFResource(featureWithGeometry.Key));
                }
            }

            return RDFQueryUtilities.RemoveDuplicates(featuresIntersectedBy).Select(r => new OWLNamedIndividual(r)).ToList();
        }
        #endregion

        #region Analyzer (Spatial Relations)
        /// <summary>
        /// Checks if the given GeoSPARQL features are topologically equal.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static Task<bool> CheckIsEqualToAsync(OWLOntology ontology, OWLNamedIndividual fromFeatureUri, OWLNamedIndividual toFeatureUri)
            => CheckSpatialRelationAsync(ontology, fromFeatureUri, toFeatureUri, GEOEnums.GeoSpatialRelation.Equals);

        /// <summary>
        /// Checks if the given GeoSPARQL feature and the given GeoSPARQL literal are topologically equal.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static Task<bool> CheckIsEqualToAsync(OWLOntology ontology, OWLNamedIndividual fromFeatureUri, OWLLiteral toFeatureLiteral)
            => CheckSpatialRelationAsync(ontology, fromFeatureUri, toFeatureLiteral, GEOEnums.GeoSpatialRelation.Equals);

        /// <summary>
        /// Checks if the given GeoSPARQL features are topologically disjoint.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static Task<bool> CheckIsDisjointFromAsync(OWLOntology ontology, OWLNamedIndividual fromFeatureUri, OWLNamedIndividual toFeatureUri)
            => CheckSpatialRelationAsync(ontology, fromFeatureUri, toFeatureUri, GEOEnums.GeoSpatialRelation.Disjoint);

        /// <summary>
        /// Checks if the given GeoSPARQL feature and the given GeoSPARQL literal are topologically disjoint.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static Task<bool> CheckIsDisjointFromAsync(OWLOntology ontology, OWLNamedIndividual fromFeatureUri, OWLLiteral toFeatureLiteral)
            => CheckSpatialRelationAsync(ontology, fromFeatureUri, toFeatureLiteral, GEOEnums.GeoSpatialRelation.Disjoint);

        /// <summary>
        /// Checks if the first given GeoSPARQL feature is touched by the second given GeoSPARQL feature.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static Task<bool> CheckIsTouchedByAsync(OWLOntology ontology, OWLNamedIndividual fromFeatureUri, OWLNamedIndividual toFeatureUri)
            => CheckSpatialRelationAsync(ontology, fromFeatureUri, toFeatureUri, GEOEnums.GeoSpatialRelation.Touches);

        /// <summary>
        /// Checks if the given GeoSPARQL feature is touched by the given GeoSPARQL literal.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static Task<bool> CheckIsTouchedByAsync(OWLOntology ontology, OWLNamedIndividual fromFeatureUri, OWLLiteral toFeatureLiteral)
            => CheckSpatialRelationAsync(ontology, fromFeatureUri, toFeatureLiteral, GEOEnums.GeoSpatialRelation.Touches);

        /// <summary>
        /// Checks if the first given GeoSPARQL feature is crossed by the second given GeoSPARQL feature.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static Task<bool> CheckIsCrossedByAsync(OWLOntology ontology, OWLNamedIndividual fromFeatureUri, OWLNamedIndividual toFeatureUri)
            => CheckSpatialRelationAsync(ontology, fromFeatureUri, toFeatureUri, GEOEnums.GeoSpatialRelation.Crosses);

        /// <summary>
        /// Checks if the given GeoSPARQL feature is crossed by the given GeoSPARQL literal.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static Task<bool> CheckIsCrossedByAsync(OWLOntology ontology, OWLNamedIndividual fromFeatureUri, OWLLiteral toFeatureLiteral)
            => CheckSpatialRelationAsync(ontology, fromFeatureUri, toFeatureLiteral, GEOEnums.GeoSpatialRelation.Crosses);

        /// <summary>
        /// Checks if the first given GeoSPARQL feature is overlapped by the second given GeoSPARQL feature.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static Task<bool> CheckIsOverlappedByAsync(OWLOntology ontology, OWLNamedIndividual fromFeatureUri, OWLNamedIndividual toFeatureUri)
            => CheckSpatialRelationAsync(ontology, fromFeatureUri, toFeatureUri, GEOEnums.GeoSpatialRelation.Overlaps);

        /// <summary>
        /// Checks if the given GeoSPARQL feature is overlapped by the given GeoSPARQL literal.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static Task<bool> CheckIsOverlappedByAsync(OWLOntology ontology, OWLNamedIndividual fromFeatureUri, OWLLiteral toFeatureLiteral)
            => CheckSpatialRelationAsync(ontology, fromFeatureUri, toFeatureLiteral, GEOEnums.GeoSpatialRelation.Overlaps);

        /// <summary>
        /// Checks if the first given GeoSPARQL feature is intersected by the second given GeoSPARQL feature.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static Task<bool> CheckIsIntersectedByAsync(OWLOntology ontology, OWLNamedIndividual fromFeatureUri, OWLNamedIndividual toFeatureUri)
            => CheckSpatialRelationAsync(ontology, fromFeatureUri, toFeatureUri, GEOEnums.GeoSpatialRelation.Intersects);

        /// <summary>
        /// Checks if the given GeoSPARQL feature is intersected by the given GeoSPARQL literal.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static Task<bool> CheckIsIntersectedByAsync(OWLOntology ontology, OWLNamedIndividual fromFeatureUri, OWLLiteral toFeatureLiteral)
            => CheckSpatialRelationAsync(ontology, fromFeatureUri, toFeatureLiteral, GEOEnums.GeoSpatialRelation.Intersects);

        /// <summary>
        /// Checks if the first given GeoSPARQL feature is spatially within the second given GeoSPARQL feature.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static Task<bool> CheckIsWithinAsync(OWLOntology ontology, OWLNamedIndividual fromFeatureUri, OWLNamedIndividual toFeatureUri)
            => CheckSpatialRelationAsync(ontology, fromFeatureUri, toFeatureUri, GEOEnums.GeoSpatialRelation.Within);

        /// <summary>
        /// Checks if the given GeoSPARQL feature is spatially within the given GeoSPARQL literal.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static Task<bool> CheckIsWithinAsync(OWLOntology ontology, OWLNamedIndividual fromFeatureUri, OWLLiteral toFeatureLiteral)
            => CheckSpatialRelationAsync(ontology, fromFeatureUri, toFeatureLiteral, GEOEnums.GeoSpatialRelation.Within);

        /// <summary>
        /// Checks if the first given GeoSPARQL feature spatially contains the second given GeoSPARQL feature.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static Task<bool> CheckContainsAsync(OWLOntology ontology, OWLNamedIndividual fromFeatureUri, OWLNamedIndividual toFeatureUri)
            => CheckSpatialRelationAsync(ontology, fromFeatureUri, toFeatureUri, GEOEnums.GeoSpatialRelation.Contains);

        /// <summary>
        /// Checks if the given GeoSPARQL feature spatially contains the given GeoSPARQL literal.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static Task<bool> CheckContainsAsync(OWLOntology ontology, OWLNamedIndividual fromFeatureUri, OWLLiteral toFeatureLiteral)
            => CheckSpatialRelationAsync(ontology, fromFeatureUri, toFeatureLiteral, GEOEnums.GeoSpatialRelation.Contains);

        /// <summary>
        /// Checks if the first given GeoSPARQL feature is covered by the second given GeoSPARQL feature.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static Task<bool> CheckIsCoveredByAsync(OWLOntology ontology, OWLNamedIndividual fromFeatureUri, OWLNamedIndividual toFeatureUri)
            => CheckSpatialRelationAsync(ontology, fromFeatureUri, toFeatureUri, GEOEnums.GeoSpatialRelation.CoveredBy);

        /// <summary>
        /// Checks if the given GeoSPARQL feature is covered by the given GeoSPARQL literal.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static Task<bool> CheckIsCoveredByAsync(OWLOntology ontology, OWLNamedIndividual fromFeatureUri, OWLLiteral toFeatureLiteral)
            => CheckSpatialRelationAsync(ontology, fromFeatureUri, toFeatureLiteral, GEOEnums.GeoSpatialRelation.CoveredBy);

        /// <summary>
        /// Checks if the first given GeoSPARQL feature covers the second given GeoSPARQL feature.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static Task<bool> CheckCoversAsync(OWLOntology ontology, OWLNamedIndividual fromFeatureUri, OWLNamedIndividual toFeatureUri)
            => CheckSpatialRelationAsync(ontology, fromFeatureUri, toFeatureUri, GEOEnums.GeoSpatialRelation.Covers);

        /// <summary>
        /// Checks if the given GeoSPARQL feature covers the given GeoSPARQL literal.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public static Task<bool> CheckCoversAsync(OWLOntology ontology, OWLNamedIndividual fromFeatureUri, OWLLiteral toFeatureLiteral)
            => CheckSpatialRelationAsync(ontology, fromFeatureUri, toFeatureLiteral, GEOEnums.GeoSpatialRelation.Covers);
        #endregion

        #endregion

        #region Utilities
        // Regex to get SRS declaration from GML headers
        private static readonly Regex GMLSrsNameRegex = new Regex("srsName\\s*=\\s*\"([^\"]+)\"", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        /// <summary>
        /// Wraps the given WKT/GML typed literal into an OWLLiteral, propagating null (no result) as-is.
        /// </summary>
        internal static OWLLiteral WrapNullableLiteral(RDFTypedLiteral literal)
            => literal == null ? null : new OWLLiteral(literal);

        /// <summary>
        /// Parses the given WKT/GML typed literal into its WGS84 geometry, after validating that it does not
        /// declare a CRS other than WGS84 (EWKT "SRID=..." prefix or GML "srsName" attribute).
        /// </summary>
        /// <exception cref="OWLException"></exception>
        internal static Geometry ParseAndValidateWGS84Geometry(RDFTypedLiteral literal)
        {
            bool isWKT = literal.Datatype.TargetDatatype == RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT;
            if (isWKT)
            {
                // Accept only SRID=4326 if SRS is explicitly provided
                if (literal.Value.TrimStart().StartsWith("SRID=", StringComparison.OrdinalIgnoreCase)
                     && !literal.Value.TrimStart().StartsWith("SRID=4326;", StringComparison.OrdinalIgnoreCase))
                    throw new OWLException($"Cannot analyze geometry because given WKT literal declares a non-WGS84 SRID (only EPSG:4326 is supported): '{literal.Value}'");
            }
            else
            {
                Match srsNameMatch = GMLSrsNameRegex.Match(literal.Value);
                if (srsNameMatch.Success)
                {
                    string srsName = srsNameMatch.Groups[1].Value;
                    bool isWGS84 = srsName.EndsWith("4326", StringComparison.Ordinal)
                                    || srsName.EndsWith("CRS84", StringComparison.OrdinalIgnoreCase);
                    if (!isWGS84)
                        throw new OWLException($"Cannot analyze geometry because given GML literal declares a non-WGS84 CRS (only EPSG:4326/CRS84 is supported): '{srsName}'");
                }
            }

            Geometry wgs84Geometry = isWKT ? WKTReader.Read(literal.Value) : GMLReader.Read(literal.Value);
            wgs84Geometry.SRID = 4326;
            return wgs84Geometry;
        }

        /// <summary>
        /// Ensures the given geometry is neither empty nor topologically invalid before it is fed into a spatial
        /// analysis (Boundary/Buffer/Centroid/ConvexHull/Envelope), which would otherwise silently propagate a
        /// degenerate result (e.g. "POINT EMPTY") without diagnostics.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        internal static void EnsureValidNonEmptyGeometry(Geometry geometry, string context)
        {
            if (geometry.IsEmpty)
                throw new OWLException($"Cannot analyze geometry '{context}' because it is empty");
            if (!geometry.IsValid)
                throw new OWLException($"Cannot analyze geometry '{context}' because it is not topologically valid");
        }

        /// <summary>
        /// Evaluates the given pairwise topological relation between two WGS84 geometries.
        /// </summary>
        internal static bool EvaluateSpatialRelation(Geometry wgs84From, Geometry wgs84To, GEOEnums.GeoSpatialRelation relation)
        {
            //Relate the geometries on a dynamic LAEA centered halfway between them, as the GeoSPARQL functions of RDFSharp do
            (double centerLon, double centerLat) = RDFGeoConverter.GetDynamicLAEACenter(wgs84From, wgs84To);
            (MathTransform forward, _) = RDFGeoConverter.CreateDynamicLAEATransforms(centerLon, centerLat);
            Geometry lazFrom = RDFGeoConverter.ApplyTransform(wgs84From, forward);
            Geometry lazTo = RDFGeoConverter.ApplyTransform(wgs84To, forward);

            switch (relation)
            {
                case GEOEnums.GeoSpatialRelation.Equals: return lazFrom.Equals(lazTo);
                case GEOEnums.GeoSpatialRelation.Disjoint: return lazFrom.Disjoint(lazTo);
                case GEOEnums.GeoSpatialRelation.Touches: return lazFrom.Touches(lazTo);
                case GEOEnums.GeoSpatialRelation.Crosses: return lazFrom.Crosses(lazTo);
                case GEOEnums.GeoSpatialRelation.Overlaps: return lazFrom.Overlaps(lazTo);
                case GEOEnums.GeoSpatialRelation.Intersects: return lazFrom.Intersects(lazTo);
                case GEOEnums.GeoSpatialRelation.Within: return lazFrom.Within(lazTo);
                case GEOEnums.GeoSpatialRelation.Contains: return lazFrom.Contains(lazTo);
                case GEOEnums.GeoSpatialRelation.CoveredBy: return lazFrom.CoveredBy(lazTo);
                case GEOEnums.GeoSpatialRelation.Covers: return lazFrom.Covers(lazTo);
                default: return false;
            }
        }

        /// <summary>
        /// Checks the given pairwise topological relation between the given GeoSPARQL features from the working ontology.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        internal static async Task<bool> CheckSpatialRelationAsync(OWLOntology ontology, OWLNamedIndividual fromFeatureUri, OWLNamedIndividual toFeatureUri, GEOEnums.GeoSpatialRelation relation)
        {
            #region Guards
            if (ontology == null)
                throw new OWLException($"Cannot check spatial relation between features because given '{nameof(ontology)}' parameter is null");
            if (fromFeatureUri == null)
                throw new OWLException($"Cannot check spatial relation between features because given '{nameof(fromFeatureUri)}' parameter is null");
            if (toFeatureUri == null)
                throw new OWLException($"Cannot check spatial relation between features because given '{nameof(toFeatureUri)}' parameter is null");
            #endregion

            GEOGeometryReader geometryReader = new GEOGeometryReader(ontology);

            //Collect WGS84 geometries of "From" feature
            Geometry defaultGeometryFrom = geometryReader.GetDefaultGeometry(fromFeatureUri.GetIRI());
            List<Geometry> geometriesFrom = geometryReader.GetSecondaryGeometries(fromFeatureUri.GetIRI());
            if (defaultGeometryFrom != null)
                geometriesFrom.Insert(0, defaultGeometryFrom);

            //Collect WGS84 geometries of "To" feature
            Geometry defaultGeometryTo = geometryReader.GetDefaultGeometry(toFeatureUri.GetIRI());
            List<Geometry> geometriesTo = geometryReader.GetSecondaryGeometries(toFeatureUri.GetIRI());
            if (defaultGeometryTo != null)
                geometriesTo.Insert(0, defaultGeometryTo);

            //A relation holds between the features if it holds between any of their (possibly multiple) geometries
            return geometriesFrom.Any(fromGeom => geometriesTo.Any(toGeom => EvaluateSpatialRelation(fromGeom, toGeom, relation)));
        }

        /// <summary>
        /// Checks the given pairwise topological relation between the given GeoSPARQL feature and the given GeoSPARQL literal.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        internal static async Task<bool> CheckSpatialRelationAsync(OWLOntology ontology, OWLNamedIndividual fromFeatureUri, OWLLiteral toFeatureLiteral, GEOEnums.GeoSpatialRelation relation)
        {
            #region Guards
            if (ontology == null)
                throw new OWLException($"Cannot check spatial relation between features because given '{nameof(ontology)}' parameter is null");
            if (fromFeatureUri == null)
                throw new OWLException($"Cannot check spatial relation between features because given '{nameof(fromFeatureUri)}' parameter is null");
            if (toFeatureLiteral == null)
                throw new OWLException($"Cannot check spatial relation between features because given '{nameof(toFeatureLiteral)}' parameter is null");
            if (!(toFeatureLiteral.GetLiteral() is RDFTypedLiteral toFeatureTypedLiteral) || !toFeatureTypedLiteral.HasGeographicDatatype())
                throw new OWLException($"Cannot check spatial relation between features because given '{nameof(toFeatureLiteral)}' parameter is not a geographic typed literal");
            #endregion

            GEOGeometryReader geometryReader = new GEOGeometryReader(ontology);

            //Collect WGS84 geometries of "From" feature
            Geometry defaultGeometryFrom = geometryReader.GetDefaultGeometry(fromFeatureUri.GetIRI());
            List<Geometry> geometriesFrom = geometryReader.GetSecondaryGeometries(fromFeatureUri.GetIRI());
            if (defaultGeometryFrom != null)
                geometriesFrom.Insert(0, defaultGeometryFrom);

            //Transform "To" feature into WGS84 geometry
            Geometry wgs84GeometryTo = ParseAndValidateWGS84Geometry(toFeatureTypedLiteral);

            //A relation holds between the features if it holds between any geometry of the feature and the literal
            return geometriesFrom.Any(fromGeom => EvaluateSpatialRelation(fromGeom, wgs84GeometryTo, relation));
        }

        /// <summary>
        /// Gives the GeoSPARQL features of the ontology with their WGS84 geometries, limited to the requested feature when one is given.
        /// </summary>
        internal static Task<Dictionary<string,List<Geometry>>> GetFeaturesWithGeometriesAsync(this OWLOntology ontology, RDFResource featureIRI=null)
        {
            //The geometries of each feature, under its IRI: a feature without readable geometries keeps an empty entry
            Dictionary<string,List<Geometry>> featuresWithGeometry = new Dictionary<string,List<Geometry>>();

            //The geometries of every feature come from one reading of the ontology, instead of one reading per feature
            GEOGeometryReader geometryReader = new GEOGeometryReader(ontology);

            //A requested feature is read alone, provided the ontology declares it a geosparql:Feature
            if (featureIRI != null
                 && ontology.CheckIsIndividualOf(RDFVocabulary.GEOSPARQL.FEATURE.ToEntity<OWLClass>(), featureIRI.ToEntity<OWLNamedIndividual>()))
            {
                AddGeometriesOfFeature(featureIRI);
            }

            //Otherwise every geosparql:Feature of the ontology is read, as the spatial queries compare a feature with all the others
            else
            {
                foreach (OWLIndividualExpression featureIdv in ontology.GetIndividualsOf(RDFVocabulary.GEOSPARQL.FEATURE.ToEntity<OWLClass>()))
                    AddGeometriesOfFeature(featureIdv.GetIRI());
            }

            //The spatial queries measure the features on these geometries
            return Task.FromResult(featuresWithGeometry);

            #region Utilities
            void AddGeometriesOfFeature(RDFResource featureIdvIRI)
            {
                //The feature gets its entry even without geometries, so that the caller knows it was found
                string featureIRIString = featureIdvIRI.ToString();
                if (!featuresWithGeometry.ContainsKey(featureIRIString))
                    featuresWithGeometry.Add(featureIRIString, new List<Geometry>());

                //The default geometry comes first: the queries that read one geometry per feature take it
                Geometry defaultGeometry = geometryReader.GetDefaultGeometry(featureIdvIRI);
                if (defaultGeometry != null)
                    featuresWithGeometry[featureIRIString].Add(defaultGeometry);

                //The secondary geometries follow, so that a feature without a default one is still measured
                List<Geometry> secondaryGeometries = geometryReader.GetSecondaryGeometries(featureIdvIRI);
                if (secondaryGeometries.Count > 0)
                    featuresWithGeometry[featureIRIString].AddRange(secondaryGeometries);
            }
            #endregion
        }

        /// <summary>
        /// Reads the WGS84 geometries of the features from one reading of the ontology, shared by a whole spatial query.
        /// </summary>
        private sealed class GEOGeometryReader
        {
            //The geometries each feature names through geosparql:defaultGeometry, by feature
            private readonly ILookup<long, RDFResource> defaultGeometries;

            //The geometries each feature names through geosparql:hasGeometry, by feature
            private readonly ILookup<long, RDFResource> secondaryGeometries;

            //The WKT serializations of the geometries, by geometry
            private readonly ILookup<long, OWLDataPropertyAssertion> wktSerializations;

            //The GML serializations of the geometries, by geometry
            private readonly ILookup<long, OWLDataPropertyAssertion> gmlSerializations;

            /// <summary>
            /// Indexes the geometries of the features of the given ontology with their serializations.
            /// </summary>
            internal GEOGeometryReader(OWLOntology ontology)
            {
                //The assertions are read once, indexed by property: a query on every feature touches only the four properties of geometries
                OWLKnowledgeContext knowledgeContext = new OWLKnowledgeContext(ontology);

                //A feature names its geometries on the source side of the assertions
                defaultGeometries = knowledgeContext.GetObjectAssertions(RDFVocabulary.GEOSPARQL.DEFAULT_GEOMETRY.ToEntity<OWLObjectProperty>())
                    .ToLookup(asn => asn.SourceIndividualExpression.GetIRI().PatternMemberID, asn => asn.TargetIndividualExpression.GetIRI());
                secondaryGeometries = knowledgeContext.GetObjectAssertions(RDFVocabulary.GEOSPARQL.HAS_GEOMETRY.ToEntity<OWLObjectProperty>())
                    .ToLookup(asn => asn.SourceIndividualExpression.GetIRI().PatternMemberID, asn => asn.TargetIndividualExpression.GetIRI());

                //A geometry carries its serializations as literals of geosparql:asWKT and geosparql:asGML
                wktSerializations = knowledgeContext.GetDataAssertions(RDFVocabulary.GEOSPARQL.AS_WKT.ToEntity<OWLDataProperty>())
                    .ToLookup(asn => asn.IndividualExpression.GetIRI().PatternMemberID);
                gmlSerializations = knowledgeContext.GetDataAssertions(RDFVocabulary.GEOSPARQL.AS_GML.ToEntity<OWLDataProperty>())
                    .ToLookup(asn => asn.IndividualExpression.GetIRI().PatternMemberID);
            }

            /// <summary>
            /// Gives the default WGS84 geometry of the given feature: null when it has none.
            /// </summary>
            /// <exception cref="OWLException"></exception>
            internal Geometry GetDefaultGeometry(RDFResource featureUri)
            {
                //GeoSPARQL allows one default geometry per feature: the first one read stands for it
                List<Geometry> defaultGeometriesOfFeature = ReadGeometries(featureUri, defaultGeometries);
                return defaultGeometriesOfFeature.Count > 0 ? defaultGeometriesOfFeature[0] : null;
            }

            /// <summary>
            /// Gives the secondary WGS84 geometries of the given feature.
            /// </summary>
            /// <exception cref="OWLException"></exception>
            internal List<Geometry> GetSecondaryGeometries(RDFResource featureUri)
                //The secondary geometries are all those the feature names through geosparql:hasGeometry
                => ReadGeometries(featureUri, secondaryGeometries);

            /// <summary>
            /// Gives the WGS84 geometries the given feature names in the given lookup, preferring WKT over GML serializations.
            /// </summary>
            /// <exception cref="OWLException"></exception>
            private List<Geometry> ReadGeometries(RDFResource featureUri, ILookup<long, RDFResource> geometriesByFeature)
            {
                //The geometries read for the feature, each one tagged with its IRI
                List<Geometry> featureGeometries = new List<Geometry>();

                //A feature naming no geometry through this property has nothing to measure
                List<RDFResource> geometryUris = geometriesByFeature[featureUri.PatternMemberID].ToList();
                if (geometryUris.Count == 0)
                    return featureGeometries;

                //All the geometries of the feature are read from one kind of serialization, WKT as soon as one of them has it
                bool preferWKT = geometryUris.Any(geometryUri => wktSerializations[geometryUri.PatternMemberID].Any());
                ILookup<long, OWLDataPropertyAssertion> preferredSerializations = preferWKT ? wktSerializations : gmlSerializations;

                //Every geometry with a serialization of the preferred kind becomes a WGS84 geometry
                foreach (RDFResource geometryUri in geometryUris)
                {
                    //A geometry lacking the preferred serialization is not an error, just nothing to analyze
                    OWLDataPropertyAssertion serializationAsn = preferredSerializations[geometryUri.PatternMemberID].FirstOrDefault();
                    if (serializationAsn == null)
                        continue;

                    try
                    {
                        //A geometry of the ontology passes the same WGS84 check as a literal given to a helper: its coordinates are read as longitude and latitude
                        Geometry wgs84Geometry = ParseAndValidateWGS84Geometry((RDFTypedLiteral)serializationAsn.Literal.GetLiteral());

                        //The geometry remembers its IRI, which GetSpatialFeatureAsync gives back with the coordinates
                        wgs84Geometry.UserData = geometryUri.ToString();
                        featureGeometries.Add(wgs84Geometry);
                    }
                    catch (OWLException ex)
                    {
                        //The check rejects only a literal that names another reference system, whose coordinates would be measured as degrees
                        throw new OWLException($"Cannot analyze geometry '{geometryUri}' because its {(preferWKT ? "WKT" : "GML")} serialization declares a non-WGS84 reference system", ex);
                    }
                    catch (Exception ex)
                    {
                        //Any other failure comes from a literal that is no well-formed WKT or GML
                        throw new OWLException($"Cannot analyze geometry '{geometryUri}' because its {(preferWKT ? "WKT" : "GML")} serialization is malformed", ex);
                    }
                }

                //The geometries go to the spatial query in the order the feature names them
                return featureGeometries;
            }
        }

        /// <summary>
        /// Compares the given pair of coordinates according to the specified direction of analysis.
        /// </summary>
        private static bool MatchCoordinates(Coordinate c1, Coordinate c2, GEOEnums.GeoDirections geoDirection)
        {
            switch (geoDirection)
            {
                case GEOEnums.GeoDirections.North:
                    return c1.Y > c2.Y;
                case GEOEnums.GeoDirections.East:
                    return c1.X > c2.X;
                case GEOEnums.GeoDirections.South:
                    return c1.Y < c2.Y;
                case GEOEnums.GeoDirections.West:
                    return c1.X < c2.X;
                case GEOEnums.GeoDirections.NorthEast:
                    return c1.Y > c2.Y && c1.X > c2.X;
                case GEOEnums.GeoDirections.NorthWest:
                    return c1.Y > c2.Y && c1.X < c2.X;
                case GEOEnums.GeoDirections.SouthEast:
                    return c1.Y < c2.Y && c1.X > c2.X;
                case GEOEnums.GeoDirections.SouthWest:
                    return c1.Y < c2.Y && c1.X < c2.X;
            }
            return false;
        }

        /// <summary>
        /// Performs the given type of spatial analysis on the given ontology feature.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        private static async Task<RDFTypedLiteral> AnalyzeFeatureAsync(OWLOntology ontology, RDFResource featureUri, GEOEnums.GeoAnalysis geoAnalysis, double? geoAnalysisParam=null)
        {
            #region Guards
            if (ontology == null)
                throw new OWLException($"Cannot analyze feature because given '{nameof(ontology)}' parameter is null");
            if (featureUri == null)
                throw new OWLException($"Cannot analyze feature because given '{nameof(featureUri)}' parameter is null");
            #endregion

            #region Utilities
            Geometry AnalyzeFeature(Geometry featureToAnalyze)
            {
                switch (geoAnalysis)
                {
                    case GEOEnums.GeoAnalysis.Boundary:
                        return featureToAnalyze.Boundary;
                    case GEOEnums.GeoAnalysis.Buffer:
                        return featureToAnalyze.Buffer(geoAnalysisParam ?? 0);
                    case GEOEnums.GeoAnalysis.Centroid:
                        return featureToAnalyze.Centroid;
                    case GEOEnums.GeoAnalysis.ConvexHull:
                        return featureToAnalyze.ConvexHull();
                    case GEOEnums.GeoAnalysis.Envelope:
                        return featureToAnalyze.Envelope;
                    //Just for compiler purpose...
                    default: return featureToAnalyze;
                }
            }
            #endregion

            GEOGeometryReader geometryReader = new GEOGeometryReader(ontology);

            //Analyze default geometry of feature, using dynamic LAEA centered on it for accurate, uniform precision
            Geometry defaultGeometry = geometryReader.GetDefaultGeometry(featureUri);
            if (defaultGeometry != null)
            {
                EnsureValidNonEmptyGeometry(defaultGeometry, featureUri.ToString());
                Point centroid = defaultGeometry.Centroid;
                (MathTransform forward, MathTransform inverse) = RDFGeoConverter.CreateDynamicLAEATransforms(centroid.X, centroid.Y);
                Geometry lazGeometry = RDFGeoConverter.ApplyTransform(defaultGeometry, forward);
                Geometry computedGeometryAZ = AnalyzeFeature(lazGeometry);
                Geometry computedGeometryWGS84 = RDFGeoConverter.ApplyTransform(computedGeometryAZ, inverse);
                return new RDFTypedLiteral(WKTWriter.Write(computedGeometryWGS84).Replace("LINEARRING", "LINESTRING"), RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT);
            }

            //Analyze secondary geometries of feature, using dynamic LAEA centered on the first one
            List<Geometry> secondaryGeometries = geometryReader.GetSecondaryGeometries(featureUri);
            if (secondaryGeometries.Count > 0)
            {
                EnsureValidNonEmptyGeometry(secondaryGeometries[0], featureUri.ToString());
                Point centroid = secondaryGeometries[0].Centroid;
                (MathTransform forward, MathTransform inverse) = RDFGeoConverter.CreateDynamicLAEATransforms(centroid.X, centroid.Y);
                Geometry lazGeometry = RDFGeoConverter.ApplyTransform(secondaryGeometries[0], forward);
                Geometry computedGeometryAZ = AnalyzeFeature(lazGeometry);
                Geometry computedGeometryWGS84 = RDFGeoConverter.ApplyTransform(computedGeometryAZ, inverse);
                return new RDFTypedLiteral(WKTWriter.Write(computedGeometryWGS84).Replace("LINEARRING", "LINESTRING"), RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT);
            }

            return null;
        }

        /// <summary>
        /// Performs the given type of spatial analysis on the given geospatial literal.
        /// </summary>
        /// <exception cref="OWLException"></exception>
        private static Task<RDFTypedLiteral> AnalyzeLiteralAsync(RDFTypedLiteral featureLiteral, GEOEnums.GeoAnalysis geoAnalysis, double? geoAnalysisParam=null)
        {
            #region Guards
            if (featureLiteral == null)
                throw new OWLException($"Cannot analyze literal because given '{nameof(featureLiteral)}' parameter is null");
            if (!featureLiteral.HasGeographicDatatype())
                throw new OWLException($"Cannot analyze literal because given '{nameof(featureLiteral)}' parameter is not a geographic typed literal");
            #endregion

            #region Utilities
            Geometry AnalyzeFeature(Geometry featureToAnalyze)
            {
                switch (geoAnalysis)
                {
                    case GEOEnums.GeoAnalysis.Boundary:
                        return featureToAnalyze.Boundary;
                    case GEOEnums.GeoAnalysis.Buffer:
                        return featureToAnalyze.Buffer(geoAnalysisParam ?? 0);
                    case GEOEnums.GeoAnalysis.Centroid:
                        return featureToAnalyze.Centroid;
                    case GEOEnums.GeoAnalysis.ConvexHull:
                        return featureToAnalyze.ConvexHull();
                    case GEOEnums.GeoAnalysis.Envelope:
                        return featureToAnalyze.Envelope;
                    //Just for compiler purpose...
                    default: return featureToAnalyze;
                }
            }
            #endregion

            //Transform feature into WGS84 geometry
            Geometry wgs84Geometry = ParseAndValidateWGS84Geometry(featureLiteral);
            EnsureValidNonEmptyGeometry(wgs84Geometry, featureLiteral.Value);

            //Using dynamic LAEA centered on the geometry itself for accurate, uniform precision
            Point centroid = wgs84Geometry.Centroid;
            (MathTransform forward, MathTransform inverse) = RDFGeoConverter.CreateDynamicLAEATransforms(centroid.X, centroid.Y);
            Geometry lazGeometry = RDFGeoConverter.ApplyTransform(wgs84Geometry, forward);
            Geometry computedGeometryAZ = AnalyzeFeature(lazGeometry);
            Geometry computedGeometryWGS84 = RDFGeoConverter.ApplyTransform(computedGeometryAZ, inverse);
            return Task.FromResult(new RDFTypedLiteral(WKTWriter.Write(computedGeometryWGS84).Replace("LINEARRING", "LINESTRING"), RDFModelEnums.RDFDatatypes.GEOSPARQL_WKT));
        }

        //The embedded T-BOX is parsed once per process, since the copies never change. GeoSPARQL and Simple Features are read
        //together because the latter uses terms declared in the former, which the RDF loader recognizes only when declared in
        //the same graph. GEOF is not embedded: its published file is a SKOS registry of functions, without any OWL axiom
        private static readonly Lazy<Task<(string[] ImportIRIs, OWLOntology Ontology)[]>> EmbeddedOntologiesLazy = new Lazy<Task<(string[] ImportIRIs, OWLOntology Ontology)[]>>(async () =>
        {
            //The single ontology handed to every initialization, with the two imports it stands for
            return new (string[] ImportIRIs, OWLOntology Ontology)[]
            {
                (new[] { RDFVocabulary.GEOSPARQL.DEREFERENCE_URI, RDFVocabulary.GEOSPARQL.SF.DEREFERENCE_URI },
                 await OWLOntology.FromRDFGraphAsync(await (await ReadEmbeddedGraphAsync("geosparql.ttl")).UnionWithAsync(await ReadEmbeddedGraphAsync("sf.ttl"))))
            };

            //Parses a Turtle copy embedded under the logical name fixed in the csproj, byte-identical to the published file
            async Task<RDFGraph> ReadEmbeddedGraphAsync(string resourceFileName)
            {
                //The resource exists by construction: the build embeds every file of GEO/Ontologies under this name
                using (Stream resourceStream = typeof(GEOHelper).Assembly.GetManifestResourceStream($"OWLSharp.Extensions.GEO.Ontologies.{resourceFileName}"))
                    return await RDFGraph.FromStreamAsync(RDFModelEnums.RDFFormats.Turtle, resourceStream);
            }
        }, LazyThreadSafetyMode.ExecutionAndPublication);
        #endregion
    }
}