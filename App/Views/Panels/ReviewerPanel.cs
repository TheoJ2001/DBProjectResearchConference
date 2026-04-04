using ResearchConference.App.Controllers;
using ResearchConference.App.Models;
using ResearchConference.App.Views.Displays;
using Spectre.Console;

namespace ResearchConference.App.Views.Panels;

internal class ReviewerPanel : ITUIPanel
{
	public UIState Display(Controller controller)
	{
		while (true)
		{
			SubmissionPeriodDisplay.PrintStatus(
				controller.SubmissionPeriodManager,
				controller.User.Role
			);

			List<string> choices = [];
			choices.AddRange(controller.SubmissionPeriodManager.State switch
			{
				SubmissionState.Closed => new string[] { "Assigned Articles" }.AsEnumerable(),
				_ => []
			});
			choices.AddRange("Select Research Area(s)", "Logout", "Exit");
			string selection = AnsiConsole.Prompt(new SelectionPrompt<string>()
					.AddChoices(choices)
			);

			AnsiConsole.Clear();

			switch (selection)
			{
				case "Assigned Articles":
					{
						List<ArticleWithStatus> result = controller.GetAssignedArticles(controller.User.Id);
						if (result.Count == 0)
						{
							AnsiConsole.MarkupLine("[cyan]HINT[/] No more Articles have been assigned during this period");
							break;
						}

						var table = new Table().ShowRowSeparators();
						table.AddColumn("[yellow]Article[/]");
						table.AddColumn("[yellow]Contents[/]");

						foreach (ArticleWithStatus article in result)
							table.AddRow($"[bold green]{article.Title}[/] by [italic]{article.AuthorFullname}[/]\nResearch Area: [bold]{article.Area}[/]\nKeywords: [blue]{article.Keywords}[/]", article.Text);

						AnsiConsole.Write(table);
						AnsiConsole.WriteLine();
						string subSelection = AnsiConsole.Prompt(new SelectionPrompt<string>()
								.AddChoices("Review", "Return"));

						if (subSelection == "Return") break;

						Dictionary<Guid, ArticleWithStatus> lookup = [];
						foreach (ArticleWithStatus article in result)
							lookup[article.Id] = article;

						AnsiConsole.Clear();
						var articleSelectionPrompt = new SelectionPrompt<Guid>()
							.AddChoices(lookup.Keys)
							.UseConverter(key => $"[bold green]{lookup[key].Title}[/] by [italic]{lookup[key].AuthorFullname}[/]");

						var selectedArticle = AnsiConsole.Prompt(articleSelectionPrompt);

						bool isApproved = AnsiConsole.Confirm("Do you approve this article?");
						string comment = AnsiConsole.Ask<string>("Please leave a comment for the author: ");

						if (controller.ReviewArticle(selectedArticle, comment, isApproved))
							AnsiConsole.MarkupLine("[green]SUCCESS[/] Reviewed Article");
						else
							AnsiConsole.MarkupLine("[red]FAILIURE[/] Failed to Review Article");
					}

					break;
				case "Select Research Area(s)":
					{
						var researchAreas = controller.GetResearchAreas();
						var userResearchAreas = controller.GetResearchAreas(controller.User.Id);

						if (researchAreas.Count == 0)
						{
							AnsiConsole.MarkupLine("[yellow]WARNING[/] No Research Area Found");
							break;
						}

						var multiSelectAreas = new MultiSelectionPrompt<Guid>()
															.Title("Select your current [green]Research Area(s)[/]")
															.AddChoices(researchAreas.Keys)
															.UseConverter(key => researchAreas[key]);

						foreach (var area in userResearchAreas)
						{
							multiSelectAreas.Select(area.Key);
						}

						var selectedAreas = new List<Guid>(AnsiConsole.Prompt(multiSelectAreas));

						AnsiConsole.Clear();
						if (controller.UpdateUserResearchAreas(selectedAreas))
							AnsiConsole.MarkupLine("[green]SUCCESS[/] Updated your current Research Areas");
						else
							AnsiConsole.MarkupLine("[red]FAILIURE[/] Failed to update your current Research Areas");
					}
					break;

				case "Logout":
					controller.Logout();
					return UIState.Start;
				case "Exit": return UIState.Exit;
			}

		}
	}
}
