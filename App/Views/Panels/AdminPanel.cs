using System.Text.RegularExpressions;
using ResearchConference.App.Controllers;
using ResearchConference.App.Models;
using ResearchConference.App.Views.Displays;
using Spectre.Console;

namespace ResearchConference.App.Views.Panels;

internal class AdminPanel : ITUIPanel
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
				SubmissionState.Unannounced => new string[] { "Announce Submission Period", "Announce Research Area" }.AsEnumerable(),
				SubmissionState.Upcoming => new string[] { "Update Submission Period", "Add Reviewer", "Remove Reviewer" }.AsEnumerable(),
				SubmissionState.Open => new string[] { "Update Submission Period", "Close Submission Period", "Add Reviewer", "Remove Reviewer" }.AsEnumerable(),
				SubmissionState.Closed => new string[] { "Reopen Submission Period", "Assign Reviewers", "Add Reviewer", "Remove Reviewer" }.AsEnumerable(),
				_ => []
			});
			choices.AddRange("Find Article", "Logout", "Exit");
			string selection = AnsiConsole.Prompt(new SelectionPrompt<string>()
					.AddChoices(choices)
			);

			AnsiConsole.Clear();

			switch (selection)
			{
				case "Announce Submission Period":
					{
						string startInput = AnsiConsole.Prompt(datePrompt("start"));
						string endInput = AnsiConsole.Prompt(datePrompt("start"));

						DateTime startDate = DateTime.Parse($"{DateTime.Now.Year}-{startInput.Replace('/', '-')}");
						DateTime endDate = DateTime.Parse($"{DateTime.Now.Year}-{endInput.Replace('/', '-')}");

						AnsiConsole.Clear();
						if (controller.AnnounceSubmissionPeriod(startDate, endDate))
							AnsiConsole.MarkupLine("[green]SUCCESS[/] Announced Submission Period");
						else
							AnsiConsole.MarkupLine("[red]FAILIURE[/] Failed to announce Submssion Period");
					}
					break;
				case "Announce Research Area":
					{
						string newArea = AnsiConsole.Ask<string>("Enter the [green italic]name[/] of the announced new [bold]Research Area[/]:");

						AnsiConsole.Clear();
						if (controller.AnnounceResearchArea(newArea))
							AnsiConsole.MarkupLine("[green]SUCCESS[/] Announced new Research Area");
						else
							AnsiConsole.MarkupLine("[red]FAILIURE[/] Failed to announce new Research Area");
					}
					break;
				case "Update Submission Period":
					{
						if (!controller.SubmissionPeriodManager.SubmissionPeriod.HasValue) break;
						var currentStart = controller.SubmissionPeriodManager.SubmissionPeriod.Value.StartDate;
						var currentEnd = controller.SubmissionPeriodManager.SubmissionPeriod.Value.EndDate;

						AnsiConsole.MarkupLine($"Current [green]start date[/]: {DateOnly.FromDateTime(currentStart)}");
						AnsiConsole.MarkupLine($"Current [green]end date[/]: {DateOnly.FromDateTime(currentEnd)}");
						string newStartInput = AnsiConsole.Prompt(datePrompt("start"));
						string newEndInput = AnsiConsole.Prompt(datePrompt("start"));

						DateTime newStartDate = DateTime.Parse($"{DateTime.Now.Year}-{newStartInput.Replace('/', '-')}");
						DateTime newEndDate = DateTime.Parse($"{DateTime.Now.Year}-{newEndInput.Replace('/', '-')}");

						AnsiConsole.Clear();
						if (controller.UpdateSubmissionPeriod(newStartDate, newEndDate))
							AnsiConsole.MarkupLine("[green]SUCCESS[/] Updated Submission Period");
						else
							AnsiConsole.MarkupLine("[red]FAILIURE[/] Failed to update Submssion Period");
					}
					break;
				case "Close Submission Period":
					{
						if (!controller.SubmissionPeriodManager.SubmissionPeriod.HasValue) break;
						var currentStart = controller.SubmissionPeriodManager.SubmissionPeriod.Value.StartDate;

						var newEndDate = DateTime.Today.AddDays(-1);
						var newStartDate = currentStart > newEndDate ? currentStart : DateTime.Today.AddDays(-2);
						if (controller.UpdateSubmissionPeriod(newStartDate, newEndDate))
							AnsiConsole.MarkupLine("[green]SUCCESS[/] Submission Period closed");
						else
							AnsiConsole.MarkupLine("[red]FAILIURE[/] Failed to close Submssion Period");
					}
					break;
				case "Reopen Submission Period":
					{
						if (!controller.SubmissionPeriodManager.SubmissionPeriod.HasValue) break;
						var currentStart = controller.SubmissionPeriodManager.SubmissionPeriod.Value.StartDate;
						var currentEnd = controller.SubmissionPeriodManager.SubmissionPeriod.Value.EndDate;

						var newStartDate = DateTime.Today.AddDays(-1);

						string newEndInput = AnsiConsole.Prompt(datePrompt("end"));
						DateTime newEndDate = DateTime.Parse($"{DateTime.Now.Year}-{newEndInput.Replace('/', '-')}");

						while (newEndDate <= DateTime.Today)
						{
							AnsiConsole.Clear();

							AnsiConsole.MarkupLine("[red]INVALID[/] Please enter an end date that is after today");

							newEndInput = AnsiConsole.Prompt(datePrompt("start"));
							newEndDate = DateTime.Parse($"{DateTime.Now.Year}-{newEndInput.Replace('/', '-')}");
						}

						if (controller.UpdateSubmissionPeriod(newStartDate, newEndDate))
							AnsiConsole.MarkupLine("[green]SUCCESS[/] Submission Period reopened");
						else
							AnsiConsole.MarkupLine("[red]FAILIURE[/] Failed to reopen Submssion Period");
					}
					break;
				case "Add Reviewer":
					{
						List<User> potentialReviewers = [];
						var result = controller.GetAuthorsAndPotentialReviewers();
						if (result.HasValue)
							(_, potentialReviewers) = result.Value;


						if (potentialReviewers.Count == 0)
						{
							AnsiConsole.MarkupLine("[yellow]WARNING[/] No potential reviewers found");
							break;
						}

						var multiSelectReviewers =
							new MultiSelectionPrompt<User>()
								.Title("Select your new [green]Reviewer(s)[/]")
								.AddChoices(potentialReviewers)
								.UseConverter(user => $"[italic]{user.FirstName} {user.LastName}[/] [cyan]{user.Affiliation}[/]");

						AnsiConsole.Clear();
						foreach (User reviewer in new List<User>(AnsiConsole.Prompt(multiSelectReviewers)))
						{
							bool success = controller.AddReviewer(reviewer.Id);

							if (success)
								AnsiConsole.MarkupLine($"[green]SUCCESS[/] [italic]{reviewer.FirstName} {reviewer.LastName}[/] [cyan]{reviewer.Affiliation}[/] is now a Reviewer");
							else
								AnsiConsole.MarkupLine($"[red]FAILIURE[/] [italic]{reviewer.FirstName} {reviewer.LastName}[/] [cyan]{reviewer.Affiliation}[/] could not be set as a Reviewer");
						}
					}
					break;
				case "Assign Reviewers":
					{
						List<(Article article, int neededReviewers)> articlesMissingReviewers = controller.GetArticlesThatNeedsReviewers();
						Dictionary<Guid, int> articlesMissingReviewersDict = [];
						Dictionary<Guid, Article> lookup = [];

						if (articlesMissingReviewers.Count == 0)
						{
							AnsiConsole.MarkupLine("[yellow]WARNING[/] No article missing reviewer found");
							break;
						}

						foreach (var (article, neededReviewers) in articlesMissingReviewers)
						{
							articlesMissingReviewersDict[article.Id] = neededReviewers;
							lookup[article.Id] = article;
						}

						var selectArticle =
							new SelectionPrompt<Guid>()
								.Title("Select article to assign [green]Reviewer(s)[/] to")
								.AddChoices(lookup.Keys)
								.UseConverter(key => $"{lookup[key].Title} by [cyan]{lookup[key].AuthorFullname}[/] Keywords:({lookup[key].Keywords}) Area: {lookup[key].Area} Needs [bold] {articlesMissingReviewersDict[key]}[/] Reviewer(s)");
						var selectedArticleId = AnsiConsole.Prompt(selectArticle);
						var areaId = lookup[selectedArticleId].AreaId;
						if (!areaId.HasValue) break;

						List<User> reviewersInArea = controller.GetReviewersInArea(areaId.Value);
						List<Guid> assignedReviewers = controller.GetAssignedReviewerIds(selectedArticleId);
						reviewersInArea.RemoveAll(user => assignedReviewers.Contains(user.Id));
						if (reviewersInArea.Count == 0)
						{
							AnsiConsole.MarkupLine("[yellow]WARNING[/] No unassigned reviewer found knowledgeable in Research Area");
							break;
						}

						var multiSelectReviewers =
							new MultiSelectionPrompt<User>()
								.Title($"Select [green]Reviewer(s)[/] to assign Max {articlesMissingReviewersDict[selectedArticleId]}")
								.AddChoices(reviewersInArea)
								.UseConverter(user => $"[italic]{user.FirstName} {user.LastName}[/] [cyan]{user.Affiliation}[/]");

						var selectedReviwers = AnsiConsole.Prompt(multiSelectReviewers);
						while (selectedReviwers.Count > articlesMissingReviewersDict[selectedArticleId])
						{
							AnsiConsole.MarkupLine("[yellow]WARNING[/] Too many assigned");
							selectedReviwers = AnsiConsole.Prompt(multiSelectReviewers);
						}



						AnsiConsole.Clear();
						foreach (User reviewer in selectedReviwers)
						{
							bool success = controller.AssignReviewerToArticle(reviewer.Id, selectedArticleId);

							if (success)
								AnsiConsole.MarkupLine($"[green]SUCCESS[/] [italic]{reviewer.FirstName} {reviewer.LastName}[/] is assigned to Review [bold]{lookup[selectedArticleId].Title}[/]");
							else
								AnsiConsole.MarkupLine($"[red]FAILIURE[/] [italic]{reviewer.FirstName} {reviewer.LastName}[/] could not be assigned to  Review [bold]{lookup[selectedArticleId].Title}[/]");
						}
					}

					break;
				case "Remove Reviewer":
					{
						List<User> currentReviewers = controller.GetReviewers();

						if (currentReviewers.Count == 0)
						{
							AnsiConsole.MarkupLine("[yellow]WARNING[/] No reviewers found");
							break;
						}

						var multiSelectReviewers =
							new MultiSelectionPrompt<User>()
								.Title("Select [bold]Reviewer(s)[/] to [red]Remove[/]")
								.AddChoices(currentReviewers)
								.UseConverter(user => $"[italic]{user.FirstName} {user.LastName}[/] [cyan]{user.Affiliation}[/]");

						AnsiConsole.Clear();
						foreach (User reviewer in new List<User>(AnsiConsole.Prompt(multiSelectReviewers)))
						{
							bool success = controller.RemoveReviewer(reviewer.Id);

							if (success)
								AnsiConsole.MarkupLine($"[green]SUCCESS[/] [italic]{reviewer.FirstName} {reviewer.LastName}[/] [cyan]{reviewer.Affiliation}[/] is now not a Reviewer");
							else
								AnsiConsole.MarkupLine($"[red]FAILIURE[/] [italic]{reviewer.FirstName} {reviewer.LastName}[/] [cyan]{reviewer.Affiliation}[/] could not be removed as a Reviewer");
						}
					}
					break;
				case "Find Article":
					{

						var filterSelector =
							new SelectionPrompt<Database.Filter>()
								.Title("How would you like to [bold]Filter[/] the [green bold]Articles[/]")
								.AddChoices(
										new Database.Filter.Year(-1),
										new Database.Filter.Title(""),
										new Database.Filter.Type(""),
										new Database.Filter.Area(""),
										new Database.Filter.Keyword(""),
										new Database.Filter.Status("")
								)
								.UseConverter(articleFilter => articleFilter switch
									{
										Database.Filter.Year => "Year",
										Database.Filter.Title => "Title",
										Database.Filter.Type => "Type",
										Database.Filter.Area => "Research Area",
										Database.Filter.Keyword => "Keyword",
										Database.Filter.Status => "Status",
										_ => "Invalid Filter"
									});
						Database.Filter selectedFilter = AnsiConsole.Prompt(filterSelector);

						List<ArticleWithStatusAndYear> data = [];
						switch (selectedFilter)
						{
							case Database.Filter.Year:
								int year = AnsiConsole.Ask<int>("Please enter [bold]Year[/]");
								data = controller.GetAndFilterArticles(new Database.Filter.Year(year));
								break;
							case Database.Filter.Title:
								string title = AnsiConsole.Ask<string>("Please enter a [bold]Title[/]");
								data = controller.GetAndFilterArticles(new Database.Filter.Title(title));
								break;
							case Database.Filter.Type:
								string type = AnsiConsole.Prompt(new SelectionPrompt<string>()
										.Title("Select [bold]Article Type[/]")
										.AddChoices("SHORT", "FULL", "POSTER")
										);
								data = controller.GetAndFilterArticles(new Database.Filter.Type(type));
								break;
							case Database.Filter.Area:
								string area = AnsiConsole.Prompt(new SelectionPrompt<string>()
										.Title("Select [bold]Research Area[/]")
										.AddChoices(controller.GetResearchAreas().Values)
										);
								data = controller.GetAndFilterArticles(new Database.Filter.Area(area));
								break;
							case Database.Filter.Keyword:

								string keyword = AnsiConsole.Ask<string>("Please enter a [bold]keyword[/]");
								data = controller.GetAndFilterArticles(new Database.Filter.Keyword(keyword));
								break;
							case Database.Filter.Status:
								string status = AnsiConsole.Prompt(new SelectionPrompt<string>()
										.Title("Select [bold]Review Status[/]")
										.AddChoices("SUBMITTED", "PENDING", "REJECTED", "APPROVED")
										);

								data = controller.GetAndFilterArticles(new Database.Filter.Status(status));
								break;
						}


						if (data.Count == 0)
						{
							AnsiConsole.MarkupLine("[yellow]WARNING[/] No matching articles");
						}
						else
						{
							var table = new Table().ShowRowSeparators();
							table.AddColumn("[yellow]Article[/]");
							table.AddColumn("[yellow]Attributes[/]");
							table.AddColumn("[yellow]Contents[/]");
							foreach (ArticleWithStatusAndYear article in data)
							{

								string statusStyle = article.Status switch
								{
									"SUBMITTED" => "cyan",
									"PENDING" => "yellow",
									"REJECTED" => "red",
									"APPROVED" => "blue",
									_ => "bold"
								};
								table.AddRow(
										$"[bold green]{article.Title}[/] by [italic]{article.AuthorFullname}[/]\nYear [italic]{article.Year}[/]",
										$"Research Area: [bold]{article.Area}[/]\nKeywords: [blue]{article.Keywords}[/]\nStatus: [{statusStyle}]{article.Status}[/]\nCommentA: {article.CommentA}\nCommentB: {article.CommentB}",
										article.Text
								);
							}
							AnsiConsole.Write(table);
							AnsiConsole.MarkupLine("[grey]Press any key to clear...[/]");
							AnsiConsole.Console.Input.ReadKey(true);
							AnsiConsole.Clear();
						}
					}
					break;
				case "Logout":
					controller.Logout();
					return UIState.Start;
				case "Exit":
					return UIState.Exit;
			}
		}
	}
	public AdminPanel()
	{

		datePrompt = type => new TextPrompt<string>($"Enter [green]{type} date[/] (MM-DD) [yellow]{DateTime.Now.Year}[/]")
				.PromptStyle("yellow italic")
				.Validate(input =>
				{
					if (string.IsNullOrWhiteSpace(input))
						return ValidationResult.Error("Date cannot be empty");

					if (!Regex.IsMatch(input, "^(0[1-9]|1[0-2])[-/](0[1-9]|[12][0-9]|3[01])$"))
						return ValidationResult.Error("Invalid format. Use MM-DD (e.g., 03-15)");

					return ValidationResult.Success();
				});
	}


	private readonly Func<string, TextPrompt<string>> datePrompt;
}
