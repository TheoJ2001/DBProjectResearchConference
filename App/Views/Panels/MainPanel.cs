using System.Text.RegularExpressions;
using ResearchConference.App.Controllers;
using ResearchConference.App.Models;
using ResearchConference.App.Views.Displays;
using Spectre.Console;

namespace ResearchConference.App.Views.Panels;

internal class MainPanel : ITUIPanel
{
	public UIState Display(Controller controller)
	{
		if (!controller.IsLoggedIn) return UIState.Start;
		if (controller.User.Role == UserRole.Admin) return UIState.Admin;
		if (controller.User.Role == UserRole.Reviewer) return UIState.Reviewer;

		while (true)
		{
			SubmissionPeriodDisplay.PrintStatus(
				controller.SubmissionPeriodManager,
				controller.User.Role
			);

			List<string> choices = [];
			choices.AddRange(controller.SubmissionPeriodManager.State switch
			{
				SubmissionState.Open => new string[] { "Submit Article", "View Submitted Articles" }.AsEnumerable(),
				SubmissionState.Closed => new string[] { "View Submitted Articles" }.AsEnumerable(),
				_ => []
			});
			choices.AddRange("Select Research Area(s)", "Logout", "Exit");
			string selection = AnsiConsole.Prompt(new SelectionPrompt<string>()
					.AddChoices(choices)
			);

			AnsiConsole.Clear();

			switch (selection)
			{
				case "Submit Article":
					{

						var researchAreas = controller.GetResearchAreas(controller.User.Id);
						if (researchAreas.Count == 0)
						{
							AnsiConsole.MarkupLine("[red]WARNING[/] You have not selected any Research Areas, please do so before trying to submit an article");
							break;
						}
						var selectAreas =
							new SelectionPrompt<Guid>()
								.Title("Select your current [green]Research Area(s)[/]")
								.AddChoices(researchAreas.Keys)
								.UseConverter(key => researchAreas[key]);

						string title = AnsiConsole.Ask<string>("Enter the [green]title[/] of the Artcile:");
						string type = AnsiConsole.Prompt(
								new SelectionPrompt<string>()
									.Title("Select article [green]type[/]")
									.AddChoices("SHORT", "FULL", "POSTER")
								);
						string text = AnsiConsole.Ask<string>("Enter the [green]text[/] of the article:");
						Guid area = AnsiConsole.Prompt(selectAreas);
						var keywords = AnsiConsole.Prompt(new TextPrompt<string>("[green]Enter keywords[/] (max 4, separated by commas):")
								.PromptStyle("yellow")
								.ValidationErrorMessage("[red]Invalid input[/]")
								.Validate(input =>
									{
										if (string.IsNullOrWhiteSpace(input))
											return ValidationResult.Success();
										var parts =
											input.Split(',')
												.Select(p => p.Trim())
												.Where(p => !string.IsNullOrWhiteSpace(p))
												.ToList();
										if (parts.Count == 0)
											return ValidationResult.Success();
										if (parts.Count > 4)
											return ValidationResult.Error("Maximum 4 keywords allowed");
										for (int i = 0; i < parts.Count; i++)
										{
											var part = parts[i];
											if (part.Length > 35)
												return ValidationResult.Error($"Keyword {i + 1} ('{part}') exceeds 35 characters");
											if (!Regex.IsMatch(part, @"^[\p{L}\s\-]+$"))
												return ValidationResult.Error($"Keyword {i + 1} ('{part}') contains invalid characters. Use letters, spaces, and hyphens only");
										}

										return ValidationResult.Success();
									})
						);

						var keywordsArray =
							keywords.Split(',')
								.Select(k => k.Trim())
								.Where(k => !string.IsNullOrWhiteSpace(k))
								.ToArray();

						AnsiConsole.Clear();
						if (controller.CreateArticle(title, type, text, area, keywordsArray))
							AnsiConsole.MarkupLine("[green]SUCCESS[/] Submitted your Article");
						else
							AnsiConsole.MarkupLine("[red]FAILIURE[/] Failed to submit your Article");

					}
					break;
				case "View Submitted Articles":
					List<ArticleWithStatus> result = controller.GetArticlesWithStatus(controller.User.Id);
					if (result.Count == 0)
						AnsiConsole.MarkupLine("[cyan]HINT[/] No Articles has been submitted during this period");

					var table = new Table().ShowRowSeparators();
					table.AddColumn("[yellow]Title[/]");
					table.AddColumn("[yellow]Type[/]");
					table.AddColumn("[yellow]Area[/]");
					table.AddColumn("[yellow]Keywords[/]");
					table.AddColumn("[yellow]Review Status[/]");
					table.AddColumn("[yellow]Comment A[/]");
					table.AddColumn("[yellow]Comment B[/]");

					foreach (ArticleWithStatus article in result)
						table.AddRow(article.Title, article.Type, article.Area, article.Keywords, article.Status, article.CommentA, article.CommentB);

					AnsiConsole.Write(table);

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

						var multiSelectAreas =
							new MultiSelectionPrompt<Guid>()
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
