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
using System;
using System.Linq;

namespace OWLSharp.Extensions.TIME
{
    /// <summary>
    /// Represents a calendar-based temporal reference system that defines how time is measured and organized
    /// through cyclic units (years, months, days, hours, minutes, seconds). It includes metrics specifying
    /// the structure of these units, rules for leap years, and the relationships between temporal divisions.
    /// Examples include the Gregorian calendar, Julian calendar, or any custom calendar system with defined periodicity.
    /// </summary>
    public sealed class TIMECalendarReferenceSystem : TIMEReferenceSystem
    {
        #region Built-Ins
        /// <summary>
        /// Gregorian calendar TRS (ISO 8601)
        /// </summary>
        public static readonly TIMECalendarReferenceSystem Gregorian = new TIMECalendarReferenceSystem(
            new RDFResource("http://www.opengis.net/def/uom/ISO-8601/0/Gregorian"),
            new TIMECalendarReferenceSystemMetrics(60, 60, 24, 7, new uint[] { 31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31 })
                .SetLeapYearRule(year => {
                    return (year % 4 == 0 && year % 100 != 0) || year % 400 == 0
                        ? new uint[] { 31, 29, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31 }
                        : new uint[] { 31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31 }; })
                //Its year 0 begins at the midnight of Julian Date 1721059.5, 2 days after the year 0 of the Julian calendar
                .SetEpoch(1721059.5));

        /// <summary>
        /// Julian calendar TRS
        /// </summary>
        public static readonly TIMECalendarReferenceSystem Julian = new TIMECalendarReferenceSystem(
            new RDFResource("http://dbpedia.org/resource/Julian_calendar"),
            new TIMECalendarReferenceSystemMetrics(60, 60, 24, 7, new uint[] { 31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31 })
                .SetLeapYearRule(year => {
                    return year % 4 == 0
                        ? new uint[] { 31, 29, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31 }
                        : new uint[] { 31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31 }; })
                //Its year 0 begins at the midnight of Julian Date 1721057.5, 2 days before the year 0 of the Gregorian calendar
                .SetEpoch(1721057.5));
        #endregion

        #region Properties
        /// <summary>
        /// The metrics defining the mathematical structure and temporal organization of this calendar TRS,
        /// including unit relationships (seconds/minutes/hours/days), month configurations, and leap year rules
        /// used for all temporal calculations and conversions.
        /// </summary>
        public TIMECalendarReferenceSystemMetrics Metrics { get; }
        #endregion

        #region Ctors
        /// <summary>
        /// Builds a calendar TRS with the given name and the given metrics
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public TIMECalendarReferenceSystem(RDFResource trsUri, TIMECalendarReferenceSystemMetrics trsMetrics) : base(trsUri)
            => Metrics = trsMetrics ?? throw new OWLException($"Cannot create calendar-based TRS because given '{nameof(trsMetrics)}' parameter is null");
        #endregion
    }

    /// <summary>
    /// Encapsulates the mathematical structure and rules that define how time is measured and organized
    /// within a calendar-based temporal reference system. It specifies the fundamental temporal units
    /// (seconds per minute, minutes per hour, hours per day), the month structure with day counts for each month,
    /// and optionally a leap year rule for handling calendar variations.
    /// The class also provides derived properties like total days per year, number of months, and a flag indicating
    /// whether the calendar has exact (non-variable) metrics, enabling the framework to perform accurate temporal
    /// calculations while remaining agnostic to any specific calendar implementation.
    /// </summary>
    public sealed class TIMECalendarReferenceSystemMetrics
    {
        #region Properties
        /// <summary>
        /// Defines the number of seconds in one minute for this calendar system (e.g: 60 in most Earth-based calendars)
        /// </summary>
        public uint SecondsInMinute { get; }

        /// <summary>
        /// Defines the number of minutes in one hour for this calendar system (e.g: 60 in most Earth-based calendars)
        /// </summary>
        public uint MinutesInHour { get; }

        /// <summary>
        /// Defines the number of hours in one day for this calendar system (e.g: 24 in most Earth-based calendars)
        /// </summary>
        public uint HoursInDay { get; }

        /// <summary>
        /// The number of days in one week for this calendar system (e.g., 7 in most Earth-based calendars)
        /// </summary>
        public uint DaysInWeek { get; }

        /// <summary>
        /// An array defining the number of days in each month of a standard (non-leap) year,
        /// with array length determining the number of months in the calendar
        /// </summary>
        public uint[] Months { get; }

        //Derived

        /// <summary>
        /// Derived property that calculates the total number of days in a standard year by summing all month lengths
        /// </summary>
        public uint DaysInYear { get; }

        /// <summary>
        /// Derived property that returns the total number of months in the calendar year (the length of the Months array)
        /// </summary>
        public uint MonthsInYear { get; }
        
        /// <summary>
        /// Derived property that calculates the total number of seconds in one day for this calendar system
        /// </summary>
        public double SecondsPerDay { get; }

        /// <summary>
        /// Derived property indicating whether the calendar has fixed, non-variable metrics,
        /// determining if months/years can be precisely calculated or must be approximated as days
        /// </summary>
        public bool HasExactMetric { get; }

        /// <summary>
        /// Optional function that takes a year as input and returns the month structure for that specific year,
        /// enabling variable-length years (e.g., leap years with 29 days in February instead of 28)
        /// </summary>
        public Func<double,uint[]> LeapYearRule { get; internal set; }

        /// <summary>
        /// The Julian Date at which the year 0 of the calendar begins, the anchor through which coordinates move between calendars
        /// </summary>
        public double? EpochJulianDate { get; internal set; }
        #endregion

        #region Ctors
        /// <summary>
        /// Builds the metrics for a calendar TRS with the given specifications
        /// </summary>
        /// <exception cref="OWLException"></exception>
        public TIMECalendarReferenceSystemMetrics(uint secondsInMinute, uint minutesInHour, uint hoursInDay, uint daysInWeek, uint[] months)
        {
            #region Guards
            if (secondsInMinute == 0)
                throw new OWLException($"Cannot build calendar metrics because given '{nameof(secondsInMinute)}' parameter must be greater than zero");
            if (minutesInHour == 0)
                throw new OWLException($"Cannot build calendar metrics because given '{nameof(minutesInHour)}' parameter must be greater than zero");
            if (hoursInDay == 0)
                throw new OWLException($"Cannot build calendar metrics because given '{nameof(hoursInDay)}' parameter must be greater than zero");
            if (months == null)
                throw new OWLException($"Cannot build calendar metrics because given '{nameof(months)}' parameter is null");
            if (months.Length == 0)
                throw new OWLException($"Cannot build calendar metrics because given '{nameof(months)}' parameter must contain at least one element");
            if (months.Contains<uint>(0))
                throw new OWLException($"Cannot build calendar metrics because given '{nameof(months)}' parameter must contain all elements greater than zerp");
            #endregion

            SecondsInMinute = secondsInMinute;
            MinutesInHour = minutesInHour;
            HoursInDay = hoursInDay;
            DaysInWeek = daysInWeek;
            Months = months;

            //Derived
            DaysInYear = Convert.ToUInt32(months.Sum(m => m));
            MonthsInYear = Convert.ToUInt32(months.Length);
            HasExactMetric = months.Distinct().Count() == 1;
            SecondsPerDay = (double)secondsInMinute * minutesInHour * hoursInDay;
        }
        #endregion

        #region Methods
        /// <summary>
        /// Sets the function for determining if a given working year is leap or not,
        /// so that the Months array of the calendar TRS automatically reflects this
        /// </summary>
        public TIMECalendarReferenceSystemMetrics SetLeapYearRule(Func<double,uint[]> leapYearRule)
        {
            LeapYearRule = leapYearRule;
            return this;
        }

        /// <summary>
        /// Sets the Julian Date at which the year 0 of the calendar begins, so that its dates convert to and from other calendars
        /// </summary>
        public TIMECalendarReferenceSystemMetrics SetEpoch(double epochJulianDate)
        {
            //The epoch places the calendar on the day count that every calendar shares
            EpochJulianDate = epochJulianDate;
            return this;
        }
        #endregion
    }
}