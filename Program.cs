using Microsoft.Extensions.Configuration;
using ResearchConference.App.Controllers;

namespace ResearchConference;

internal class Program
{
	static void Main(string[] _)
	{
		IConfiguration config = new ConfigurationBuilder()
			.AddUserSecrets<Program>()
			.Build();

		using Controller app = new(config);
		app.Run();
	}
}
