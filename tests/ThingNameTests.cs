// CivOne tests
//
// The Thing's plural name is "The Thing", and messages put their own article in front of a
// civ's plural: "The The Thing have declared war on us!" (the user, Dec 2026). Advisor
// messages keep only rendered bitmaps, so this checks the name the messages are built from.

using System.Linq;
using System.Reflection;

namespace CivOne.Tests
{
	public class ThingNameTests
	{
		[Fact]
		public void TheThingSaysTheOnce()
		{
			Sim.NewGame(width: 80, height: 50);
			Player thing = (Player)typeof(Game).GetMethod("GetOrCreateThing", BindingFlags.NonPublic | BindingFlags.Instance)!
				.Invoke(Game.Instance, null)!;

			Assert.Equal("The Thing", $"The {thing.TribeNamePlural}");
		}

		// A save carries the plural name, so the one in the user's game comes back as written.
		[Fact]
		public void ALoadedThingSaysTheOnce()
		{
			CivOne.Civilizations.ICivilization civ = Common.Civilizations.First(c => c is Civilizations.TheThing);
			Player thing = new Player(civ, "The Thing", "The Thing", "The Thing");

			Assert.Equal("The Thing", $"The {thing.TribeNamePlural}");
		}
	}
}
