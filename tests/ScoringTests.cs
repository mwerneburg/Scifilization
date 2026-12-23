// CivOne tests
//
// The score counts citizens and culture (Dec 2026). It counted population, which grows with the
// square of a city's size and drowned every other term: a Temple or a University was worth
// nothing, so the user built and built and saw no points.

using System.Linq;
using CivOne;
using CivOne.Buildings;
using CivOne.Concepts;

namespace CivOne.Tests
{
	public class ScoringTests
	{
		private static (Player p, City c) ACity(byte size)
		{
			Sim.NewGame(width: 80, height: 50);
			Player p = Game.Instance.HumanPlayer;
			City c = Game.Instance.AddCity(p, 0, 40, 25)!;
			c.Size = size;
			return (p, c);
		}

		[Theory]
		[InlineData(4)]
		[InlineData(20)]
		public void ACitizenIsWorthTwoPointsInAnyCity(byte size)
		{
			(Player p, City c) = ACity(size);
			int culture = p.CultureRate, before = p.Score;

			c.Size++;

			Assert.Equal(culture, p.CultureRate);
			Assert.Equal(before + 2, p.Score);
		}

		[Fact]
		public void ABuildingThatEarnsCultureEarnsScore()
		{
			(Player p, City c) = ACity(8);
			int before = p.Score;

			c.AddBuilding(new University());

			Assert.Equal(before + 2, p.Score);
		}

		[Fact]
		public void TheCivipediaQuotesTheRule()
		{
			Sim.EnsureRuntime();
			string text = string.Join(" ", Reflect.GetConcepts().OfType<Scoring>().Single().GetPageText(1));

			Assert.Contains("2 for every citizen", text);
			Assert.Contains("1 for each point of CULTURE", text);
			Assert.Contains($"1 per {Player.ShieldsPerMilitaryPoint} shields", text);
		}
	}
}
