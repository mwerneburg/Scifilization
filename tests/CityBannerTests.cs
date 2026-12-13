// CivOne tests
//
// The owner banner on a city icon.
//
// Like the unit sprite (UnitBannerTests), the city icon's banner used to be QUARTERED: two rows
// of primary|accent, then a third row repeating the pair inverted. The third row said nothing
// the two above it had not, so it went. The banner is now the unit's: two rows, primary on the
// left, accent on the right, on the bottom two rows. Both icons are drawn: the standard city
// and the Olvir dome, which has its own copy of the banner.

using System.Linq;
using CivOne;
using CivOne.Enums;
using CivOne.Graphics;
using CivOne.IO;

namespace CivOne.Tests
{
	public class CityBannerTests
	{
		private static byte[] Row(Bytemap map, int y) =>
			Enumerable.Range(0, 16).Select(x => map[x, y]).ToArray();

		private static City ACity(bool olvir)
		{
			Sim.NewGame(width: 80, height: 50);
			Game g = Game.Instance;
			Player owner = g.HumanPlayer;
			if (olvir)
			{
				owner = g.Players.FirstOrDefault(p => p is not null && p.Civilization is Civilizations.Olvir)!;
				if (owner is null)
				{
					owner = new Player(Common.Civilizations.First(c => c is Civilizations.Olvir));
					g.AddPlayer(owner);
				}
			}
			Map.Instance.ChangeTileType(40, 25, Terrain.Grassland1);
			Map.Instance.RecalculateContinentsIfDirty();
			return g.AddCity(owner, 0, 40, 25)!;
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void TheBannerIsTwoRowsOfThePair(bool olvir)
		{
			City city = ACity(olvir);
			Bytemap icon = Icons.City(city).Bitmap;
			byte primary = Common.ColourLight[city.Owner], accent = Common.BannerSecondary[city.Owner];

			foreach (int y in new[] { 14, 15 })
			{
				byte[] row = Row(icon, y);
				Assert.All(row.Take(8), c => Assert.Equal(primary, c));
				Assert.All(row.Skip(8), c => Assert.Equal(accent, c));
			}
			// Row 13 is no longer banner.
			byte[] row13 = Row(icon, 13);
			Assert.False(row13.Take(8).All(c => c == primary) && row13.Skip(8).All(c => c == accent),
				"row 13 is still banner, so the banner is still three rows");
		}
		// The capital wears a gold centre merlon (the user, Oct 2026); every other city's is plain.
		[Fact]
		public void TheCapitalHasAGoldCentreMerlon()
		{
			City city = ACity(olvir: false);
			if (!city.HasBuilding<CivOne.Buildings.Palace>()) city.AddBuilding(new CivOne.Buildings.Palace());
			byte Centre() => Icons.City(city).Bitmap[8, 1];

			Assert.Equal(CassetteTheme.PHOS_GLOW, Centre());
			city.RemoveBuilding<CivOne.Buildings.Palace>();
			Assert.Equal(CassetteTheme.INK_MID, Centre());
		}

		// A wonder lights the left merlon (the user, Dec 2026).
		[Fact]
		public void AWonderCityHasAWhiteLeftMerlon()
		{
			City city = ACity(olvir: false);
			byte Left() => Icons.City(city).Bitmap[4, 1];

			Assert.Equal(CassetteTheme.INK_MID, Left());
			city.AddWonder(new CivOne.Wonders.Pyramids());
			Assert.Equal(CassetteTheme.WHITE, Left());
		}

		// Capped growth lights the right merlon: size 7 with no Aqueduct, 12 with no Sewer.
		[Fact]
		public void ACappedCityHasARedRightMerlon()
		{
			City city = ACity(olvir: false);
			byte Right() => Icons.City(city).Bitmap[12, 1];

			city.Size = 6;
			Assert.Equal(CassetteTheme.INK_MID, Right());
			city.Size = 7;
			Assert.Equal(CassetteTheme.ALERT, Right());
			city.AddBuilding(new CivOne.Buildings.Aqueduct());
			Assert.Equal(CassetteTheme.INK_MID, Right());
			city.Size = 12;
			Assert.Equal(CassetteTheme.ALERT, Right());
			city.AddBuilding(new CivOne.Buildings.SewerSystem());
			Assert.Equal(CassetteTheme.INK_MID, Right());
		}

		// ...on the player's cities only: a rival's cap is not the player's to fix.
		[Fact]
		public void ARivalsCappedCityShowsNoWarning()
		{
			Sim.NewGame(width: 80, height: 50);
			Game g = Game.Instance;
			Map.Instance.ChangeTileType(40, 25, Terrain.Grassland1);
			Map.Instance.RecalculateContinentsIfDirty();
			Player rival = g.Players.First(p => p is not null && g.PlayerNumber(p) != 0 && p != g.HumanPlayer);
			City city = g.AddCity(rival, 0, 40, 25)!;
			city.Size = 7;

			Assert.True(city.GrowthBlocked);
			Assert.Equal(CassetteTheme.INK_MID, Icons.City(city).Bitmap[12, 1]);
		}
	}
}
