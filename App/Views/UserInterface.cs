using ResearchConference.App.Controllers;
using Spectre.Console;

namespace ResearchConference.App.Views;

internal enum UIState
{
	Start,
	Main,
	Admin,
	Reviewer,
	Exit
}



internal class UserInterface(Controller controller)
{
	public void AddPanel(UIState state, ITUIPanel panel) => _uiPanels[state] = panel;
	public void Run()
	{
		while (_currentState != UIState.Exit)
		{
			AnsiConsole.Clear();
			_currentState = _uiPanels[_currentState].Display(_controller);
		}

	}

	public void WriteError(Action messageWriter) => messageWriter.Invoke();

	private UIState _currentState = UIState.Start;
	private readonly Dictionary<UIState, ITUIPanel> _uiPanels = [];
	private readonly Controller _controller = controller;
}
