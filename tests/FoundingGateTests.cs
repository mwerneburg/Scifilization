// CivOne tests
//
// Past its city target an AI civ founds only while its cities are big enough on average
// (AI.MayFoundCities). The bar rose without limit, 4 per city-target over, so at turn 421 of
// game d0eb0753 the strongest civs were barred with every settler holding a site: the Lakota
// needed mean size 8.0 and had 7.8. It now stops at AI.MaxFoundingMeanSize (Dec 2026).

using System.Linq;
using System.Reflection;
using CivOne.Enums;

namespace CivOne.Tests
{
	public class FoundingGateTests
	{
		// An AI civ at three times its city target, cities of the given size, open land east.
		private static AI AWideCiv(byte size)
		{
			Sim.NewGame(width: 80, height: 50);
			Game g = Game.Instance;
			Player p = g.Players.First(x => x is not null && x != g.HumanPlayer && g.PlayerNumber(x) != 0);
			for (int y = 4; y <= 46; y++)
			for (int x = 2; x <= 78; x++)
				Map.Instance.ChangeTileType(x, y, Terrain.Grassland1);
			Map.Instance.RecalculateContinentsIfDirty();
			p.Explore(40, 25, range: 40);
			AI ai = AI.Instance(p);
			int target = (int)typeof(AI).GetMethod("CityTarget", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(ai, null)!;
			int placed = 0;
			for (int x = 4; x <= 40 && placed < target * 3; x += 4)
			for (int y = 6; y <= 44 && placed < target * 3; y += 4)
			{
				City c = g.AddCity(p, (byte)placed, x, y)!;
				c.Size = size;
				placed++;
			}
			Assert.Equal(target * 3, p.Cities.Length);
			Sim.ClearTasks();
			return ai;
		}

		// Twice the target over, the old bar asked for mean size 12.
		[Fact]
		public void AWideCivOfSizeSevenTownsStillFounds() =>
			Assert.True(AWideCiv(7).MayFoundCities());

		// ...and the cap is a floor of quality still: size-5 towns do not.
		[Fact]
		public void AWideCivOfSmallTownsDoesNot() =>
			Assert.False(AWideCiv(5).MayFoundCities());
	}
}
