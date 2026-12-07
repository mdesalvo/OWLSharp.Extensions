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

using RDFSharp.Model;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace OWLSharp.Extensions.TIME
{
    /// <summary>
    /// Register for custom temporal reference systems (TRS)
    /// </summary>
    public sealed class TIMEReferenceSystemRegistry : IEnumerable<TIMEReferenceSystem>
    {
        #region Properties
        /// <summary>
        /// Singleton instance of the register
        /// </summary>
        public static TIMEReferenceSystemRegistry Instance { get; }

        /// <summary>
        /// Count of the registered temporal reference systems (TRS)
        /// </summary>
        public static int TRSCount
            => Instance.TRS.Count;

        /// <summary>
        /// Enumerator to iterate the registered temporal reference systems (TRS)
        /// </summary>
        public static IEnumerator<TIMEReferenceSystem> TRSEnumerator
            => Instance.TRS.Values.GetEnumerator();

        /// <summary>
        /// Internal dictionary of registered temporal reference systems (TRS)
        /// </summary>
        internal ConcurrentDictionary<string,TIMEReferenceSystem> TRS { get; set; }
        #endregion

        #region Ctors
        /// <summary>
        /// Initializes the singleton register instance with standard calendar and positional temporal reference systems (TRS)
        /// </summary>
        static TIMEReferenceSystemRegistry()
        {
            Instance = new TIMEReferenceSystemRegistry
            {
                TRS = new ConcurrentDictionary<string, TIMEReferenceSystem>(new Dictionary<string, TIMEReferenceSystem>
                {
                    //Calendar TRS
                    { TIMECalendarReferenceSystem.Gregorian.ToString(), TIMECalendarReferenceSystem.Gregorian },
                    { TIMECalendarReferenceSystem.Julian.ToString(), TIMECalendarReferenceSystem.Julian },
                    //Position TRS
                    { TIMEPositionReferenceSystem.Unix.ToString(), TIMEPositionReferenceSystem.Unix },
                    { TIMEPositionReferenceSystem.Geologic.ToString(), TIMEPositionReferenceSystem.Geologic },
                    { TIMEPositionReferenceSystem.GPS.ToString(), TIMEPositionReferenceSystem.GPS },
                    { TIMEPositionReferenceSystem.TAI.ToString(), TIMEPositionReferenceSystem.TAI },
                    { TIMEPositionReferenceSystem.JulianDate.ToString(), TIMEPositionReferenceSystem.JulianDate }
                })
            };
        }
        #endregion

        #region Interfaces
        /// <summary>
        /// Gets the enumerator on the registered temporal reference systems (TRS)
        /// </summary>
        IEnumerator<TIMEReferenceSystem> IEnumerable<TIMEReferenceSystem>.GetEnumerator()
            => TRSEnumerator;

        /// <summary>
        /// Gets the enumerator on the registered temporal reference systems (TRS)
        /// </summary>
        IEnumerator IEnumerable.GetEnumerator()
            => TRSEnumerator;
        #endregion

        #region Methods
        /// <summary>
        /// Registers the given temporal reference system (TRS)
        /// </summary>
        public static void AddTRS(TIMEReferenceSystem trs)
        {
            if (trs != null)
                Instance.TRS.TryAdd(trs.ToString(), trs);
        }

        /// <summary>
        /// Checks if the given temporal reference system (TRS) is registered or not
        /// </summary>
        public static bool ContainsTRS(RDFResource trsURI)
            => trsURI != null && Instance.TRS.ContainsKey(trsURI.ToString());

        /// <summary>
        /// Gets the registered temporal reference system (TRS) matching the given URI, or null if not found
        /// </summary>
        public static TIMEReferenceSystem GetTRS(RDFResource trsURI)
        {
            if (trsURI != null && Instance.TRS.TryGetValue(trsURI.ToString(), out TIMEReferenceSystem trs))
                return trs;
            return null;
        }
        #endregion
    }
}