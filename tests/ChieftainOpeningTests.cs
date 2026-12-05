// CivOne tests
//
// Two things that held the AI back in game d0eb0753 (turn 415, Dec 2026):
//
// Chieftain's Militia rule (four to a city, the spares scouting the fog) is an opening, and
// it ran all game: Militia were 17% of late AI build choices, 652 were built and scrapped,
// and the scouts billed their Democratic home cities war weariness. It now lasts while
// Militia is the best defender the civ can raise; past it, a scout in the field stands down.
//
// The load-time tile re-pick for AI cities put every specialist back on a tile, so each
// load cost the AI its entertainers and its cities rioted for a turn.

using System.IO;
using System.Linq;
using CivOne.Advances;
using CivOne.Enums;
using CivOne.Tiles;
using CivOne.Units;

namespace CivOne.Tests
{
	public class ChieftainOpeningTests
	{
		// An AI civ on Chieftain with one city on open grassland and one Militia at home.
		private static (Game g, Player ai, City city) AnAiTown(bool bronze)
		{
			Sim.NewGame(width: 80, height: 50, difficulty: 0);
			Game g = Game.Instance;
			Player ai = g.Players.First(p => p is not null && g.PlayerNumber(p) != 0 && p != g.HumanPlayer);
			foreach (IAdvance a in ai.Advances) ai.DeleteAdvance(a);
			if (bronze) ai.AddAdvance(new BronzeWorking());
			for (int y = 20; y <= 30; y++)
			for (int x = 30; x <= 50; x++)
				Map.Instance.ChangeTileType(x, y, Terrain.Grassland1);
			Map.Instance.RecalculateContinentsIfDirty();
			ai.Explore(40, 25, range: 8);
			City city = g.AddCity(ai, 0, 40, 25)!;
			g.CreateUnit(UnitType.Militia, 40, 25, g.PlayerNumber(ai), false);
			Sim.ClearTasks();
			return (g, ai, city);
		}

		// The plan's tail is a random pick, so plan many times.
		private static IProduction[] Plans(Player ai, City city) =>
			Enumerable.Range(0, 25).SelectMany(_ => AI.Instance(ai).ProductionPlan(city)).ToArray();

		[Fact]
		public void TheOpeningStillRaisesAMilitiaScreen()
		{
			var (_, ai, city) = AnAiTown(bronze: false);
			Assert.Contains(Plans(ai, city), p => p is Militia);
		}

		[Fact]
		public void PastTheOpeningNoMilitiaAreAskedFor()
		{
			var (_, ai, city) = AnAiTown(bronze: true);
			Assert.DoesNotContain(Plans(ai, city), p => p is Militia);
		}

		// A scout four tiles out, its town still held by another.
		private static (Game g, IUnit scout) AScoutOut(bool bronze)
		{
			var (g, ai, city) = AnAiTown(bronze);
			IUnit scout = g.CreateUnit(UnitType.Militia, 44, 25, g.PlayerNumber(ai), false)!;
			scout.SetHome(city);
			Sim.ClearTasks();
			AI.Instance(ai).Move(scout);
			return (g, scout);
		}

		[Fact]
		public void PastTheOpeningAScoutInTheFieldStandsDown()
		{
			var (g, scout) = AScoutOut(bronze: true);
			Assert.DoesNotContain(scout, g.GetUnits());
		}

		[Fact]
		public void InTheOpeningTheScoutCarriesOn()
		{
			var (g, scout) = AScoutOut(bronze: false);
			Assert.Contains(scout, g.GetUnits());
		}

		// An AI city with two entertainers and an artist keeps all three through a save and load.
		[Fact]
		public void AnAiCityKeepsItsSpecialistsThroughALoad()
		{
			var (g, ai, city) = AnAiTown(bronze: true);
			city.Size = 6;
			city.ResetResourceTiles();
			for (int i = 0; i < 3; i++)
				city.SetResourceTile(city.ResourceTiles.Last(t => !(t.X == city.X && t.Y == city.Y)));   // worked -> specialist
			city.ChangeSpecialist(2);   // one becomes an artist: the types must come back too, not just the count
			Citizen[] before = city.Citizens.Where(c => (int)c >= 6).OrderBy(c => c).ToArray();
			Assert.Equal(3, before.Length);
			string path = Path.Combine(Settings.Instance.SavesDirectory, "chieftainopening.cos");

			g.SaveCos(path);
			Sim.ResetState();
			Assert.True(Game.LoadCos(path), "the save just written did not load");
			File.Delete(path);

			City back = Game.Instance.GetCities().Single(c => c.X == 40 && c.Y == 25);
			Assert.Equal(before, back.Citizens.Where(c => (int)c >= 6).OrderBy(c => c).ToArray());
		}
	}
}
