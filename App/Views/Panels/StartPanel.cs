using System.Text.RegularExpressions;
using ResearchConference.App.Controllers;
using Spectre.Console;

namespace ResearchConference.App.Views.Panels;

internal class StartPanel : ITUIPanel
{
	public UIState Display(Controller controller)
	{
		while (true)
		{
			string selection = AnsiConsole.Prompt(new SelectionPrompt<string>()
					.Title("Please [blue]Authenticate[/] or [blue]Register[/]")
					.AddChoices("Login", "Register", "Exit")
			);

			AnsiConsole.Clear();

			switch (selection)
			{
				case "Login":
					bool loginSuccess = controller.Login(
								AnsiConsole.Prompt(emailPrompt),
								AnsiConsole.Prompt(passwordPrompt)
					);
					if (loginSuccess) { return UIState.Main; }
					AnsiConsole.Write(new Markup("[red bold]FAILURE[/] either email or password is incorrect"));
					AnsiConsole.WriteLine();
					break;
				case "Register":
					string email = AnsiConsole.Prompt(emailPrompt);
					string password = AnsiConsole.Prompt(passwordPrompt);
					AnsiConsole.Write(new Markup("Please [bold]confirm[/] password\n"));
					string confirmPassword = AnsiConsole.Prompt(passwordPrompt);

					while (password != confirmPassword)
					{
						AnsiConsole.Write(new Markup("[red bold]FAILURE[/] passwords do not match\n"));
						password = AnsiConsole.Prompt(passwordPrompt);
						AnsiConsole.Write(new Markup("Please [bold]confirm[/] password\n"));
						confirmPassword = AnsiConsole.Prompt(passwordPrompt);
					}

					string firstname = AnsiConsole.Prompt(namePrompt("first"));
					string lastname = AnsiConsole.Prompt(namePrompt("last"));

					int countryCode = AnsiConsole.Prompt(countryCodePrompt);
					string phoneNumber = AnsiConsole.Prompt(phonePrompt(countryCode.ToString()));
					string affiliation = AnsiConsole.Ask<string>("Enter what [bold]Company[/] or [bold]University[/] you are affiliated with:");

					bool registrationSuccess = controller.Register(
						email,
						password,
						firstname,
						lastname,
						phoneNumber,
						countryCode.ToString(),
						affiliation
					);

					if (registrationSuccess)
					{
						AnsiConsole.Clear();
						AnsiConsole.Write(new Markup("[green]SUCCESS[/] registered new account"));
						AnsiConsole.WriteLine();
					}

					break;
				case "Exit": return UIState.Exit;
			}
		}
	}

	public StartPanel()
	{
		GeneratedRegexAttribute emailRegex = new("""(?:[a-z0-9!#$%&'*+/=?^_`{|}~-]+(?:\.[a-z0-9!#$%&'*+/=?^_`{|}~-]+)*|"(?:[\x01-\x08\x0b\x0c\x0e-\x1f\x21\x23-\x5b\x5d-\x7f]|\\[\x01-\x09\x0b\x0c\x0e-\x7f])*")@(?:(?:[a-z0-9](?:[a-z0-9-]*[a-z0-9])?\.)+[a-z0-9](?:[a-z0-9-]*[a-z0-9])?|\[(?:(?:25[0-5]|2[0-4][0-9]|[01]?[0-9][0-9]?)\.){3}(?:25[0-5]|2[0-4][0-9]|[01]?[0-9][0-9]?|[a-z0-9-]*[a-z0-9]:(?:[\x01-\x08\x0b\x0c\x0e-\x1f\x21-\x5a\x53-\x7f]|\\[\x01-\x09\x0b\x0c\x0e-\x7f])+)\])""");
		emailPrompt = new TextPrompt<string>("Enter your [green]email[/]:")
			.PromptStyle("italic")
			.ValidationErrorMessage("[email]Invalid email[/] Use a valid email adress")
			.Validate(input =>
					{
						if (!Regex.IsMatch(input, emailRegex.Pattern))
							return ValidationResult.Error("Not a real email");
						return ValidationResult.Success();
					});

		passwordPrompt = new TextPrompt<string>("Enter your [green]password[/]:").Secret();

		countryCodePrompt = new TextPrompt<int>("Enter your phone numbers [green]country code[/] prefix +")
			.PromptStyle("yellow")
			.Validate(countryCode =>
			{
				if (countryCode <= 0)
					return ValidationResult.Error("Lowest country code is +1");
				if (countryCode.ToString().Length > 3)
					return ValidationResult.Error("Can max have 3 digits");
				return ValidationResult.Success();
			});

		GeneratedRegexAttribute phoneRegex = new(@"^[\d\s\(\)\-\.]+$");
		phonePrompt = countryCode => new TextPrompt<string>($"Enter your [green]phone number[/] (+{countryCode}) ")
						.PromptStyle("yellow")
						.ValidationErrorMessage("[red]Invalid phone number[/] Use only numbers and formatting characters")
						.Validate(phone =>
						{
							if (string.IsNullOrWhiteSpace(phone))
								return ValidationResult.Error("Phone number cannot be empty");
							if (!Regex.IsMatch(phone, phoneRegex.Pattern))
								return ValidationResult.Error("Contains invalid characters");
							return ValidationResult.Success();
						});

		namePrompt = nameType => new TextPrompt<string>($"Enter your [green]{nameType} name[/]:")
						.PromptStyle("italic")
						.ValidationErrorMessage("[red]Invalid name![/] Use only letters, hyphens, apostrophes, commas, periods, and spaces")
						.Validate(input =>
						{
							if (string.IsNullOrWhiteSpace(input))
								return ValidationResult.Error("Name cannot be empty");
							if (input.Length < 2)
								return ValidationResult.Error("Name must be at least 2 characters");
							if (input.Length > 35)
								return ValidationResult.Error("Name is too long (max 35 characters)");
							if (!Regex.IsMatch(input, @"^[\p{L}\s\-\']+$"))
								return ValidationResult.Error("Contains invalid characters. Use letters, hyphens, apostrophes and spaces only");
							if (Regex.IsMatch(input, @"[\s\-\'\,\.]{2,}"))
								return ValidationResult.Error("Cannot have consecutive punctuation or spaces");
							if (!char.IsLetter(input[0]) || !char.IsLetter(input[^1]))
								return ValidationResult.Error("Name must start and end with a letter");

							return ValidationResult.Success();
						});
	}
	private readonly TextPrompt<string> emailPrompt;
	private readonly TextPrompt<string> passwordPrompt;
	private readonly Func<string, TextPrompt<string>> phonePrompt;
	private readonly TextPrompt<int> countryCodePrompt;
	private readonly Func<string, TextPrompt<string>> namePrompt;
}
