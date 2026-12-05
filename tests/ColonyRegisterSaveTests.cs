// CivOne tests
//
// The AI's colony register (the overseas sites its ships have surveyed) is saved with the
// player. It was not, so every load forgot every charted site: on game d0eb0753's turn-421
// save no AI civ knew one, and the colonist call-up (AI.WantsColonist) never fired (Dec 2026).

using System.IO;
using System.Linq;
using System.Reflection;
using CivOne.Tiles;

namespace CivOne.Tests
{
	public class ColonyRegisterSaveTests
	{
		[Fact]
		public void ChartedSitesSurviveASaveAndLoad()
		{
			Sim.NewGame(width: 80, height: 50);
			Game g = Game.Instance;
			Player ai = g.Players.First(p => p is not null && g.PlayerNumber(p) != 0 && p != g.HumanPlayer);
			ITile site = Map.Instance.AllTiles().First(t => !t.IsOcean && t.Y > 5 && t.Y < Map.HEIGHT - 5
				&& !g.GetCities().Any(c => Common.DistanceToTile(c.X, c.Y, t.X, t.Y) < 6));
			typeof(AI).GetMethod("RecordColonySite", BindingFlags.NonPublic | BindingFlags.Instance)!
				.Invoke(AI.Instance(ai), new object[] { site, 77 });
			Assert.Equal(1, AI.Instance(ai).KnownColonySites());
			byte slot = g.PlayerNumber(ai);
			string path = Path.Combine(Settings.Instance.SavesDirectory, "colonyregister.cos");

			g.SaveCos(path);
			Sim.ResetState();
			Assert.True(Game.LoadCos(path), "the save just written did not load");
			File.Delete(path);

			AI back = AI.Instance(Game.Instance.GetPlayer(slot));
			Assert.Equal(1, back.KnownColonySites());
			Assert.Equal(new[] { site.X, site.Y, 77 }, back.ColonySiteEntries().Single().Take(3));
		}
	}
}
