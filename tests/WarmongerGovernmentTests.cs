// CivOne tests
//
// War-minded AI leaders give up the elected governments as the difficulty rises (the user, Dec
// 2026): every government at Chieftain and Warlord, no Democracy from Prince, no Republic either
// from Emperor. Their Senate keeps an AI from even considering a war, and the aggressive civs
// spent the middle game of af30f4a9 in one. See Player.Forswears.

using System.Linq;
using CivOne.Governments;
using Adv = CivOne.Advances;

namespace CivOne.Tests
{
	public class WarmongerGovernmentTests : System.IDisposable
	{
		private readonly bool _auto;
		public WarmongerGovernmentTests() { Sim.EnsureRuntime(); _auto = Settings.Instance.Autopilot; }
		public void Dispose() => Settings.Instance.Autopilot = _auto;

		private static Player AI(Game g, bool warlike) => g.Players.First(p => p is not null && g.PlayerNumber(p) != 0
			&& p != g.HumanPlayer && CivOne.AI.IsWarMinded(p.Civilization.Leader) == warlike);

		private static Player Learned(Player p)
		{
			p.AddAdvance(new Adv.Monarchy(), false);
			p.AddAdvance(new Adv.TheRepublic(), false);
			p.AddAdvance(new Adv.Democracy(), false);
			return p;
		}

		private static string Offered(Player p) =>
			string.Join(",", p.AvailableGovernments.Where(g => g is Republic or Democracy).Select(g => g.GetType().Name));

		private static Game AGame(int difficulty)
		{
			Sim.NewGame(width: 80, height: 50, difficulty: difficulty);
			Settings.Instance.Autopilot = false;
			Sim.ClearTasks();
			return Game.Instance;
		}

		[Theory]
		[InlineData(0, "Republic,Democracy")]   // Chieftain
		[InlineData(1, "Republic,Democracy")]   // Warlord
		[InlineData(2, "Republic")]             // Prince
		[InlineData(3, "Republic")]             // King
		[InlineData(4, "")]                     // Emperor
		[InlineData(5, "")]                     // Deity
		public void AWarmongerLosesTheElectedGovernmentsByDifficulty(int difficulty, string offered)
		{
			Game g = AGame(difficulty);
			Assert.Equal(offered, Offered(Learned(AI(g, warlike: true))));
		}

		[Fact]
		public void APeacefulLeaderKeepsThemAtDeity()
		{
			Game g = AGame(5);
			Assert.Equal("Republic,Democracy", Offered(Learned(AI(g, warlike: false))));
		}

		[Fact]
		public void TheHumanKeepsThemAtDeityEvenAsAWarmonger()
		{
			Game g = AGame(5);
			Player w = Learned(AI(g, warlike: true));
			Assert.Equal("", Offered(w));   // fixture: barred as an AI
			g.HumanPlayer = w;
			Assert.Equal("Republic,Democracy", Offered(w));
		}

		// A warmonger already elected (a save from before the rule) revolts out.
		[Fact]
		public void AnElectedWarmongerWantsOut()
		{
			Game g = AGame(4);
			Player w = Learned(AI(g, warlike: true));
			w.Government = new Democracy();
			Assert.NotNull(CivOne.AI.Instance(w)!.BestGovernmentName());
		}
	}
}
