// CivOne tests
//
// The score stopped counting population in Dec 2026, and the score graph of a game already in
// progress showed every civ collapsing on one turn. An old save's history is redrawn by the new
// rule when it is loaded, once.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CivOne.Buildings;

namespace CivOne.Tests
{
	public class ScoreRecountTests
	{
		private const int Turns = 10;

		private static List<int[]> Series(Game g, string field) =>
			(List<int[]>)typeof(Game).GetField(field, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(g)!;

		// Ten recorded turns of the human's: 2 citizens more each turn, 7 culture a turn, 300
		// shields of arms, and a score by the old rule of a thousand and more.
		private static (Game g, int col) AnOldGame()
		{
			Sim.NewGame(width: 80, height: 50);
			Game g = Game.Instance;
			Player p = g.HumanPlayer;
			City c = g.AddCity(p, 0, 40, 25)!;
			c.Size = 20;
			c.AddBuilding(new University());
			p.AwardMilestone(100);
			int col = g.PlayerNumber(p) + 1;
			string[] fields = { "_scoreHistory", "_cultureHistory", "_populaceHistory", "_outputHistory", "_militaryHistory" };
			foreach (string f in fields) Series(g, f).Clear();
			for (int t = 0; t < Turns; t++)
			{
				g.RecordScoreSnapshot();
				Series(g, "_scoreHistory")[t][col]    = 1000 + t * 100;
				Series(g, "_populaceHistory")[t][col] = 2 + t * 2;
				Series(g, "_cultureHistory")[t][col]  = 50 + t * 7;
				Series(g, "_militaryHistory")[t][col] = 300;
			}
			return (g, col);
		}

		private static int[] Scores(int col) => Game.Instance.ScoreHistory.Select(r => r[col]).ToArray();

		private static void Reload(bool asOldSave)
		{
			string path = Path.Combine(Path.GetTempPath(), $"civone-recount-{Guid.NewGuid():N}.cos");
			try
			{
				Game.Instance.SaveCos(path);
				string[] lines = File.ReadAllLines(path);
				Assert.Single(lines, l => l.Contains("ScoresCountCitizens: true"));
				if (asOldSave) File.WriteAllLines(path, lines.Where(l => !l.Contains("ScoresCountCitizens")));
				Sim.ResetState();
				Assert.True(Game.LoadCos(path), "LoadCos should succeed");
			}
			finally { File.Delete(path); }
		}

		[Fact]
		public void AnOldSavesScoresAreRedrawnByTheNewRuleOnce()
		{
			(Game g, int col) = AnOldGame();
			Reload(asOldSave: true);

			Player p = Game.Instance.HumanPlayer;
			int rest = p.Score - 40 - p.CultureRate - Game.Instance.MilitaryStrength(p) / Player.ShieldsPerMilitaryPoint;
			int[] expected = Enumerable.Range(0, Turns)
				.Select(t => (2 + t * 2) * 2 + 3 + (t == 0 ? 0 : 7) + rest * (t + 1) / Turns).ToArray();
			Assert.Equal(expected, Scores(col));

			Reload(asOldSave: false);
			Assert.Equal(expected, Scores(col));
		}

		[Fact]
		public void TheRestNeverExceedsWhatTheOldScoreLeavesRoomFor()
		{
			(Game g, int col) = AnOldGame();
			g.HumanPlayer.AwardMilestone(500);
			Series(g, "_scoreHistory")[8][col] = 40;   // 18 citizens and 3 of arms leave 1
			Reload(asOldSave: true);

			Assert.Equal(36 + 3 + 7 + 1, Scores(col)[8]);
		}

		[Fact]
		public void ASaveWithNoRecordOfCitizensKeepsItsScores()
		{
			(Game g, int col) = AnOldGame();
			Series(g, "_populaceHistory").RemoveAt(0);
			int[] before = Scores(col);
			Reload(asOldSave: true);

			Assert.Equal(before, Scores(col));
		}
	}
}
