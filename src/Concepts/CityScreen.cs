// CivOne
//
// To the extent possible under law, the person who associated CC0 with
// CivOne has waived all copyright and related or neighboring rights
// to CivOne.
//
// You should have received a copy of the CC0 legalcode along with this
// work. If not, see <http://creativecommons.org/publicdomain/zero/1.0/>.

namespace CivOne.Concepts
{
	// Drawn by CityManager.DrawResources and the OUTPUT panel beside it.
	internal class CityScreen : BaseConcept
	{
		private static readonly string[] _page1 =
		{
			"The three bars under RESOURCES:",
			"",
			"FOOD: the number is the surplus each",
			"turn, the bar the food stored. When",
			"it overflows the city grows. With a",
			"deficit the store drains, and once",
			"empty the city loses a citizen.",
			"",
			"PROD: the number is the shields left",
			"each turn after upkeep, the bar the",
			"shields stored toward the current",
			"item. When it fills, the item is",
			"finished.",
			"",
			"TRADE: the number is the trade each",
			"turn after corruption, the bar its split:",
			"amber TAX, green SCIENCE, blue LUXURY.",
		};

		private static readonly string[] _page2 =
		{
			"OUTPUT shows where the trade goes:",
			"TAX, SCIENCE and LUXURY, at the rates",
			"you set for the whole empire.",
			"",
			"CORRUPTION is trade lost on the way.",
			"UPKEEP is shields spent each turn on",
			"the units this city supports.",
			"TREASURY is the gold the city makes",
			"or costs you each turn.",
			"",
			"GROWTH counts the turns until the",
			"food store fills. A city at its size",
			"cap (see CITY ICONS) empties a full",
			"store and does not grow.",
		};

		public override string[] GetPageText(byte pageNumber) => pageNumber == 1 ? _page1 : _page2;

		public CityScreen()
		{
			Name = "City Screen";
		}
	}
}
