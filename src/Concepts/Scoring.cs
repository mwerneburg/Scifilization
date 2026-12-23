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
	// What Player.Score adds up. ScoringTests holds the citizen and culture lines to the code.
	internal class Scoring : BaseConcept
	{
		private static readonly string[] _page1 =
		{
			"Your score is counted afresh each",
			"turn from what you hold:",
			"",
			"2 for every citizen.",
			"1 for each point of CULTURE your",
			"cities earn in a turn.",
			"3 for each advance, 5 for each",
			"FUTURE TECH.",
			"4 for each wonder.",
			"1 per 100 shields of arms. See",
			"MILITARY STRENGTH.",
			"1 per 10 tiles you were first to",
			"see, until the APOLLO PROGRAM.",
			"",
			"Great deeds add points that are",
			"never taken away.",
		};

		private static readonly string[] _page2 =
		{
			"Temples, Libraries, Universities",
			"and the like pay through CULTURE,",
			"so building up a city counts as",
			"well as founding one.",
			"",
			"Lose a city and its citizens,",
			"culture and wonders leave your",
			"score with it.",
			"",
			"F9 draws every rival's score, turn",
			"by turn. The leader in 2100 wins.",
		};

		public override string[] GetPageText(byte pageNumber) => pageNumber == 1 ? _page1 : _page2;

		public Scoring()
		{
			Name = "Scoring";
		}
	}
}
