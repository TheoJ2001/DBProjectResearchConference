namespace ResearchConference.App.Models;

internal record struct Article()
{
	public required Guid Id { get; init; }
	public required string Title { get; init; }
	public required string Type { get; init; }
	public required string Area { get; init; }
	public Guid? AreaId { get; init; }
	public required string Keywords { get; init; }
	public required string Text { get; init; }
	public required Guid AuthorId { get; init; }
	public required string AuthorFullname { get; init; }
}


internal record struct ArticleWithStatus()
{
	public required Guid Id { get; init; }
	public required string Title { get; init; }
	public required string Type { get; init; }
	public required string Area { get; init; }
	public required string Keywords { get; init; }
	public required string Text { get; init; }
	public required Guid AuthorId { get; init; }
	public required string AuthorFullname { get; init; }
	public required string Status { get; init; }
	public required string CommentA { get; init; }
	public required string CommentB { get; init; }
}

internal record struct ArticleWithStatusAndYear()
{
	public required Guid Id { get; init; }
	public required int Year { get; init; }
	public required string Title { get; init; }
	public required string Type { get; init; }
	public required string Area { get; init; }
	public required string Keywords { get; init; }
	public required string Text { get; init; }
	public required string AuthorFullname { get; init; }
	public required string Status { get; init; }
	public required string CommentA { get; init; }
	public required string CommentB { get; init; }
}
