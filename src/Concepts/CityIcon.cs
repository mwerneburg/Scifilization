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
	// Drawn by Icons.City; the numeral colours are Icons.CityNumeralColour.
	internal class CityIcon : BaseConcept
	{
		private static readonly string[] _page1 =
		{
			"The three battlements on a city's",
			"icon each tell you something:",
			"",
			"LEFT, white: it holds a WONDER.",
			"CENTRE, gold: it is the CAPITAL.",
			"RIGHT, red: growth is CAPPED. Size 7",
			"needs an AQUEDUCT, size 12 a SEWER",
			"SYSTEM. Shown on your cities only.",
			"",
			"The colour of the size number:",
			"",
			"RED: rioting.",
			"CYAN: starving (your cities only).",
			"YELLOW: cursed by a certain play",
			"(your cities only).",
			"CREAM: We Love the King Day.",
			"AMBER: none of these.",
		};

		private static readonly string[] _page2 =
		{
			"A pale frame round the icon means",
			"units are inside. CITY WALLS draw a",
			"wall round its edge.",
			"",
			"The band along the bottom carries the",
			"owner's two colours.",
			"",
			"Black dots on a foreign city's band",
			"are your TRADE ROUTES with it: one",
			"for each of your cities that trades",
			"there, up to eight.",
			"",
			"The Olvir build domes, so their",
			"cities have no battlements to read.",
		};

		public override string[] GetPageText(byte pageNumber) => pageNumber == 1 ? _page1 : _page2;

		public CityIcon()
		{
			Name = "City Icons";
		}
	}
}
