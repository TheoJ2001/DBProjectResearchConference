namespace ResearchConference.App.Models;

internal enum SubmissionState
{
	Unannounced,
	Upcoming,
	Open,
	Closed
}

internal readonly struct SubmissionPeriod() : IComparable<SubmissionPeriod>, IComparable
{
	public Guid Id { get; init; }
	public DateTime StartDate { get; init; }
	public DateTime EndDate { get; init; }

	public int CompareTo(SubmissionPeriod other)
	{
		int startComparison = StartDate.CompareTo(other.StartDate);
		if (startComparison != 0) return startComparison;
		return EndDate.CompareTo(other.EndDate);
	}
	public int CompareTo(object? obj)
	{
		if (obj is null) return 1;
		if (obj is SubmissionPeriod other)
		{
			return CompareTo(other);
		}
		return 1;
	}
}
