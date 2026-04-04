namespace ResearchConference.App.Models;

internal enum UserRole
{
	Author,
	Reviewer,
	Admin
}

internal struct User()
{
	public Guid Id { get; init; }
	public required string Email { get; set; }
	public UserRole Role { get; set; } = UserRole.Author;
	public required string FirstName { get; set; }
	public required string LastName { get; set; }
	public required string PhoneCountryCode { get; set; }
	public required string PhoneNumber { get; set; }
	public required string Affiliation { get; set; }
}
