using ResearchConference.App.Controllers;
using ResearchConference.App.Models;
using Spectre.Console;

namespace ResearchConference.App.Views.Displays;

internal static class SubmissionPeriodDisplay
{
	public static void PrintStatus(SubmissionPeriodManager manager, UserRole role)
	{
		var state = manager.State;
		var (statusMessage, _) = manager.GetStatusInfo();
		var hintMessage = manager.GetHintMessage(role);

		string color = state switch
		{
			SubmissionState.Unannounced => "red",
			SubmissionState.Upcoming => "yellow",
			SubmissionState.Open => "green",
			SubmissionState.Closed => "red",
			_ => "white"
		};

		AnsiConsole.MarkupLine($"[{color}]{statusMessage}[/]");

		if (!string.IsNullOrEmpty(hintMessage))
		{
			string hintColor = state switch
			{
				SubmissionState.Unannounced when role == UserRole.Admin => "yellow",
				SubmissionState.Unannounced => "grey",
				SubmissionState.Upcoming => "grey",
				SubmissionState.Open => "green",
				SubmissionState.Closed when role == UserRole.Reviewer => "green",
				SubmissionState.Closed when role == UserRole.Admin => "blue",
				SubmissionState.Closed when role == UserRole.Author => "red",
				_ => "grey"
			};

			AnsiConsole.MarkupLine($"[{hintColor}]{hintMessage}[/]");
		}
	}
}
