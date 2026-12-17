// CivOne tests
//
// The city screen's TRADE bar shows how the sliders share the city's trade out (the user, Dec
// 2026). It was measured against trade + 4, so it read nearly full in any big city.

using System.Linq;
using CivOne.Graphics;
using CivOne.Screens;

namespace CivOne.Tests
{
	public class TradeBarTests
	{
		public TradeBarTests() => Sim.EnsureRuntime();

		private const byte A = CassetteTheme.PHOS_DIM, B = CassetteTheme.OK, C = CassetteTheme.CYAN;

		// The colour of each segment, left to right, as a letter; '.' is the empty track.
		private static string Bar(int w, params (int value, byte color)[] parts)
		{
			IBitmap picture = new Picture(w, 20);
			picture.DrawCassetteSplit("TRADE", 0, 0, w, parts);
			int y = Resources.Instance.GetFontHeight(0) + 2;
			string row = new(Enumerable.Range(0, w).Select(x => picture.Bitmap[x, y] switch
				{ A => 'T', B => 'S', C => 'L', CassetteTheme.BG2 => '.', _ => ' ' }).ToArray());
			return string.Concat(row.Split(' ', System.StringSplitOptions.RemoveEmptyEntries).Select(s => s[0]));
		}

		[Theory]
		[InlineData(50, 30, 20, "TTTTTSSSLL")]
		[InlineData(500, 300, 200, "TTTTTSSSLL")]
		[InlineData(0, 100, 0, "SSSSSSSSSS")]
		[InlineData(2, 1, 1, "TTSL")]        // less trade than segments: one each
		[InlineData(0, 0, 0, "..........")]
		public void TheBarIsSharedOutInProportion(int tax, int science, int luxury, string bar)
			=> Assert.Equal(bar, Bar(60, (tax, A), (science, B), (luxury, C)));

		private static City ATradingCity()
		{
			Sim.NewGame(width: 80, height: 50);
			Game g = Game.Instance;
			Player human = g.HumanPlayer;
			for (int y = 20; y <= 30; y++)
			for (int x = 35; x <= 45; x++)
				Map.Instance.ChangeTileType(x, y, CivOne.Enums.Terrain.Ocean);
			Map.Instance.ChangeTileType(40, 25, CivOne.Enums.Terrain.Grassland1);
			human.Government = new CivOne.Governments.Monarchy();
			human.Explore(40, 25, range: 5);
			City city = g.AddCity(human, 0, 40, 25)!;
			city.Size = 6;
			human.LuxuriesRate = 2;
			human.TaxesRate = 5;
			city.ResetResourceTiles();
			Assert.True(city.TradeTotal >= 10, $"fixture: only {city.TradeTotal} trade");
			return city;
		}

		// The three parts are the trade the number beside the bar counts, each in its own colour.
		[Fact]
		public void ACitysPartsAddUpToItsTrade()
		{
			City city = ATradingCity();
			var parts = CityManager.TradeParts(city);
			Assert.Equal(city.TradeTotal, parts.Sum(p => p.value));
			Assert.Equal(new[] { (int)city.TradeTaxes, city.TradeScience, city.TradeLuxuries }, parts.Select(p => p.value));
			Assert.Equal(new[] { A, B, C }, parts.Select(p => p.color));
		}

		// The city screen draws it: one row of the left column runs amber, green, blue.
		[Fact]
		public void TheCityScreenDrawsIt()
		{
			using var screen = new CityManager(ATradingCity());
			screen.Update(0);
			Assert.Contains(Enumerable.Range(0, screen.Bitmap.Height), y =>
			{
				byte[] row = [.. Enumerable.Range(0, 88).Select(x => screen.Bitmap[x, y])];
				int a = System.Array.IndexOf(row, A), b = System.Array.IndexOf(row, B), c = System.Array.IndexOf(row, C);
				return a >= 0 && a < b && b < c;
			});
		}
	}
}
