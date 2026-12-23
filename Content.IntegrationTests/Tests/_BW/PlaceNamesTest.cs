// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Trauma.Common.Localizations;

namespace Content.IntegrationTests.Tests._BW;

[TestFixture]
public sealed class PlaceNamesTest
{
    /// <summary>
    ///     Mappers spell the same place in many ways, all of them have to find the same line of the locale.
    /// </summary>
    [TestCase("CMO's Office", ExpectedResult = "cmo-office")]
    [TestCase("cmo office Fax", ExpectedResult = "cmo-office")]
    [TestCase("  Donk Co. Shipping ", ExpectedResult = "donk-co-shipping")]
    [TestCase("Bay 02", ExpectedResult = "bay-02")]
    [TestCase("ERR*?*%!", ExpectedResult = "err")]
    [TestCase("Медотсек", ExpectedResult = "")]
    public string KeyTest(string name)
    {
        return PlaceNames.GetKey(name);
    }
}
