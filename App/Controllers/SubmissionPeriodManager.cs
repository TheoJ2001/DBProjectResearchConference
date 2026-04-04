using ResearchConference.App.Models;

namespace ResearchConference.App.Controllers;

internal class SubmissionPeriodManager(SubmissionPeriod? period)
{
	public bool SubmissionPeriodIsAnnounced => SubmissionPeriod.HasValue;
	public SubmissionPeriod? SubmissionPeriod { get; set; } = period;

	public SubmissionState State
	{
		get
		{
			if (!SubmissionPeriod.HasValue)
				return SubmissionState.Unannounced;

			var today = DateTime.Today;
			var period = SubmissionPeriod.Value;

			if (today < period.StartDate)
				return SubmissionState.Upcoming;

			if (today >= period.StartDate && today <= period.EndDate)
				return SubmissionState.Open;

			return SubmissionState.Closed;
		}
	}

	public (string StatusMessage, int? Days) GetStatusInfo()
	{
		return State switch
		{
			SubmissionState.Unannounced => ("Submission period for this year is unannounced", null),
			SubmissionState.Upcoming => ($"{(SubmissionPeriod!.Value.StartDate - DateTime.Today).Days} day(s) until submission period starts",
																															 (SubmissionPeriod.Value.StartDate - DateTime.Today).Days),
			SubmissionState.Open => ($"{(SubmissionPeriod!.Value.EndDate - DateTime.Today).Days} day(s) until submission period closes",
																											 (SubmissionPeriod.Value.EndDate - DateTime.Today).Days),
			SubmissionState.Closed => ("Submission period has closed", null),
			_ => (string.Empty, null)
		};
	}

	public string GetHintMessage(UserRole role)
	{
		return State switch
		{
			SubmissionState.Unannounced => role switch
			{
				UserRole.Author => "Check back soon",
				UserRole.Admin => "Please decide on a submission period",
				_ => string.Empty
			},
			SubmissionState.Upcoming => role switch
			{
				UserRole.Author => "Prepare your paper for submission",
				UserRole.Reviewer => "You have been assigned as a reviewer for this year. You will be assigned papers when the submission period ends.",
				UserRole.Admin => "Prepare for upcoming submissions",
				_ => string.Empty
			},
			SubmissionState.Open => role switch
			{
				UserRole.Author => "You can now submit your paper(s) for review",
				UserRole.Reviewer => "You cannot submit papers this year because you've been assigned as a reviewer, you will be assigned papers when the submission period has ended",
				UserRole.Admin => "Papers are being submitted",
				_ => string.Empty
			},
			SubmissionState.Closed => role switch
			{
				UserRole.Author => "You'll have to wait until next year to submit",
				UserRole.Reviewer => "You are now free to review your assigned papers",
				UserRole.Admin => "Papers are being reviewed",
				_ => string.Empty
			},
			_ => string.Empty
		};
	}
}
