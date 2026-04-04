using ResearchConference.App.Controllers;

namespace ResearchConference.App.Views;

internal interface ITUIPanel
{
	UIState Display(Controller controller);
}
