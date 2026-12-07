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
using System.Collections.Generic;

namespace OWLSharp.Extensions.Test.TIME;

[TestClass]
public class TIMEReferenceSystemRegistryTest
{
    #region Tests
    [TestMethod]
    public void ShouldAccessInstance()
    {
        Assert.IsNotNull(TIMEReferenceSystemRegistry.Instance);
    }

    [TestMethod]
    public void ShouldOperateOnRegistry()
    {
        //Test initial configuration (built-in TRS)
        Assert.IsGreaterThanOrEqualTo(4, TIMEReferenceSystemRegistry.TRSCount);
        Assert.IsTrue(TIMEReferenceSystemRegistry.ContainsTRS(TIMECalendarReferenceSystem.Gregorian));
        Assert.IsTrue(TIMEReferenceSystemRegistry.ContainsTRS(TIMECalendarReferenceSystem.Julian));
        Assert.IsTrue(TIMEReferenceSystemRegistry.ContainsTRS(TIMEPositionReferenceSystem.Unix));
        Assert.IsTrue(TIMEReferenceSystemRegistry.ContainsTRS(TIMEPositionReferenceSystem.Geologic));

        //Test different forms of iteration
        IEnumerator<TIMEReferenceSystem> trsEnumerator = TIMEReferenceSystemRegistry.TRSEnumerator;
        while (trsEnumerator.MoveNext())
            Assert.IsNotNull(trsEnumerator.Current);
        foreach (TIMEReferenceSystem trs in TIMEReferenceSystemRegistry.Instance)
            Assert.IsNotNull(trs);

        //Test addition of TRS
        TIMEPositionReferenceSystem millenniumTRS = new TIMEPositionReferenceSystem(
            new RDFResource("ex:MillenniumTRS"), new TIMECoordinate(2000, 1, 1, 0, 0, 0, new TIMECoordinateMetadata(TIMECalendarReferenceSystem.Gregorian, RDFVocabulary.TIME.UNIT_SECOND)), TIMEUnit.Day);
        Assert.IsFalse(TIMEReferenceSystemRegistry.ContainsTRS(millenniumTRS));
        TIMEReferenceSystemRegistry.AddTRS(millenniumTRS);
        TIMEReferenceSystemRegistry.AddTRS(millenniumTRS); //Duplicates are avoided
        Assert.IsGreaterThanOrEqualTo(5, TIMEReferenceSystemRegistry.TRSCount);
        Assert.IsTrue(TIMEReferenceSystemRegistry.ContainsTRS(millenniumTRS));
    }

    [TestMethod]
    public void ShouldGetRegisteredTRS()
    {
        TIMEReferenceSystem gregorian = TIMEReferenceSystemRegistry.GetTRS(TIMECalendarReferenceSystem.Gregorian);
        Assert.IsNotNull(gregorian);
        Assert.IsTrue(gregorian.Equals(TIMECalendarReferenceSystem.Gregorian));

        TIMEReferenceSystem julian = TIMEReferenceSystemRegistry.GetTRS(TIMECalendarReferenceSystem.Julian);
        Assert.IsNotNull(julian);
        Assert.IsTrue(julian.Equals(TIMECalendarReferenceSystem.Julian));
    }

    [TestMethod]
    public void ShouldGetGregorianTRSByTheIRIOfOWLTIME()
    {
        TIMEReferenceSystem gregorian = TIMEReferenceSystemRegistry.GetTRS(new RDFResource("http://www.opengis.net/def/uom/ISO-8601/0/Gregorian"));
        Assert.IsNotNull(gregorian);
        Assert.IsTrue(gregorian.Equals(TIMECalendarReferenceSystem.Gregorian));
    }

    [TestMethod]
    public void ShouldReturnNullForUnregisteredTRS()
    {
        TIMEReferenceSystem unknown = TIMEReferenceSystemRegistry.GetTRS(new RDFResource("ex:unknownTRS"));
        Assert.IsNull(unknown);
    }

    [TestMethod]
    public void ShouldReturnNullForNullTRS()
    {
        TIMEReferenceSystem result = TIMEReferenceSystemRegistry.GetTRS(null);
        Assert.IsNull(result);
    }
    #endregion
}