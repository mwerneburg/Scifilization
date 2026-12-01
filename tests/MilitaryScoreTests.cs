// CivOne tests
//
// Military strength in the score (Dec 2026). Units never counted: a civilization under arms
// scored the same as one with none. Strength is the shields standing in armed units, so a
// Fusion Infantry outweighs a Phalanx three to one, and the score pays 1 point per 100 shields,
// the rate a wonder pays. The score report graphs it on a fourth page.

using System.Linq;
using System.Reflection;
using CivOne.Enums;
using CivOne.Events;
using CivOne.Screens.Reports;
using CivOne.Units;

namespace CivOne.Tests
{
	public class MilitaryScoreTests
	{
		private static (Game g, Player p, byte id) AGame()
		{
			Sim.NewGame(width: 80, height: 50);
			Game g = Game.Instance;
			Player p = g.HumanPlayer;
			byte id = g.PlayerNumber(p);
			foreach (IUnit u in g.GetUnits().Where(u => u.Owner == id).ToArray()) g.DisbandUnit(u);
			Sim.ClearTasks();
			return (g, p, id);
		}

		[Fact]
		public void AFusionInfantryOutweighsAPhalanxAndSettlersAreNotArms()
		{
			var (g, p, id) = AGame();
			Assert.Equal(0, g.MilitaryStrength(p));

			g.CreateUnit(UnitType.Settlers, 40, 25, id);
			Assert.Equal(0, g.MilitaryStrength(p));

			g.CreateUnit(UnitType.Phalanx, 40, 25, id);
			int phalanx = g.MilitaryStrength(p);
			g.CreateUnit(UnitType.FusionInf, 41, 25, id);
			int fusion = g.MilitaryStrength(p) - phalanx;

			Assert.Equal(20, phalanx);
			Assert.Equal(60, fusion);
		}

		[Fact]
		public void TheScoreCountsOnePointPerHundredShieldsOfArms()
		{
			var (g, p, id) = AGame();
			int before = p.Score;
			for (int i = 0; i < 10; i++) g.CreateUnit(UnitType.FusionInf, 40, 25, id);   // 600 shields

			Assert.Equal(before + 6, p.Score);
		}

		[Fact]
		public void TheMilitarySeriesIsRecordedAndSaved()
		{
			var (g, p, id) = AGame();
			g.CreateUnit(UnitType.FusionInf, 40, 25, id);
			g.RecordScoreSnapshot();
			g.RecordScoreSnapshot();
			Assert.Equal(g.ScoreHistory.Count, g.MilitaryHistory.Count);
			Assert.Equal(60, g.MilitaryHistory[^1][id + 1]);

			string path = System.IO.Path.Combine(Settings.Instance.SavesDirectory, "military.cos");
			g.SaveCos(path);
			Sim.ResetState();   // LoadCos builds a fresh Game; one must not already exist
			Assert.True(Game.LoadCos(path), "load failed");
			Assert.Equal(2, Game.Instance.MilitaryHistory.Count);
			Assert.Equal(60, Game.Instance.MilitaryHistory[^1][id + 1]);
		}

		// TAB pages Score -> Culture -> Output -> Military -> Score.
		[Fact]
		public void TheScoreReportHasAMilitaryPage()
		{
			AGame();
			var screen = new CivilizationScore();
			PropertyInfo title = typeof(CivilizationScore).GetProperty("PageTitle", BindingFlags.NonPublic | BindingFlags.Instance)!;
			for (int i = 0; i < 3; i++) screen.KeyDown(new KeyboardEventArgs(Key.Tab));
			Assert.Equal("MILITARY STRENGTH", title.GetValue(screen));
			screen.KeyDown(new KeyboardEventArgs(Key.Tab));
			Assert.Equal("CIVILIZATION SCORE", title.GetValue(screen));
		}
	}
}
