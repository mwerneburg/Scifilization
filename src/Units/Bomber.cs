// CivOne
//
// To the extent possible under law, the person who associated CC0 with
// CivOne has waived all copyright and related or neighboring rights
// to CivOne.
//
// You should have received a copy of the CC0 legalcode along with this
// work. If not, see <http://creativecommons.org/publicdomain/zero/1.0/>.

using CivOne.Advances;
using CivOne.Enums;

namespace CivOne.Units
{
	internal class Bomber : BaseUnitAir
	{
		private static readonly string[] _page1 =
		{
			"The BOMBER strikes ground and sea",
			"targets with heavy ordnance, far",
			"beyond your borders.",
			"",
			"Sent against a city, it flies a",
			"year of raids: it fights the",
			"defenders one by one, and each it",
			"beats takes a building and a",
			"citizen with it. WONDERS survive.",
			"It stops when it is shot down or",
			"the city is empty. A survivor",
			"lands on the CARRIER it flew from,",
			"or else at its HOME CITY (change",
			"it with H in any city).",
			"",
			"It carries fuel for TWO turns",
			"before it must land.",
		};

		private static readonly string[] _page2 =
		{
			"Requires ADVANCED FLIGHT.",
			"Needs OIL: +50% shields without.",
			"",
			"Bombers cannot take a city; they",
			"only empty it. Send ARMOR or",
			"infantry behind them.",
			"",
			"A SAM BATTERY triples the city's",
			"defence against it. Only aircraft",
			"can attack a bomber in the open.",
			"",
			"Striking a unit in the open, it",
			"stays where it is. Caught far from",
			"any city or CARRIER at the end of",
			"its second turn, it is lost with",
			"its crew.",
		};

		public override string[] GetPageText(byte pageNumber) => pageNumber == 1 ? _page1 : _page2;

		// A heavy bomber attacks over the wall, not through it.
		public override bool IgnoresCityWalls => true;

		public Bomber() : base(12, 12, 1, 8)
		{
			Type = UnitType.Bomber;
			Name = "Bomber";
			RequiredTech = new AdvancedFlight();
			ObsoleteTech = null;
			SetIcon('A', 1, 2);

			TotalFuel *= 2;
			FuelLeft = TotalFuel;
		}
	}
}