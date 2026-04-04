using Microsoft.Extensions.Configuration;
using ResearchConference.App.Models;
using ResearchConference.App.Views;
using ResearchConference.App.Views.Panels;

namespace ResearchConference.App.Controllers;

internal class Controller : IDisposable
{
	public void Dispose() => _db.Dispose();
	public void Run() => _ui.Run();
	public void ErrorMessage(Action messageWriter) => _ui.WriteError(messageWriter);

	public bool UserIsAdmin => _isLoggedIn && User.Role == UserRole.Admin;
	public bool IsLoggedIn => _isLoggedIn;
	public User User => _user;

	public bool Register(
		string email,
		string password,
		string firstname,
		string lastname,
		string phoneNumber,
		string phonePrefix,
		string affiliation
	)
	{
		return _db.Register(
			email,
			password,
			firstname,
			lastname,
			phoneNumber,
			phonePrefix,
			affiliation
		);
	}
	public bool Login(string email, string password)
	{
		var result = _db.Login(email, password);
		if (result.HasValue) { _user = result.Value; _isLoggedIn = true; }


		if (!_isLoggedIn) return false;

		SubmissionPeriodManager.SubmissionPeriod = _db.GetCurrentPeriod();

		if (_db.CheckAdmin(User.Id))
		{
			_user.Role = UserRole.Admin;
		}

		if (_db.CheckReviewer(User.Id))
		{
			_user.Role = UserRole.Reviewer;
		}

		return _isLoggedIn;
	}
	public void Logout()
	{
		_isLoggedIn = false;
		_user = default;
	}

	public bool AnnounceSubmissionPeriod(DateTime start, DateTime end)
	{
		if (!_isLoggedIn) return false;
		_db.AnnounceSubmissionPeriod(User.Id, start, end);
		SubmissionPeriodManager.SubmissionPeriod = _db.GetCurrentPeriod();
		return SubmissionPeriodManager.State != SubmissionState.Unannounced;
	}

	public bool UpdateSubmissionPeriod(DateTime start, DateTime end)
	{
		if (!_isLoggedIn) return false;
		if (!SubmissionPeriodManager.SubmissionPeriodIsAnnounced) return false;
		bool result = _db.UpdateSubmissionPeriod(User.Id, start, end);
		SubmissionPeriodManager.SubmissionPeriod = _db.GetCurrentPeriod();
		return result;
	}

	public bool AnnounceResearchArea(string name)
	{
		if (!_isLoggedIn) return false;
		if (User.Role != UserRole.Admin) return false;
		return _db.CreateResearchArea(name);
	}

	public Dictionary<Guid, string> GetResearchAreas(Guid? userId = null) => _db.GetResearchAreas(userId);
	public bool UpdateUserResearchAreas(IEnumerable<Guid> researchAreas)
	{
		if (!_isLoggedIn) return false;
		return _db.UpdateUserResearchAreas(User.Id, researchAreas);
	}

	public bool CreateArticle(string articleTitle, string articleType, string articleText, Guid researchArea, string[] keywords)
	{
		if (!_isLoggedIn) return false;
		if (keywords.Length > 4) return false;
		return _db.CreateArticle(User.Id, articleTitle, articleType, articleText, researchArea, keywords);
	}

	public List<Article> GetArticles(Guid? authorId = null)
	{
		if (!_isLoggedIn) return [];
		return _db.GetArticles(authorId);
	}

	public List<ArticleWithStatus> GetArticlesWithStatus(Guid? authorId = null)
	{
		if (!_isLoggedIn) return [];
		return _db.GetArticlesWithStatus(authorId);
	}
	public List<ArticleWithStatus> GetAssignedArticles(Guid reviewerId)
	{
		if (!_isLoggedIn) return [];
		return _db.GetAssignedArticles(reviewerId);
	}

	public List<ArticleWithStatusAndYear> GetAndFilterArticles(Database.Filter articleFilter)
	{
		if (!_isLoggedIn) return [];
		if (User.Role != UserRole.Admin) return [];
		return _db.GetAndFilterArticles(articleFilter);
	}

	public List<(Article article, int neededReviewers)> GetArticlesThatNeedsReviewers() => _db.GetArticlesThatNeedsReviewers();
	public (List<User> authors, List<User> potentialReviewers)? GetAuthorsAndPotentialReviewers() => _db.GetAuthorsAndPotenitalReviewers();
	public List<User> GetReviewers() => _db.GetReviewers();
	public List<User> GetReviewersInArea(Guid area) => _db.GetReviewersWithResearchArea(area);
	public List<Guid> GetAssignedReviewerIds(Guid articleId) => _db.GetAssignedReviewerIds(articleId);

	public bool RemoveReviewer(Guid reviewerId)
	{
		if (User.Role != UserRole.Admin) return false;
		return _db.RemoveReviewer(User.Id, reviewerId);
	}

	public bool AddReviewer(Guid reviewerId)
	{
		if (User.Role != UserRole.Admin) return false;
		return _db.AddReviewer(User.Id, reviewerId);
	}

	public bool AssignReviewerToArticle(Guid reviewerId, Guid articldId)
	{
		if (User.Role != UserRole.Admin) return false;

		return _db.AssignReviewer(User.Id, reviewerId, articldId);
	}

	public bool ReviewArticle(Guid articleId, string comment, bool isApproved)
	{
		if (User.Role != UserRole.Reviewer) return false;
		return _db.ReviewArticle(User.Id, articleId, comment, isApproved);
	}


	public Controller(IConfiguration config)
	{
		_db = new(this, config);
		_ui = new(this);

		_ui.AddPanel(UIState.Start, new StartPanel());
		_ui.AddPanel(UIState.Main, new MainPanel());
		_ui.AddPanel(UIState.Admin, new AdminPanel());
		_ui.AddPanel(UIState.Reviewer, new ReviewerPanel());
	}
	private readonly Database _db;
	private readonly UserInterface _ui;
	private User _user;
	private bool _isLoggedIn;

	public SubmissionPeriodManager SubmissionPeriodManager { get; } = new SubmissionPeriodManager(null);
}
