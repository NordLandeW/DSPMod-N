using Microsoft.VisualStudio.TestTools.UnitTesting;
using TestAssert = Microsoft.VisualStudio.TestTools.UnitTesting.Assert;
using System;
using tanu.CruiseAssist;
using static tanu.CruiseAssist.CruiseAssistMainUIViewMode;

namespace Tanukinomori
{
	[TestClass]
	public class EnumUtilsUnitTest
	{
		[TestMethod]
		public void TryParse001()
		{
			EnumUtils.TryParse<CruiseAssistMainUIViewMode>(null, out var viewMode);
			TestAssert.AreEqual(FULL, viewMode);
		}

		[TestMethod]
		public void TryParse002()
		{
			EnumUtils.TryParse<CruiseAssistMainUIViewMode>("", out var viewMode);
			TestAssert.AreEqual(FULL, viewMode);
		}

		[TestMethod]
		public void TryParse003()
		{
			EnumUtils.TryParse<CruiseAssistMainUIViewMode>("FULL", out var viewMode);
			TestAssert.AreEqual(FULL, viewMode);
		}

		[TestMethod]
		public void TryParse004()
		{
			EnumUtils.TryParse<CruiseAssistMainUIViewMode>("MINI", out var viewMode);
			TestAssert.AreEqual(MINI, viewMode);
		}

		[TestMethod]
		public void TryParse005()
		{
			EnumUtils.TryParse<CruiseAssistMainUIViewMode>("AAAA", out var viewMode);
			TestAssert.AreEqual(FULL, viewMode);
		}
	}
}
