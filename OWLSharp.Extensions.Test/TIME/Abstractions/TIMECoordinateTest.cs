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

using Microsoft.VisualStudio.TestTools.UnitTesting;
using OWLSharp.Extensions.TIME;
using RDFSharp.Model;
using System;

namespace OWLSharp.Extensions.Test.TIME;

[TestClass]
public class TIMECoordinateTest
{
    #region Tests
    [TestMethod]
    public void ShouldCreateCoordinate()
    {
        TIMECoordinate timeCoordinate = new TIMECoordinate(2010, 5, 22, 22, 45, 30);

        Assert.IsNotNull(timeCoordinate);
        Assert.AreEqual(2010, timeCoordinate.Year);
        Assert.AreEqual(5, timeCoordinate.Month);
        Assert.AreEqual(22, timeCoordinate.Day);
        Assert.AreEqual(22, timeCoordinate.Hour);
        Assert.AreEqual(45, timeCoordinate.Minute);
        Assert.AreEqual(30, timeCoordinate.Second);
        Assert.AreEqual("2010_5_22_22_45_30", timeCoordinate.ToString());
        Assert.IsNotNull(timeCoordinate.Metadata);
        Assert.IsNull(timeCoordinate.Metadata.TRS);
        Assert.IsNull(timeCoordinate.Metadata.UnitType);
        Assert.IsNull(timeCoordinate.Metadata.MonthOfYear);
        Assert.IsNull(timeCoordinate.Metadata.DayOfWeek);
        Assert.IsNull(timeCoordinate.Metadata.DayOfYear);
    }

    [TestMethod]
    public void ShouldCreateCoordinateWithMetadata()
    {
        TIMECoordinate timeCoordinate = new TIMECoordinate(2010, 5, 22, 22, 45, 30,
            new TIMECoordinateMetadata(
                TIMECalendarReferenceSystem.Gregorian,
                RDFVocabulary.TIME.UNIT_SECOND,
                RDFVocabulary.TIME.GREG.MAY,
                RDFVocabulary.TIME.SATURDAY,
                142));

        Assert.IsNotNull(timeCoordinate);
        Assert.AreEqual(2010, timeCoordinate.Year);
        Assert.AreEqual(5, timeCoordinate.Month);
        Assert.AreEqual(22, timeCoordinate.Day);
        Assert.AreEqual(22, timeCoordinate.Hour);
        Assert.AreEqual(45, timeCoordinate.Minute);
        Assert.AreEqual(30, timeCoordinate.Second);
        Assert.AreEqual("2010_5_22_22_45_30", timeCoordinate.ToString());
        Assert.IsNotNull(timeCoordinate.Metadata);
        Assert.IsNotNull(timeCoordinate.Metadata.TRS);
        Assert.IsTrue(timeCoordinate.Metadata.TRS.Equals(TIMECalendarReferenceSystem.Gregorian));
        Assert.IsNotNull(timeCoordinate.Metadata.UnitType);
        Assert.IsTrue(timeCoordinate.Metadata.UnitType.Equals(RDFVocabulary.TIME.UNIT_SECOND));
        Assert.IsNotNull(timeCoordinate.Metadata.MonthOfYear);
        Assert.IsTrue(timeCoordinate.Metadata.MonthOfYear.Equals(RDFVocabulary.TIME.GREG.MAY));
        Assert.IsNotNull(timeCoordinate.Metadata.DayOfWeek);
        Assert.IsTrue(timeCoordinate.Metadata.DayOfWeek.Equals(RDFVocabulary.TIME.SATURDAY));
        Assert.IsNotNull(timeCoordinate.Metadata.DayOfYear);
        Assert.AreEqual(142u, timeCoordinate.Metadata.DayOfYear);
    }

    [TestMethod]
    public void ShouldCreateCoordinateWithPartialValues()
    {
        TIMECoordinate timeCoordinate = new TIMECoordinate(2010, 5, 22, null, null, null);

        Assert.IsNotNull(timeCoordinate);
        Assert.AreEqual(2010, timeCoordinate.Year);
        Assert.AreEqual(5, timeCoordinate.Month);
        Assert.AreEqual(22, timeCoordinate.Day);
        Assert.IsNull(timeCoordinate.Hour);
        Assert.IsNull(timeCoordinate.Minute);
        Assert.IsNull(timeCoordinate.Second);
        Assert.AreEqual("2010_5_22_0_0_0", timeCoordinate.ToString());
        Assert.IsNotNull(timeCoordinate.Metadata);
        Assert.IsNull(timeCoordinate.Metadata.TRS);
        Assert.IsNull(timeCoordinate.Metadata.UnitType);
        Assert.IsNull(timeCoordinate.Metadata.MonthOfYear);
        Assert.IsNull(timeCoordinate.Metadata.DayOfWeek);
        Assert.IsNull(timeCoordinate.Metadata.DayOfYear);
    }

    [TestMethod]
    public void ShouldThrowExceptionOnCreatingCoordinateBecauseNegativeMonth()
        => Assert.ThrowsExactly<OWLException>(() => _ = new TIMECoordinate(2010, -5, 22, 22, 45, 30));

    [TestMethod]
    public void ShouldThrowExceptionOnCreatingCoordinateBecauseNegativeDay()
        => Assert.ThrowsExactly<OWLException>(() => _ = new TIMECoordinate(2010, 5, -22, 22, 45, 30));

    [TestMethod]
    public void ShouldThrowExceptionOnCreatingCoordinateBecauseNegativeHour()
        => Assert.ThrowsExactly<OWLException>(() => _ = new TIMECoordinate(2010, 5, 22, -22, 45, 30));

    [TestMethod]
    public void ShouldThrowExceptionOnCreatingCoordinateBecauseNegativeMinute()
        => Assert.ThrowsExactly<OWLException>(() => _ = new TIMECoordinate(2010, 5, 22, 22, -45, 30));

    [TestMethod]
    public void ShouldThrowExceptionOnCreatingCoordinateBecauseNegativeSecond()
        => Assert.ThrowsExactly<OWLException>(() => _ = new TIMECoordinate(2010, 5, 22, 22, 45, -30));

    [TestMethod]
    public void ShouldCreateCoordinateFromDateTime()
    {
        TIMECoordinate timeCoodinate = new TIMECoordinate(DateTime.Parse("2010-05-22T22:45:30Z"));

        Assert.IsNotNull(timeCoodinate);
        Assert.AreEqual(2010, timeCoodinate.Year);
        Assert.AreEqual(5, timeCoodinate.Month);
        Assert.AreEqual(22, timeCoodinate.Day);
        Assert.AreEqual(22, timeCoodinate.Hour);
        Assert.AreEqual(45, timeCoodinate.Minute);
        Assert.AreEqual(30, timeCoodinate.Second);
    }

    [TestMethod]
    [DataRow("2010-05-22T22:45:30Z", null, 1)]
    [DataRow("2010-05-22T22:45:30Z", "2009-05-22T22:45:30Z", 1)]
    [DataRow("2010-05-22T22:45:30Z", "2011-05-22T22:45:30Z", -1)]
    [DataRow("2010-05-22T22:45:30Z", "2010-04-22T22:45:30Z", 1)]
    [DataRow("2010-05-22T22:45:30Z", "2010-06-22T22:45:30Z", -1)]
    [DataRow("2010-05-22T22:45:30Z", "2010-05-21T22:45:30Z", 1)]
    [DataRow("2010-05-22T22:45:30Z", "2010-05-23T22:45:30Z", -1)]
    [DataRow("2010-05-22T22:45:30Z", "2010-05-22T21:45:30Z", 1)]
    [DataRow("2010-05-22T22:45:30Z", "2010-05-22T23:45:30Z", -1)]
    [DataRow("2010-05-22T22:45:30Z", "2010-05-22T22:44:30Z", 1)]
    [DataRow("2010-05-22T22:45:30Z", "2010-05-22T22:46:30Z", -1)]
    [DataRow("2010-05-22T22:45:30Z", "2010-05-22T22:45:29Z", 1)]
    [DataRow("2010-05-22T22:45:30Z", "2010-05-22T22:45:31Z", -1)]
    [DataRow("2010-05-22T22:45:30Z", "2010-05-22T22:45:30Z", 0)]
    public void ShouldCompareCoordinates(string leftDateTime, string rightDateTime, int expectedComparison)
    {
        TIMECoordinate leftCoordinate = new TIMECoordinate(DateTime.Parse(leftDateTime));
        TIMECoordinate rightCoordinate = rightDateTime == null ? null : new TIMECoordinate(DateTime.Parse(rightDateTime));

        Assert.AreEqual(expectedComparison, leftCoordinate.CompareTo(rightCoordinate));
    }

    [TestMethod]
    [DataRow(2011d, 05d, 22d, 22d, 45d, 30d, 2010d, 05d, 22d, 22d, 45d, 30d, 1)]
    [DataRow(2010d, 05d, 22d, 22d, 45d, 30d, 2011d, 05d, 22d, 22d, 45d, 30d, -1)]
    [DataRow(2010d, 05d, 22d, 22d, 45d, 30d, null, 05d, 22d, 22d, 45d, 30d, 1)]
    [DataRow(null, 05d, 22d, 22d, 45d, 30d, 2011d, 05d, 22d, 22d, 45d, 30d, -1)]
    [DataRow(2010d, 05d, 22d, 22d, 45d, 30d, 2010d, 04d, 22d, 22d, 45d, 30d, 1)]
    [DataRow(2010d, 04d, 22d, 22d, 45d, 30d, 2010d, 05d, 22d, 22d, 45d, 30d, -1)]
    [DataRow(2010d, 05d, 22d, 22d, 45d, 30d, 2010d, null, 22d, 22d, 45d, 30d, 1)]
    [DataRow(2010d, null, 22d, 22d, 45d, 30d, 2010d, 05d, 22d, 22d, 45d, 30d, -1)]
    [DataRow(2010d, 05d, 22d, 22d, 45d, 30d, 2010d, 05d, 21d, 22d, 45d, 30d, 1)]
    [DataRow(2010d, 05d, 21d, 22d, 45d, 30d, 2010d, 05d, 22d, 22d, 45d, 30d, -1)]
    [DataRow(2010d, 05d, 22d, 22d, 45d, 30d, 2010d, 05d, null, 22d, 45d, 30d, 1)]
    [DataRow(2010d, 05d, null, 22d, 45d, 30d, 2010d, 05d, 22d, 22d, 45d, 30d, -1)]
    [DataRow(2010d, 05d, 22d, 22d, 45d, 30d, 2010d, 05d, 22d, 21d, 45d, 30d, 1)]
    [DataRow(2010d, 05d, 22d, 21d, 45d, 30d, 2010d, 05d, 22d, 22d, 45d, 30d, -1)]
    [DataRow(2010d, 05d, 22d, 22d, 45d, 30d, 2010d, 05d, 22d, null, 45d, 30d, 1)]
    [DataRow(2010d, 05d, 22d, null, 45d, 30d, 2010d, 05d, 22d, 22d, 45d, 30d, -1)]
    [DataRow(2010d, 05d, 22d, 22d, 45d, 30d, 2010d, 05d, 22d, 22d, 44d, 30d, 1)]
    [DataRow(2010d, 05d, 22d, 22d, 44d, 30d, 2010d, 05d, 22d, 22d, 45d, 30d, -1)]
    [DataRow(2010d, 05d, 22d, 22d, 45d, 30d, 2010d, 05d, 22d, 22d, null, 30d, 1)]
    [DataRow(2010d, 05d, 22d, 22d, null, 30d, 2010d, 05d, 22d, 22d, 45d, 30d, -1)]
    [DataRow(2010d, 05d, 22d, 22d, 45d, 31d, 2010d, 05d, 22d, 22d, 45d, 30d, 1)]
    [DataRow(2010d, 05d, 22d, 22d, 45d, 29d, 2010d, 05d, 22d, 22d, 45d, 30d, -1)]
    [DataRow(2010d, 05d, 22d, 22d, 45d, 30d, 2010d, 05d, 22d, 22d, 45d, null, 1)]
    [DataRow(2010d, 05d, 22d, 22d, 45d, null, 2010d, 05d, 22d, 22d, 45d, 30d, -1)]
    [DataRow(2010d, 05d, 22d, 22d, 45d, 30d, 2010d, 05d, 22d, 22d, 45d, 30d, 0)]
    [DataRow(null, 0d, null, 0d, null, 0d, 0d, null, 0d, null, 0d, null, 0)]
    public void ShouldComparePartialCoordinates(double? year1, double? month1, double? day1, double? hour1, double? minute1, double? second1,
        double? year2, double? month2, double? day2, double? hour2, double? minute2, double? second2, int expectedComparison)
    {
        TIMECoordinate leftCoordinate = new TIMECoordinate(year1, month1, day1, hour1, minute1, second1);
        TIMECoordinate rightCoordinate = new TIMECoordinate(year2, month2, day2, hour2, minute2, second2);

        Assert.AreEqual(expectedComparison, leftCoordinate.CompareTo(rightCoordinate));
    }

    //Fix #2 evolved: cross-TRS comparison via the Julian Date
    [TestMethod]
    public void ShouldCompareCoordinatesWithDifferentRegisteredTRS()
    {
        //Julian 2024-01-01 is Gregorian 2024-01-14: in the 21st century the Julian calendar is 13 days behind
        TIMECoordinate leftCoordinate = new TIMECoordinate(2024, 1, 1, 0, 0, 0,
            new TIMECoordinateMetadata(TIMECalendarReferenceSystem.Gregorian, RDFVocabulary.TIME.UNIT_SECOND));
        TIMECoordinate rightCoordinate = new TIMECoordinate(2024, 1, 1, 0, 0, 0,
            new TIMECoordinateMetadata(TIMECalendarReferenceSystem.Julian, RDFVocabulary.TIME.UNIT_SECOND));

        //The same fields name an earlier instant in the Gregorian calendar
        int result = leftCoordinate.CompareTo(rightCoordinate);
        Assert.AreEqual(-1, result);
    }

    [TestMethod]
    [DataRow(2024d, 3d, 15d, 2024d, 3d, 2d)]   //13 days apart in the 21st century
    [DataRow(1582d, 10d, 15d, 1582d, 10d, 5d)] //the first day of the Gregorian reform
    [DataRow(0d, 1d, 1d, 0d, 1d, 3d)]          //the 2 epochs of year 0 are 2 days apart
    public void ShouldCompareSameInstantOfDifferentRegisteredTRS(double gregorianYear, double gregorianMonth, double gregorianDay, double julianYear, double julianMonth, double julianDay)
    {
        TIMECoordinate gregorianCoordinate = new TIMECoordinate(gregorianYear, gregorianMonth, gregorianDay, 0, 0, 0,
            new TIMECoordinateMetadata(TIMECalendarReferenceSystem.Gregorian, RDFVocabulary.TIME.UNIT_SECOND));
        TIMECoordinate julianCoordinate = new TIMECoordinate(julianYear, julianMonth, julianDay, 0, 0, 0,
            new TIMECoordinateMetadata(TIMECalendarReferenceSystem.Julian, RDFVocabulary.TIME.UNIT_SECOND));

        Assert.AreEqual(0, gregorianCoordinate.CompareTo(julianCoordinate));
        Assert.AreEqual(0, julianCoordinate.CompareTo(gregorianCoordinate));
    }

    [TestMethod]
    public void ShouldThrowExceptionOnComparingCoordinatesWithTRSWithoutEpoch()
    {
        TIMECalendarReferenceSystem unanchoredTRS = new TIMECalendarReferenceSystem(
            new RDFResource("ex:UnanchoredCalendar"),
            new TIMECalendarReferenceSystemMetrics(60, 60, 24, 7, [30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30]));
        TIMEReferenceSystemRegistry.AddTRS(unanchoredTRS);
        TIMECoordinate leftCoordinate = new TIMECoordinate(2024, 1, 1, 0, 0, 0,
            new TIMECoordinateMetadata(TIMECalendarReferenceSystem.Gregorian, RDFVocabulary.TIME.UNIT_SECOND));
        TIMECoordinate rightCoordinate = new TIMECoordinate(2024, 1, 1, 0, 0, 0,
            new TIMECoordinateMetadata(unanchoredTRS, RDFVocabulary.TIME.UNIT_SECOND));

        Assert.ThrowsExactly<OWLException>(() => leftCoordinate.CompareTo(rightCoordinate));
    }

    [TestMethod]
    public void ShouldThrowExceptionOnComparingCoordinatesWithUnresolvableTRS()
    {
        TIMECoordinate leftCoordinate = new TIMECoordinate(2024, 1, 1, 0, 0, 0,
            new TIMECoordinateMetadata(new RDFResource("ex:unknownTRS1"), RDFVocabulary.TIME.UNIT_SECOND));
        TIMECoordinate rightCoordinate = new TIMECoordinate(2024, 1, 1, 0, 0, 0,
            new TIMECoordinateMetadata(new RDFResource("ex:unknownTRS2"), RDFVocabulary.TIME.UNIT_SECOND));

        Assert.ThrowsExactly<OWLException>(() => leftCoordinate.CompareTo(rightCoordinate));
    }

    [TestMethod]
    public void ShouldCompareCoordinatesWithSameTRS()
    {
        TIMECoordinate leftCoordinate = new TIMECoordinate(2024, 6, 15, 12, 0, 0,
            new TIMECoordinateMetadata(TIMECalendarReferenceSystem.Gregorian, RDFVocabulary.TIME.UNIT_SECOND));
        TIMECoordinate rightCoordinate = new TIMECoordinate(2024, 1, 1, 0, 0, 0,
            new TIMECoordinateMetadata(TIMECalendarReferenceSystem.Gregorian, RDFVocabulary.TIME.UNIT_SECOND));

        Assert.AreEqual(1, leftCoordinate.CompareTo(rightCoordinate));
    }

    [TestMethod]
    public void ShouldCompareCoordinatesWhenOnlyOneTRSIsSet()
    {
        TIMECoordinate leftCoordinate = new TIMECoordinate(2024, 6, 15, 12, 0, 0,
            new TIMECoordinateMetadata(TIMECalendarReferenceSystem.Gregorian, RDFVocabulary.TIME.UNIT_SECOND));
        TIMECoordinate rightCoordinate = new TIMECoordinate(2024, 1, 1, 0, 0, 0);

        //When only one TRS is set, comparison should proceed without exception
        Assert.AreEqual(1, leftCoordinate.CompareTo(rightCoordinate));
    }

    //Fix #10: Equals/GetHashCode contract
    [TestMethod]
    public void ShouldEqualsObjectWork()
    {
        TIMECoordinate coord1 = new TIMECoordinate(2024, 1, 1, 0, 0, 0);
        TIMECoordinate coord2 = new TIMECoordinate(2024, 1, 1, 0, 0, 0);
        object coord2AsObject = coord2;

        Assert.IsTrue(coord1.Equals(coord2AsObject));
        Assert.IsFalse(coord1.Equals("not a coordinate"));
        Assert.IsFalse(coord1.Equals((object)null));
    }

    [TestMethod]
    public void ShouldGetHashCodeConsistentWithEquals()
    {
        TIMECoordinate coord1 = new TIMECoordinate(2024, 6, 15, 12, 30, 45);
        TIMECoordinate coord2 = new TIMECoordinate(2024, 6, 15, 12, 30, 45);

        Assert.IsTrue(coord1.Equals(coord2));
        Assert.AreEqual(coord1.GetHashCode(), coord2.GetHashCode());
    }

    [TestMethod]
    public void ShouldGetHashCodeDifferForDifferentCoordinates()
    {
        TIMECoordinate coord1 = new TIMECoordinate(2024, 6, 15, 12, 30, 45);
        TIMECoordinate coord2 = new TIMECoordinate(2024, 6, 15, 12, 30, 46);

        Assert.IsFalse(coord1.Equals(coord2));
        Assert.AreNotEqual(coord1.GetHashCode(), coord2.GetHashCode());
    }
    #endregion
}