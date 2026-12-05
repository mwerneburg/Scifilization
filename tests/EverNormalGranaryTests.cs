// CivOne tests
//
// The Ever-Normal Granary: famine relief, not food pooling. A city whose store runs dry is fed
// from the owner's fullest stores, but never for its Settlers' upkeep (the user, Dec 2026,
// after Opis starved away and food camps / pooling were weighed against the balance).

using System.IO;
using System.Linq;
using CivOne.Enums;
using CivOne.Wonders;

namespace CivOne.Tests
{
	public class EverNormalGranaryTests
	{
		[Fact]
		public void TheArtIsShipped() =>
			Assert.True(File.Exists(Path.Combine(Sim.RepoRoot(), Common.RepoArtDir, "improvement_art", "ever-normal_granary.png")),
				"improvement_art/ever-normal_granary.png is missing");

		// A size-6 city on tundra eats more than it grows; two well-stocked cities elsewhere.
		private static (City hungry, City full, City fuller) AnEmpire(bool granary)
		{
			Sim.NewGame(width: 80, height: 50);
			Game g = Game.Instance;
			Player p = g.HumanPlayer;
			p.Explore(40, 25, range: 30);
			for (int y = 20; y <= 30; y++)
			for (int x = 10; x <= 70; x++)
				Map.Instance.ChangeTileType(x, y, x >= 36 && x <= 44 ? Terrain.Tundra : Terrain.Grassland1);
			Map.Instance.RecalculateContinentsIfDirty();
			City hungry = g.AddCity(p, 0, 40, 25)!;
			City full = g.AddCity(p, 1, 20, 25)!;
			City fuller = g.AddCity(p, 2, 60, 25)!;
			if (granary) fuller.AddWonder(new EverNormalGranary());
			hungry.Size = 6;
			hungry.InvalidateCache();
			hungry.Food = 0;
			full.Food = 20;
			fuller.Food = 30;
			Sim.ClearTasks();
			return (hungry, full, fuller);
		}

		private static int SettlerUpkeep(City c) =>
			c.Units.Count(u => u is CivOne.Units.Settlers) * c.Player.Government.SettlerFoodCost;

		[Fact]
		public void WithoutItAnEmptyStoreStarvesACitizen()
		{
			var (hungry, full, fuller) = AnEmpire(granary: false);
			Assert.True(hungry.FoodIncome < 0, $"fixture: income {hungry.FoodIncome}");

			hungry.NewTurn();

			Assert.Equal(5, hungry.Size);
			Assert.Equal(20, full.Food);
			Assert.Equal(30, fuller.Food);
		}

		[Fact]
		public void TheFullestStorePaysAndNobodyStarves()
		{
			var (hungry, full, fuller) = AnEmpire(granary: true);
			int deficit = -hungry.FoodIncome;
			Assert.True(deficit > 0 && deficit <= 20, $"fixture: deficit {deficit}");

			hungry.NewTurn();

			Assert.Equal(6, hungry.Size);
			Assert.Equal(0, hungry.Food);
			Assert.Equal(30 - deficit, fuller.Food);   // the fullest store, not the nearest
			Assert.Equal(20, full.Food);
		}

		// Its own store would have fed its people; the Settlers emptied it. That famine stands.
		[Fact]
		public void SettlersStillStarveTheirCity()
		{
			var (hungry, full, fuller) = AnEmpire(granary: true);
			int peopleDeficit = -hungry.FoodIncome;
			Game.Instance.CreateUnit(UnitType.Settlers, 40, 25, hungry.Owner)!.SetHome(hungry);
			Game.Instance.CreateUnit(UnitType.Settlers, 40, 25, hungry.Owner)!.SetHome(hungry);
			Sim.ClearTasks();
			Assert.True(SettlerUpkeep(hungry) > 0, "fixture: the settlers cost food");
			hungry.Food = peopleDeficit;   // exactly enough for the people

			hungry.NewTurn();

			Assert.Equal(5, hungry.Size);
			Assert.Equal(30, fuller.Food);
			Assert.Equal(20, full.Food);
		}

		// The store runs short of the people's own needs AND there are Settlers: the reserve
		// makes up the people's part only, so the city still starves, and the donor paid only
		// what the people were owed.
		[Fact]
		public void TheReservePaysThePeoplesShareOnly()
		{
			var (hungry, full, fuller) = AnEmpire(granary: true);
			int peopleDeficit = -hungry.FoodIncome;
			Game.Instance.CreateUnit(UnitType.Settlers, 40, 25, hungry.Owner)!.SetHome(hungry);
			Sim.ClearTasks();
			Assert.True(SettlerUpkeep(hungry) > 0, "fixture: the settler costs food");

			hungry.NewTurn();

			Assert.Equal(5, hungry.Size);
			Assert.Equal(30 - peopleDeficit, fuller.Food);
		}
	}
}
