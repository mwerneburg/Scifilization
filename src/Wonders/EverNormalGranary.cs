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

namespace CivOne.Wonders
{
	// Famine relief, not food pooling: a city whose store runs dry draws the shortfall from the
	// owner's fullest stores (City.DrawFromTheGranary), so it does not starve. It never pays for
	// growth and never feeds Settlers, so the food-or-shields choice on every tile still stands
	// (the user, Dec 2026, after Opis starved away). Passive, so an AI holder needs no new rule.
	internal class EverNormalGranary : BaseWonder
	{
		private static readonly string[] _page1 =
		{
			"The EVER-NORMAL GRANARY keeps a",
			"reserve of grain for the whole",
			"empire.",
			"",
			"When a city's food store runs",
			"dry, the shortfall is drawn from",
			"the fullest stores in your other",
			"cities, and nobody starves.",
			"",
			"It feeds PEOPLE, not SETTLERS: a",
			"city starving because of the",
			"Settlers it supports still",
			"starves.",
		};

		private static readonly string[] _page2 =
		{
			"Requires CURRENCY.",
			"",
			"Han China's changping cang, the",
			"\"ever-normal granaries\", bought",
			"grain when harvests were good and",
			"prices low, and sold it when they",
			"failed. It moves food, it does",
			"not make it: the reserve is your",
			"own cities' stores.",
		};

		public override string[] GetPageText(byte pageNumber) => pageNumber == 1 ? _page1 : _page2;

		public EverNormalGranary() : base(30)
		{
			Name = "Ever-Normal Granary";
			RequiredTech = new Currency();
			ObsoleteTech = null;
			SetSmallIcon(1, 5);
			Type = Wonder.EverNormalGranary;
		}
	}
}
