// CivOne tests
//
// Every advance the human gained opened its Civipedia page labelled "(Discovered)": a trade, a
// diplomat's theft, a captured city, a hut's scrolls. Only research discovers (playtest, Nov 30
// 2026); the others say how the advance came.

using System.Linq;
using System.Reflection;
using CivOne.Advances;
using CivOne.Tasks;

namespace CivOne.Tests
{
	public class AdvanceLabelTests
	{
		[Fact]
		public void ATradedAdvanceSaysTradedNotDiscovered()
		{
			Sim.NewGame(width: 80, height: 50, competition: 4);
			Player human = Game.Instance.HumanPlayer;
			IAdvance advance = human.AvailableResearch.First();

			new GetAdvance(human, advance, "Traded").Run();
			var page = Common.Screens.OfType<Screens.Civilopedia>().Last();
			try
			{
				Assert.True(page.IsDiscoveryNotification);
				Assert.Equal("Traded", typeof(Screens.Civilopedia)
					.GetField("_how", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(page));
			}
			finally
			{
				Common.DestroyScreen(page);
			}
		}
	}
}
