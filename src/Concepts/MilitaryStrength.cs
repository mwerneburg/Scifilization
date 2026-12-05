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
	// The Civilization Score's military page and the score term behind it (Game.MilitaryStrength,
	// Player.ShieldsPerMilitaryPoint). MilitaryScoreTests pins the numbers quoted here to the
	// code, so a change to the rate or a unit's cost cannot leave this page behind.
	internal class MilitaryStrength : BaseConcept
	{
		private static readonly string[] _page1 =
		{
			"MILITARY STRENGTH is the fourth",
			"page of the CIVILIZATION SCORE",
			"(press TAB to reach it).",
			"",
			"It counts the shields standing in",
			"your ARMED units: what each would",
			"cost to build. A Phalanx is 20,",
			"a Fusion Infantry 60, a Hover",
			"Tank 90, a Nuclear missile 160.",
			"",
			"Settlers, Caravans, Diplomats and",
			"unarmed transports are not arms",
			"and count nothing.",
		};

		private static readonly string[] _page2 =
		{
			"The score pays 1 point for every",
			"100 shields of arms: the rate a",
			"wonder pays, so an army buys score",
			"no faster than a monument does.",
			"",
			"An upgraded unit counts at its new",
			"cost, and a unit lost takes its",
			"share of the score with it.",
			"",
			"The MILITARY ADVISOR keeps your",
			"battle record against every",
			"opponent.",
		};

		public override string[] GetPageText(byte pageNumber) => pageNumber == 1 ? _page1 : _page2;

		public MilitaryStrength()
		{
			Name = "Military Strength";
		}
	}
}
