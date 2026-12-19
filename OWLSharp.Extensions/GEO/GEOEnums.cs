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

namespace OWLSharp.Extensions.GEO
{
    /// <summary>
    /// GEOEnums represents a collector for all the enumerations used by the "OWLSharp.Extensions.GEO" namespace
    /// </summary>
    public static class GEOEnums
    {
        /// <summary>
        /// Indicates the direction requested for the proximity analysis of a spatial feature
        /// </summary>
        public enum GeoDirections
        {
            /// <summary>
            /// Will search for features located north of the starting feature
            /// </summary>
            North = 1,
            /// <summary>
            /// Will search for features located east of the starting feature
            /// </summary>
            East = 2,
            /// <summary>
            /// Will search for features located south of the starting feature
            /// </summary>
            South = 3,
            /// <summary>
            /// Will search for features located west of the starting feature
            /// </summary>
            West = 4,
            /// <summary>
            /// Will search for features located north-east of the starting feature
            /// </summary>
            NorthEast = 5,
            /// <summary>
            /// Will search for features located north-west of the starting feature
            /// </summary>
            NorthWest = 6,
            /// <summary>
            /// Will search for features located south-east of the starting feature
            /// </summary>
            SouthEast = 7,
            /// <summary>
            /// Will search for features located south-west of the starting feature
            /// </summary>
            SouthWest = 8
        }

        /// <summary>
        /// GEOReasonerRules represents an enumeration for supported GeoSPARQL reasoner rules on the RCC8 relations
        /// </summary>
        public enum GEOReasonerRules
        {
            /// <summary>
            /// RCC8DC(?F1,?F2) ^ RCC8EQ(?F2,?F3) -> RCC8DC(?F1,?F3)
            /// </summary>
            DcEqEntailment = 1,
            /// <summary>
            /// RCC8DC(?F1,?F2) ^ RCC8NTPPI(?F2,?F3) -> RCC8DC(?F1,?F3)
            /// </summary>
            DcNtppiEntailment = 2,
            /// <summary>
            /// RCC8DC(?F1,?F2) -> RCC8DC(?F2,?F1)
            /// </summary>
            DcSymmetryEntailment = 3,
            /// <summary>
            /// RCC8DC(?F1,?F2) ^ RCC8TPPI(?F2,?F3) -> RCC8DC(?F1,?F3)
            /// </summary>
            DcTppiEntailment = 4,
            /// <summary>
            /// RCC8EC(?F1,?F2) ^ RCC8EQ(?F2,?F3) -> RCC8EC(?F1,?F3)
            /// </summary>
            EcEqEntailment = 5,
            /// <summary>
            /// RCC8EC(?F1,?F2) ^ RCC8NTPPI(?F2,?F3) -> RCC8DC(?F1,?F3)
            /// </summary>
            EcNtppiEntailment = 6,
            /// <summary>
            /// RCC8EC(?F1,?F2) -> RCC8EC(?F2,?F1)
            /// </summary>
            EcSymmetryEntailment = 7,
            /// <summary>
            /// RCC8EQ(?F1,?F2) ^ RCC8DC(?F2,?F3) -> RCC8DC(?F1,?F3)
            /// </summary>
            EqDcEntailment = 8,
            /// <summary>
            /// RCC8EQ(?F1,?F2) ^ RCC8EC(?F2,?F3) -> RCC8EC(?F1,?F3)
            /// </summary>
            EqEcEntailment = 9,
            /// <summary>
            /// RCC8EQ(?F1,?F2) ^ RCC8EQ(?F2,?F3) -> RCC8EQ(?F1,?F3)
            /// </summary>
            EqEqEntailment = 10,
            /// <summary>
            /// RCC8EQ(?F1,?F2) ^ RCC8NTPP(?F2,?F3) -> RCC8NTPP(?F1,?F3)
            /// </summary>
            EqNtppEntailment = 11,
            /// <summary>
            /// RCC8EQ(?F1,?F2) ^ RCC8NTPPI(?F2,?F3) -> RCC8NTPPI(?F1,?F3)
            /// </summary>
            EqNtppiEntailment = 12,
            /// <summary>
            /// RCC8EQ(?F1,?F2) ^ RCC8PO(?F2,?F3) -> RCC8PO(?F1,?F3)
            /// </summary>
            EqPoEntailment = 13,
            /// <summary>
            /// RCC8EQ(?F1,?F2) -> RCC8EQ(?F2,?F1)
            /// </summary>
            EqSymmetryEntailment = 14,
            /// <summary>
            /// RCC8EQ(?F1,?F2) ^ RCC8TPP(?F2,?F3) -> RCC8TPP(?F1,?F3)
            /// </summary>
            EqTppEntailment = 15,
            /// <summary>
            /// RCC8EQ(?F1,?F2) ^ RCC8TPPI(?F2,?F3) -> RCC8TPPI(?F1,?F3)
            /// </summary>
            EqTppiEntailment = 16,
            /// <summary>
            /// RCC8NTPP(?F1,?F2) ^ RCC8DC(?F2,?F3) -> RCC8DC(?F1,?F3)
            /// </summary>
            NtppDcEntailment = 17,
            /// <summary>
            /// RCC8NTPP(?F1,?F2) ^ RCC8EC(?F2,?F3) -> RCC8DC(?F1,?F3)
            /// </summary>
            NtppEcEntailment = 18,
            /// <summary>
            /// RCC8NTPP(?F1,?F2) ^ RCC8EQ(?F2,?F3) -> RCC8NTPP(?F1,?F3)
            /// </summary>
            NtppEqEntailment = 19,
            /// <summary>
            /// RCC8NTPP(?F1,?F2) -> RCC8NTPPI(?F2,?F1)
            /// </summary>
            NtppInverseEntailment = 20,
            /// <summary>
            /// RCC8NTPP(?F1,?F2) ^ RCC8NTPP(?F2,?F3) -> RCC8NTPP(?F1,?F3)
            /// </summary>
            NtppNtppEntailment = 21,
            /// <summary>
            /// RCC8NTPP(?F1,?F2) ^ RCC8TPP(?F2,?F3) -> RCC8NTPP(?F1,?F3)
            /// </summary>
            NtppTppEntailment = 22,
            /// <summary>
            /// RCC8NTPPI(?F1,?F2) ^ RCC8EQ(?F2,?F3) -> RCC8NTPPI(?F1,?F3)
            /// </summary>
            NtppiEqEntailment = 23,
            /// <summary>
            /// RCC8NTPPI(?F1,?F2) -> RCC8NTPP(?F2,?F1)
            /// </summary>
            NtppiInverseEntailment = 24,
            /// <summary>
            /// RCC8NTPPI(?F1,?F2) ^ RCC8NTPPI(?F2,?F3) -> RCC8NTPPI(?F1,?F3)
            /// </summary>
            NtppiNtppiEntailment = 25,
            /// <summary>
            /// RCC8NTPPI(?F1,?F2) ^ RCC8TPPI(?F2,?F3) -> RCC8NTPPI(?F1,?F3)
            /// </summary>
            NtppiTppiEntailment = 26,
            /// <summary>
            /// RCC8PO(?F1,?F2) ^ RCC8EQ(?F2,?F3) -> RCC8PO(?F1,?F3)
            /// </summary>
            PoEqEntailment = 27,
            /// <summary>
            /// RCC8PO(?F1,?F2) -> RCC8PO(?F2,?F1)
            /// </summary>
            PoSymmetryEntailment = 28,
            /// <summary>
            /// RCC8TPP(?F1,?F2) ^ RCC8DC(?F2,?F3) -> RCC8DC(?F1,?F3)
            /// </summary>
            TppDcEntailment = 29,
            /// <summary>
            /// RCC8TPP(?F1,?F2) ^ RCC8EQ(?F2,?F3) -> RCC8TPP(?F1,?F3)
            /// </summary>
            TppEqEntailment = 30,
            /// <summary>
            /// RCC8TPP(?F1,?F2) -> RCC8TPPI(?F2,?F1)
            /// </summary>
            TppInverseEntailment = 31,
            /// <summary>
            /// RCC8TPP(?F1,?F2) ^ RCC8NTPP(?F2,?F3) -> RCC8NTPP(?F1,?F3)
            /// </summary>
            TppNtppEntailment = 32,
            /// <summary>
            /// RCC8TPPI(?F1,?F2) ^ RCC8EQ(?F2,?F3) -> RCC8TPPI(?F1,?F3)
            /// </summary>
            TppiEqEntailment = 33,
            /// <summary>
            /// RCC8TPPI(?F1,?F2) -> RCC8TPP(?F2,?F1)
            /// </summary>
            TppiInverseEntailment = 34,
            /// <summary>
            /// RCC8TPPI(?F1,?F2) ^ RCC8NTPPI(?F2,?F3) -> RCC8NTPPI(?F1,?F3)
            /// </summary>
            TppiNtppiEntailment = 35
        }

        /// <summary>
        /// GEOValidatorRules represents an enumeration for supported GeoSPARQL validator rules
        /// </summary>
        public enum GEOValidatorRules
        {
            /// <summary>
            /// A feature should have one default geometry: the spatial queries read the first one and ignore the others
            /// </summary>
            DefaultGeometryAnalysis = 1,
            /// <summary>
            /// Two features should not be related by 2 Egenhofer relations (geo:eh*): each one excludes all the others
            /// </summary>
            EgenhoferRelationAnalysis = 2,
            /// <summary>
            /// The serializations of a geometry (geo:asWKT, geo:asGML) should describe the same shape
            /// </summary>
            GeometryMismatchAnalysis = 3,
            /// <summary>
            /// Two features should not be related by a relation that their geometries (the default ones, else their W3C coordinates) contradict
            /// </summary>
            GeometryRelationAnalysis = 4,
            /// <summary>
            /// The serializations of a geometry (geo:asWKT, geo:asGML) and the W3C coordinates of a feature (geo:lat, geo:long) should be readable as WGS84 coordinates
            /// </summary>
            GeometrySerializationAnalysis = 5,
            /// <summary>
            /// A geometry should be topologically valid: no self-intersecting area, no hole outside its shell
            /// </summary>
            GeometryValidityAnalysis = 6,
            /// <summary>
            /// Two features should not be related by 2 RCC8 relations (geo:rcc8*): each one excludes all the others
            /// </summary>
            RCC8RelationAnalysis = 7,
            /// <summary>
            /// Two features should not be related by 2 Simple Features relations (geo:sf*) that exclude each other
            /// </summary>
            SimpleFeaturesRelationAnalysis = 8
        }

        /// <summary>
        /// Indicates the type of analysis requested for a spatial feature
        /// </summary>
        internal enum GeoAnalysis
        {
            Boundary = 1,
            Buffer = 2,
            Centroid = 3,
            ConvexHull = 4,
            Envelope = 5
        }

        /// <summary>
        /// Indicates the type of pairwise topological relation requested between two spatial features
        /// </summary>
        internal enum GeoSpatialRelation
        {
            Equals = 1,
            Disjoint = 2,
            Touches = 3,
            Crosses = 4,
            Overlaps = 5,
            Intersects = 6,
            Within = 7,
            Contains = 8,
            CoveredBy = 9,
            Covers = 10,
            EgenhoferContains = 11,
            EgenhoferCoveredBy = 12,
            EgenhoferCovers = 13,
            EgenhoferInside = 14,
            EgenhoferOverlap = 15
        }
    }
}