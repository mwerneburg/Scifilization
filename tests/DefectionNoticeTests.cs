// CivOne tests
//
// A city in disorder can defect to a contented neighbour (Civ 1's riot disaster). The player
// was shown "SMOLENSK HAS FALLEN" and the city screen, and the reason, queued at the back,
// came after: a defection read as a capture with no cause (the user, Dec 2026, turn 430).

using System.Linq;
using System.Reflection;
using CivOne.Enums;

namespace CivOne.Tests
{
	public class DefectionNoticeTests
	{
		[Fact]
		public void TheReasonComesBeforeTheCity()
		{
			Sim.NewGame(width: 80, height: 50);
			for (int y = 15; y <= 35; y++)
			for (int x = 20; x <= 60; x++)
				Map.Instance.ChangeTileType(x, y, Terrain.Grassland1);
			for (int y = 22; y <= 28; y++)
			for (int x = 39; x <= 45; x++)
			{
				Map.Instance.ChangeTileType(x, y, Terrain.River);   // trade, for luxuries
				Map.Instance[x, y].Irrigation = true;
			}
			Map.Instance.RecalculateContinentsIfDirty();
			Game g = Game.Instance;
			Player human = g.HumanPlayer;
			Player ai = g.Players.First(p => p is not null && g.PlayerNumber(p) != 0 && p != human);
			for (int i = 0; i < 4; i++) g.AddCity(ai, (byte)(i + 1), 22 + i * 4, 33);   // a defection needs 4+ cities
			human.Explore(40, 25, 8);
			ai.Explore(36, 25, 8);
			City theirs = g.AddCity(ai, 0, 36, 25)!;
			theirs.RemoveBuilding(new CivOne.Buildings.Palace());
			theirs.Size = 10;
			theirs.ResetResourceTiles();
			City ours = g.AddCity(human, 0, 40, 25)!;
			ours.Size = 4;
			ours.AddBuilding(new CivOne.Buildings.Temple());
			ours.AddBuilding(new CivOne.Buildings.MarketPlace());
			ours.ResetResourceTiles();
			human.Government = new CivOne.Governments.Republic();
			human.TaxesRate = 0;
			human.LuxuriesRate = 10;
			ours.InvalidateCache();
			Assert.True(theirs.UnhappyCitizens > theirs.HappyCitizens && ours.HappyCitizens > 0,
				$"fixture: theirs {theirs.HappyCitizens}/{theirs.UnhappyCitizens}, ours {ours.HappyCitizens}/{ours.UnhappyCitizens}");
			Sim.ClearTasks();
			Common.Random = new CivOne.Random(5);   // the first draw is a riot (7-9)

			theirs.Disaster();

			var tasks = ((System.Collections.IList)typeof(GameTask)
				.GetField("_tasks", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!)
				.Cast<object>().Select(t => t.GetType().Name).ToArray();
			Assert.Equal(new[] { "Message", "Show" }, tasks);
		}
	}
}
