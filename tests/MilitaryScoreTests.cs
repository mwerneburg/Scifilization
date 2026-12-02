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

		// ── The Military Advisor (Dec 2026) ─────────────────────────────────────

		private static (IUnit ours, IUnit theirs, Player them) TwoSides(Game g, byte id)
		{
			Player them = g.Players.First(p => g.PlayerNumber(p) != 0 && p != g.HumanPlayer);
			IUnit ours = g.CreateUnit(UnitType.Armor, 40, 25, id)!;
			IUnit theirs = g.CreateUnit(UnitType.Phalanx, 41, 25, g.PlayerNumber(them))!;
			return (ours, theirs, them);
		}

		// Every combat roll the human is in counts, attacking or defending, against the other side.
		[Fact]
		public void EveryFightIsOnTheBattleRecord()
		{
			var (g, p, id) = AGame();
			var (ours, theirs, them) = TwoSides(g, id);
			int foe = them.Civilization.Id;

			((BaseUnit)ours).TestAttackOutcome(theirs);           // through the real combat roll
			Assert.Equal(1, g.BattleRecord[foe].Sum());

			g.RecordBattle(ours, theirs, attackerWon: true);      // we attacked and won
			g.RecordBattle(theirs, ours, attackerWon: true);      // they attacked and won
			g.RecordBattle(theirs, ours, attackerWon: false);     // they attacked and lost
			int[] r = g.BattleRecord[foe];
			Assert.Equal(4, r.Sum());

			Player other = g.Players.First(x => g.PlayerNumber(x) != 0 && x != p && x != them);
			IUnit third = g.CreateUnit(UnitType.Phalanx, 42, 25, g.PlayerNumber(other))!;
			g.RecordBattle(third, theirs, attackerWon: true);     // not our fight
			Assert.False(g.BattleRecord.ContainsKey(other.Civilization.Id));
			Assert.Equal(4, g.BattleRecord[foe].Sum());

			var row = CivOne.Screens.Reports.MilitaryLosses.Rows().Single(x => x.Name == them.TribeNamePlural);
			Assert.Equal((r[0], r[1]), (row.Won, row.Lost));
		}

		[Fact]
		public void WinsAndLossesAreCountedFromOurSide()
		{
			var (g, p, id) = AGame();
			var (ours, theirs, them) = TwoSides(g, id);

			// Asymmetric on purpose: counted from the attacker's side instead, this reads 0-3.
			g.RecordBattle(theirs, ours, attackerWon: false);     // they attacked and lost: our win
			g.RecordBattle(theirs, ours, attackerWon: false);
			g.RecordBattle(ours, theirs, attackerWon: false);     // we attacked and lost

			Assert.Equal(new[] { 2, 1 }, g.BattleRecord[them.Civilization.Id]);
		}

		[Fact]
		public void TheBattleRecordIsSaved()
		{
			var (g, p, id) = AGame();
			var (ours, theirs, them) = TwoSides(g, id);
			g.RecordBattle(ours, theirs, attackerWon: true);
			g.RecordBattle(theirs, ours, attackerWon: true);

			string path = System.IO.Path.Combine(Settings.Instance.SavesDirectory, "battles.cos");
			g.SaveCos(path);
			Sim.ResetState();
			Assert.True(Game.LoadCos(path), "load failed");
			Assert.Equal(new[] { 1, 1 }, Game.Instance.BattleRecord[them.Civilization.Id]);
		}

		// On a 640x400 canvas twenty unit types get full rows, an icon tall, in two groups;
		// the DOS layout squeezed them into 9px rows with overlapping icons.
		[Fact]
		public void TheStatusPageGivesEachUnitAFullRowOnAModernCanvas()
		{
			Sim.EnsureRuntime();
			var (groups, rowH) = CivOne.Screens.Reports.MilitaryStatus.Layout(20, 300, 640, 400);
			Assert.True(rowH >= 18, $"row height {rowH}");
			Assert.True(groups * 300 <= 640, $"{groups} groups");
			Assert.True(30 + 20 + (20 + groups - 1) / groups * rowH <= 400, "rows run off the bottom");
		}

		// The Civipedia page quotes the code's own numbers.
		[Fact]
		public void TheCivipediaPageQuotesTheRealNumbers()
		{
			Sim.EnsureRuntime();
			var c = Reflect.GetConcepts().OfType<CivOne.Concepts.BaseConcept>().Single(x => x.Name == "Military Strength");
			string text = string.Join(" ", c.GetPageText(1).Concat(c.GetPageText(2)));

			Assert.Contains($"{Player.ShieldsPerMilitaryPoint} shields of arms", text);
			Assert.Contains($"Phalanx is {new Phalanx().Price * 10}", text);
			Assert.Contains($"Fusion Infantry {new FusionInf().Price * 10}", text);
			Assert.Contains($"Hover Tank {new HoverTank().Price * 10}", text);
			Assert.Contains($"Nuclear missile {new Nuclear().Price * 10}", text);
		}
	}
}
