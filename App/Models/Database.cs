using Npgsql;
using Microsoft.Extensions.Configuration;
using ResearchConference.App.Controllers;
using Spectre.Console;
using System.Text;

namespace ResearchConference.App.Models;

internal class Database : IDisposable
{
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
		const string sql = """
			INSERT INTO app_user 
			VALUES ( DEFAULT, @e_mail, @passwd, @first_name, @last_name, @phone, @country_prefix, @aff)
			""";
		try
		{
			using NpgsqlConnection conn = _dataSource.OpenConnection();
			using NpgsqlTransaction transaction = conn.BeginTransaction();
			using NpgsqlCommand cmd = new(sql, conn, transaction);
			cmd.Parameters.AddWithValue("e_mail", email);
			cmd.Parameters.AddWithValue("passwd", password);
			cmd.Parameters.AddWithValue("first_name", firstname);
			cmd.Parameters.AddWithValue("last_name", lastname);
			cmd.Parameters.AddWithValue("phone", phoneNumber);
			cmd.Parameters.AddWithValue("country_prefix", phonePrefix);
			cmd.Parameters.AddWithValue("aff", affiliation);
			cmd.ExecuteNonQuery();
			transaction.Commit();
			return true;
		}
		catch (PostgresException e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e, ExceptionFormats.NoStackTrace));
			return false;
		}
		catch (Exception e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e));
			return false;
		}
	}

	public User? Login(string email, string password)
	{
		const string sql = """
			SELECT 
				app_user.user_id,
				app_user.user_firstname,
				app_user.user_lastname,
				app_user.user_phone_country_prefix,
				app_user.user_phonenumber,
				app_user.user_affiliation
			FROM 
				app_user 
			WHERE 
				app_user.user_email = @user_email AND 
				app_user.user_password = @user_password;
			""";
		try
		{
			using NpgsqlCommand cmd = _dataSource.CreateCommand(sql);
			cmd.Parameters.AddWithValue("user_email", email);
			cmd.Parameters.AddWithValue("user_password", password);
			using NpgsqlDataReader reader = cmd.ExecuteReader();
			if (reader.Read())
			{
				return new User()
				{
					Id = reader.GetGuid(0),
					Email = email,
					FirstName = reader.GetString(1),
					LastName = reader.GetString(2),
					PhoneCountryCode = reader.GetString(3),
					PhoneNumber = reader.GetString(4),
					Affiliation = reader.GetString(5)
				};
			}
			return null;
		}
		catch (PostgresException e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e, ExceptionFormats.NoStackTrace));
			return null;
		}
		catch (Exception e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e));
			return null;
		}
	}

	public bool CheckAdmin(Guid id)
	{
		const string sql = """
			SELECT
				super_user.user_id
			FROM
				super_user
			WHERE
				super_user.user_id = @u_id;
			""";
		try
		{
			using NpgsqlCommand cmd = _dataSource.CreateCommand(sql);
			cmd.Parameters.AddWithValue("u_id", id);
			using NpgsqlDataReader reader = cmd.ExecuteReader();

			Guid? result_id = null;
			if (reader.Read())
			{
				result_id = reader.GetGuid(0);
			}

			return result_id.HasValue;
		}
		catch (PostgresException e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e, ExceptionFormats.NoStackTrace));
			return false;
		}
		catch (Exception e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e));
			return false;
		}
	}

	public void AnnounceSubmissionPeriod(Guid userId, DateTime start, DateTime end)
	{
		const string sql = "CALL announce_submission_period(@id, @start_date::DATE, @end_date::DATE)";
		try
		{
			using NpgsqlConnection conn = _dataSource.OpenConnection();
			using NpgsqlTransaction transaction = conn.BeginTransaction();
			using NpgsqlCommand cmd = new(sql, conn, transaction);

			cmd.Parameters.AddWithValue("id", userId);
			cmd.Parameters.AddWithValue("start_date", start);
			cmd.Parameters.AddWithValue("end_date", end);

			cmd.ExecuteNonQuery();
			transaction.Commit();
		}
		catch (PostgresException e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e, ExceptionFormats.NoStackTrace));
		}
		catch (Exception e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e));
		}
	}

	public bool UpdateSubmissionPeriod(Guid userId, DateTime start, DateTime end)
	{
		const string sql = "CALL update_submission_period(@id, @start_date::DATE, @end_date::DATE)";
		try
		{
			using NpgsqlConnection conn = _dataSource.OpenConnection();
			using NpgsqlTransaction transaction = conn.BeginTransaction();
			using NpgsqlCommand cmd = new(sql, conn, transaction);

			cmd.Parameters.AddWithValue("id", userId);
			cmd.Parameters.AddWithValue("start_date", start);
			cmd.Parameters.AddWithValue("end_date", end);

			cmd.ExecuteNonQuery();
			transaction.Commit();
			return true;
		}
		catch (PostgresException e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e, ExceptionFormats.NoStackTrace));
			return false;
		}
		catch (Exception e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e));
			return false;
		}
	}

	public SubmissionPeriod? GetCurrentPeriod()
	{
		const string sql = "SELECT * FROM get_submission_period()";
		try
		{
			using var cmd = _dataSource.CreateCommand(sql);
			using NpgsqlDataReader reader = cmd.ExecuteReader();

			if (reader.Read())
			{
				return new SubmissionPeriod
				{
					Id = reader.GetGuid(0),
					StartDate = reader.GetDateTime(1),
					EndDate = reader.GetDateTime(2)
				};
			}
			return null;

		}
		catch (PostgresException e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e, ExceptionFormats.NoStackTrace));
			return null;
		}
		catch (Exception e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e));
			return null;
		}

	}

	public bool CreateResearchArea(string newArea)
	{
		const string sql = "INSERT INTO research_area VALUES (DEFAULT, @new_area)";
		try
		{
			using NpgsqlConnection conn = _dataSource.OpenConnection();
			using NpgsqlTransaction transaction = conn.BeginTransaction();
			using NpgsqlCommand cmd = new(sql, conn, transaction);
			cmd.Parameters.AddWithValue("new_area", newArea);
			int result = cmd.ExecuteNonQuery();
			transaction.Commit();
			return result > 0;
		}
		catch (PostgresException e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e, ExceptionFormats.NoStackTrace));
			return false;
		}
		catch (Exception e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e));
			return false;
		}
	}

	public Dictionary<Guid, string> GetResearchAreas(Guid? userId = null)
	{
		Dictionary<Guid, string> result = [];
		string sql = !userId.HasValue ?
			"SELECT * FROM research_area" :
			"""
			SELECT 
				research_area.area_id, 
				research_area.area_name 
			FROM research_area 
			JOIN user_research_area ON research_area.area_id = user_research_area.area_id
			WHERE user_research_area.user_id = @user_id
			""";
		try
		{
			using var cmd = _dataSource.CreateCommand(sql);
			if (userId.HasValue) cmd.Parameters.AddWithValue("user_id", userId);
			using NpgsqlDataReader reader = cmd.ExecuteReader();
			while (reader.Read())
			{
				result[reader.GetGuid(0)] = reader.GetString(1);
			}
			return result;
		}
		catch (PostgresException e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e, ExceptionFormats.NoStackTrace));
			return [];
		}
		catch (Exception e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e));
			return [];
		}
	}

	public bool UpdateUserResearchAreas(Guid userId, IEnumerable<Guid> researchAreas)
	{
		try
		{
			using NpgsqlConnection conn = _dataSource.OpenConnection();
			using NpgsqlTransaction transaction = conn.BeginTransaction();
			using NpgsqlBatch batch = new(conn, transaction);
			var deleteCurrentAreas = new NpgsqlBatchCommand("DELETE FROM user_research_area WHERE user_research_area.user_id = @user_id");
			deleteCurrentAreas.Parameters.AddWithValue("user_id", userId);
			batch.BatchCommands.Add(deleteCurrentAreas);


			foreach (var researchArea in researchAreas)
			{
				var addNewArea = new NpgsqlBatchCommand("INSERT INTO user_research_area VALUES (@user_id, @research_area)");
				addNewArea.Parameters.AddWithValue("user_id", userId);
				addNewArea.Parameters.AddWithValue("research_area", researchArea);
				batch.BatchCommands.Add(addNewArea);
			}
			int result = batch.ExecuteNonQuery();
			transaction.Commit();
			return result > 0;
		}
		catch (PostgresException e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e, ExceptionFormats.NoStackTrace));
			return false;
		}
		catch (Exception e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e));
			return false;
		}
	}

	public bool CreateArticle(Guid userId, string articleTitle, string articleType, string articleText, Guid researchArea, string[] keywords)
	{
		if (keywords.Length > 4) return false;
		const string sql = "CALL create_article(@author_id, @article_title, @article_type, @article_text, @article_research_area, @keyword_a, @keyword_b, @keyword_c, @keyword_d)";
		try
		{
			using NpgsqlConnection conn = _dataSource.OpenConnection();
			using NpgsqlTransaction transaction = conn.BeginTransaction();
			using NpgsqlCommand cmd = new(sql, conn, transaction);

			cmd.Parameters.AddWithValue("author_id", userId);
			cmd.Parameters.AddWithValue("article_title", articleTitle);
			cmd.Parameters.AddWithValue("article_type", articleType);
			cmd.Parameters.AddWithValue("article_text", articleText);
			cmd.Parameters.AddWithValue("article_research_area", researchArea);
			cmd.Parameters.AddWithValue("keyword_a", keywords.Length > 0 ? keywords[0] : DBNull.Value);
			cmd.Parameters.AddWithValue("keyword_b", keywords.Length > 1 ? keywords[1] : DBNull.Value);
			cmd.Parameters.AddWithValue("keyword_c", keywords.Length > 2 ? keywords[2] : DBNull.Value);
			cmd.Parameters.AddWithValue("keyword_d", keywords.Length > 3 ? keywords[3] : DBNull.Value);
			int result = cmd.ExecuteNonQuery();
			transaction.Commit();
			return true;
		}
		catch (PostgresException e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e, ExceptionFormats.NoStackTrace));
			return false;
		}
		catch (Exception e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e));
			return false;
		}
	}


	public List<Article> GetArticles(Guid? authorId = null)
	{
		List<Article> result = [];
		string sql =
			"""
			SELECT
				awk.article_id,
				article_title,
				article_type,
				area_name,
				CONCAT(keyword_a, ',', keyword_b, ',', keyword_c, ',', keyword_d) AS keywords,
				article_text,
				author_id,
				CONCAT(user_firstname, ' ', user_lastname) AS author_fullname	
			FROM article_with_keywords awk
			JOIN app_user au ON awk.author_id = au.user_id
			JOIN research_area ra ON ra.area_id = article_research_area
			WHERE (SELECT submission_id FROM get_submission_period()) = submission_id	
			""";
		if (authorId.HasValue)
		{
			sql += "\nAND awk.author_id = @author_id";
		}
		try
		{

			using var cmd = _dataSource.CreateCommand(sql);
			if (authorId.HasValue) cmd.Parameters.AddWithValue("author_id", authorId);
			using NpgsqlDataReader reader = cmd.ExecuteReader();
			while (reader.Read())
			{
				result.Add(new Article()
				{
					Id = reader.GetGuid(0),
					Title = reader.GetString(1),
					Type = reader.GetString(2),
					Area = reader.GetString(3),
					Keywords = reader.GetString(4).TrimEnd(','),
					Text = reader.GetString(5),
					AuthorId = reader.GetGuid(6),
					AuthorFullname = reader.GetString(7),
				});
			}
			return result;
		}
		catch (PostgresException e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e, ExceptionFormats.NoStackTrace));
			return [];
		}
		catch (Exception e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e));
			return [];
		}
	}

	public List<(Article article, int neededReviewers)> GetArticlesThatNeedsReviewers(Guid? authorId = null)
	{
		List<(Article, int)> result = [];
		string sql =
			"""
			SELECT
				awk.article_id,
				article_title,
				article_type,
				area_id,
				area_name,
				CONCAT(keyword_a, ',', keyword_b, ',', keyword_c, ',', keyword_d) AS keywords,
				article_text,
				author_id,
				CONCAT(user_firstname, ' ', user_lastname) AS author_fullname	,
				2 - COUNT(reviewer_id) AS needed_reviewers
			FROM article_with_keywords awk
			JOIN app_user au ON awk.author_id = au.user_id
			JOIN research_area ra ON ra.area_id = article_research_area
			LEFT JOIN article_reviewer ar ON awk.article_id = ar.article_id
			WHERE (SELECT submission_id FROM get_submission_period()) = submission_id	
			GROUP BY
				awk.article_id,
				article_title,
				article_type,
				area_id,
				area_name,
				keywords,
				article_text,
				author_id,
				author_fullname
			""";
		if (authorId.HasValue)
		{
			sql += "\nAND awk.author_id = @author_id";
		}
		try
		{

			using var cmd = _dataSource.CreateCommand(sql);
			if (authorId.HasValue) cmd.Parameters.AddWithValue("author_id", authorId);
			using NpgsqlDataReader reader = cmd.ExecuteReader();
			while (reader.Read())
			{
				var article = new Article()
				{
					Id = reader.GetGuid(0),
					Title = reader.GetString(1),
					Type = reader.GetString(2),
					AreaId = reader.GetGuid(3),
					Area = reader.GetString(4),
					Keywords = reader.GetString(5).TrimEnd(','),
					Text = reader.GetString(6),
					AuthorId = reader.GetGuid(7),
					AuthorFullname = reader.GetString(8),
				};
				result.Add((article, reader.GetInt32(9)));
			}
			return result;
		}
		catch (PostgresException e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e, ExceptionFormats.NoStackTrace));
			return [];
		}
		catch (Exception e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e));
			return [];
		}
	}

	public List<ArticleWithStatus> GetArticlesWithStatus(Guid? authorId = null)
	{
		List<ArticleWithStatus> result = [];
		string sql =
			"""
			SELECT
				awk.article_id,
				article_title,
				article_type,
				area_name,
				CONCAT(keyword_a, ',', keyword_b, ',', keyword_c, ',', keyword_d) AS keywords,
				article_text,
				author_id,
				CONCAT(user_firstname, ' ', user_lastname) AS author_fullname,
				article_review_status,
				comment_a,
				comment_b			
			FROM article_with_keywords awk
			JOIN article_status ank ON awk.article_id = ank.article_id
			JOIN app_user au ON awk.author_id = au.user_id
			JOIN research_area ra ON ra.area_id = article_research_area
			WHERE (SELECT submission_id FROM get_submission_period()) = submission_id	
			""";
		if (authorId.HasValue)
		{
			sql += "\nAND awk.author_id = @author_id";
		}
		try
		{
			using var cmd = _dataSource.CreateCommand(sql);
			if (authorId.HasValue) cmd.Parameters.AddWithValue("author_id", authorId);
			using NpgsqlDataReader reader = cmd.ExecuteReader();
			while (reader.Read())
			{
				result.Add(new ArticleWithStatus()
				{
					Id = reader.GetGuid(0),
					Title = reader.GetString(1),
					Type = reader.GetString(2),
					Area = reader.GetString(3),
					Keywords = reader.GetString(4).TrimEnd(','),
					Text = reader.GetString(5),
					AuthorId = reader.GetGuid(6),
					AuthorFullname = reader.GetString(7),
					Status = reader.GetString(8),
					CommentA = reader.IsDBNull(9) ? "no comment yet" : reader.GetString(9),
					CommentB = reader.IsDBNull(10) ? "no comment yet" : reader.GetString(10)
				});
			}
			return result;
		}
		catch (PostgresException e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e, ExceptionFormats.NoStackTrace));
			return [];
		}
		catch (Exception e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e));
			return [];
		}
	}

	public List<ArticleWithStatus> GetAssignedArticles(Guid reviewerId)
	{
		List<ArticleWithStatus> result = [];
		const string sql =
			"""
			SELECT
				awk.article_id,
				article_title,
				article_type,
				area_name,
				CONCAT(keyword_a, ',', keyword_b, ',', keyword_c, ',', keyword_d) AS keywords,
				article_text,
				author_id,
				CONCAT(user_firstname, ' ', user_lastname) AS author_fullname,
				article_review_status
			FROM article_with_keywords awk
			JOIN article_status ank ON awk.article_id = ank.article_id
			JOIN app_user au ON awk.author_id = au.user_id
			JOIN research_area ra ON ra.area_id = article_research_area
			JOIN article_reviewer ar ON awk.article_id = ar.article_id
			JOIN reviewer r ON ar.reviewer_id = r.reviewer_id
			WHERE (SELECT submission_id FROM get_submission_period()) = awk.submission_id
			AND article_review_status = 'PENDING'
			AND review_status = 'PENDING'
			AND r.user_id = @reviewer_user_id
			ORDER BY article_title
			""";
		try
		{
			using var cmd = _dataSource.CreateCommand(sql);
			cmd.Parameters.AddWithValue("reviewer_user_id", reviewerId);
			using NpgsqlDataReader reader = cmd.ExecuteReader();
			while (reader.Read())
			{
				result.Add(new ArticleWithStatus()
				{
					Id = reader.GetGuid(0),
					Title = reader.GetString(1),
					Type = reader.GetString(2),
					Area = reader.GetString(3),
					Keywords = reader.GetString(4).TrimEnd(','),
					Text = reader.GetString(5),
					AuthorId = reader.GetGuid(6),
					AuthorFullname = reader.GetString(7),
					Status = reader.GetString(8),
					CommentA = "",
					CommentB = ""
				});
			}
			return result;
		}
		catch (PostgresException e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e, ExceptionFormats.NoStackTrace));
			return [];
		}
		catch (Exception e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e));
			return [];
		}
	}

	public abstract record Filter
	{
		public record Year(int Value) : Filter;
		public record Title(string Value) : Filter;
		public record Type(string Value) : Filter;
		public record Area(string Value) : Filter;
		public record Keyword(string Value) : Filter;
		public record Status(string Value) : Filter;
	}

	public List<ArticleWithStatusAndYear> GetAndFilterArticles(Filter articleFilter)
	{
		StringBuilder sqlBuilder = new StringBuilder();
		sqlBuilder.Append(@"
				SELECT
					a.article_id,
					EXTRACT(YEAR FROM sp.submission_start_date) AS year,
					a.article_title,
					a.article_type,
					ra.area_name,
					COALESCE(STRING_AGG(ak.keyword_name, ', ' ORDER BY ak.keyword_name),'No keywords') AS keywords,
					a.article_text,
					CONCAT(au.user_firstname, ' ', au.user_lastname) AS fullname,
					ast.article_review_status,
					ast.comment_a,
					ast.comment_b
				FROM article a
				JOIN article_status ast ON a.article_id = ast.article_id
				JOIN app_user au ON a.author_id = au.user_id
				JOIN research_area ra ON a.article_research_area = ra.area_id
				JOIN submission_period sp ON a.submission_id = sp.submission_id
				LEFT JOIN article_keyword ak ON a.article_id = ak.article_id
			");
		sqlBuilder.Append(articleFilter switch
		{
			Filter.Year _ => "\nWHERE EXTRACT(YEAR FROM sp.submission_start_date) = @filter\n",
			Filter.Title _ => "\nWHERE a.article_title ILIKE @filter\n",
			Filter.Type _ => "\nWHERE a.article_type = @filter\n",
			Filter.Area _ => "\nWHERE ra.area_name = @filter\n",
			Filter.Keyword _ => "\nWHERE a.article_id IN (SELECT DISTINCT article_id FROM article_keyword ak JOIN keyword k ON ak.keyword_name = k.keyword_name WHERE k.keyword_name ILIKE @filter)\n",
			Filter.Status _ => "\nWHERE ast.article_review_status = @filter\n",
			_ => "",
		});

		sqlBuilder.Append(@"
				GROUP BY
					a.article_id,
					year,
					a.article_title,
					a.article_type,
					ra.area_name,
					a.article_text,
					fullname,
					ast.article_review_status,
					ast.comment_a,
					ast.comment_b
				ORDER BY year, ra.area_name, fullname, a.article_title;
				");

		List<ArticleWithStatusAndYear> result = [];
		try
		{
			using var cmd = _dataSource.CreateCommand(sqlBuilder.ToString());
			switch (articleFilter)
			{
				case Filter.Year y: cmd.Parameters.AddWithValue("filter", y.Value); break;
				case Filter.Title t: cmd.Parameters.AddWithValue("filter", $"%{t.Value}%"); break;
				case Filter.Type ty: cmd.Parameters.AddWithValue("filter", ty.Value); break;
				case Filter.Area a: cmd.Parameters.AddWithValue("filter", a.Value); break;
				case Filter.Keyword k: cmd.Parameters.AddWithValue("filter", $"%{k.Value}%"); break;
				case Filter.Status s: cmd.Parameters.AddWithValue("filter", s.Value); break;
			}
			using NpgsqlDataReader reader = cmd.ExecuteReader();
			while (reader.Read())
			{
				result.Add(new ArticleWithStatusAndYear()
				{
					Id = reader.GetGuid(0),
					Year = reader.GetInt32(1),
					Title = reader.GetString(2),
					Type = reader.GetString(3),
					Area = reader.GetString(4),
					Keywords = reader.GetString(5),
					Text = reader.GetString(6),
					AuthorFullname = reader.GetString(7),
					Status = reader.GetString(8),
					CommentA = reader.IsDBNull(9) ? "No reviewer assigned" : reader.GetString(9),
					CommentB = reader.IsDBNull(10) ? "No reviewer assigned" : reader.GetString(10),
				});
			}
			return result;
		}
		catch (PostgresException e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e, ExceptionFormats.NoStackTrace));
			return [];
		}
		catch (Exception e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e));
			return [];
		}
	}

	public (List<User> authors, List<User> potentialReviewers)? GetAuthorsAndPotenitalReviewers()
	{
		List<User> authors = [];
		List<User> potentialReviewers = [];
		const string sql =
			"""
			SELECT
				user_id,
				user_email,
				user_firstname,
				user_lastname,
				user_phone_country_prefix,
				user_phonenumber,
				user_affiliation,
				COUNT(a.article_id) AS article_count
			FROM
				app_user u
			LEFT JOIN article a ON a.author_id = u.user_id
			WHERE 
				u.user_id NOT IN (SELECT user_id FROM super_user) AND
				u.user_id NOT IN (SELECT user_id FROM reviewer r WHERE r.submission_id = (SELECT submission_id FROM get_submission_period())) AND
				(a.submission_id = (SELECT submission_id FROM get_submission_period()) OR a.submission_id IS NULL) 
			GROUP BY 
				u.user_id,
				u.user_email,
				u.user_firstname,
				u.user_lastname,
				u.user_phone_country_prefix,
				u.user_phonenumber,
				u.user_affiliation
			ORDER BY article_count DESC
		""";
		try
		{

			using var cmd = _dataSource.CreateCommand(sql);
			using NpgsqlDataReader reader = cmd.ExecuteReader();
			while (reader.Read())
			{
				var newUser = new User()
				{
					Id = reader.GetGuid(0),
					Email = reader.GetString(1),
					FirstName = reader.GetString(2),
					LastName = reader.GetString(3),
					PhoneCountryCode = reader.GetString(4),
					PhoneNumber = reader.GetString(5),
					Affiliation = reader.GetString(6)
				};
				int articleCount = reader.GetInt32(7);
				if (articleCount > 0)
					authors.Add(newUser);
				else
					potentialReviewers.Add(newUser);
			}

			return (authors, potentialReviewers);
		}
		catch (PostgresException e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e, ExceptionFormats.NoStackTrace));
			return null;
		}
		catch (Exception e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e));
			return null;
		}
	}

	public bool AddReviewer(Guid adminId, Guid reviewerId)
	{
		const string sql = "CALL set_user_as_reviewer(@admin_id, @reviewer_id)";

		try
		{
			using NpgsqlConnection conn = _dataSource.OpenConnection();
			using NpgsqlTransaction transaction = conn.BeginTransaction();
			using NpgsqlCommand cmd = new(sql, conn, transaction);
			cmd.Parameters.AddWithValue("admin_id", adminId);
			cmd.Parameters.AddWithValue("reviewer_id", reviewerId);
			cmd.ExecuteNonQuery();
			transaction.Commit();
			return true;
		}
		catch (PostgresException e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e, ExceptionFormats.NoStackTrace));
			return false;
		}
		catch (Exception e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e));
			return false;
		}

	}
	public bool RemoveReviewer(Guid adminId, Guid reviewerId)
	{
		const string sql = "CALL remove_reviewer(@admin_id, @reviewer_id)";

		try
		{
			using NpgsqlConnection conn = _dataSource.OpenConnection();
			using NpgsqlTransaction transaction = conn.BeginTransaction();
			using NpgsqlCommand cmd = new(sql, conn, transaction);
			cmd.Parameters.AddWithValue("admin_id", adminId);
			cmd.Parameters.AddWithValue("reviewer_id", reviewerId);
			cmd.ExecuteNonQuery();
			transaction.Commit();
			return true;
		}
		catch (PostgresException e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e, ExceptionFormats.NoStackTrace));
			return false;
		}
		catch (Exception e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e));
			return false;
		}
	}

	public bool AssignReviewer(Guid adminId, Guid reviewerId, Guid articleId)
	{
		const string sql = "CALL assign_reviewer_to_article(@admin_id, @reviewer_id, @article_id)";

		try
		{
			using NpgsqlConnection conn = _dataSource.OpenConnection();
			using NpgsqlTransaction transaction = conn.BeginTransaction();
			using NpgsqlCommand cmd = new(sql, conn, transaction);
			cmd.Parameters.AddWithValue("admin_id", adminId);
			cmd.Parameters.AddWithValue("reviewer_id", reviewerId);
			cmd.Parameters.AddWithValue("article_id", articleId);
			cmd.ExecuteNonQuery();
			transaction.Commit();
			return true;
		}
		catch (PostgresException e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e, ExceptionFormats.NoStackTrace));
			return false;
		}
		catch (Exception e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e));
			return false;
		}
	}



	public List<User> GetReviewersWithResearchArea(Guid researchAreaId)
	{
		List<User> reviewers = [];
		const string sql =
			"""
			SELECT
				u.user_id,
				u.user_email,
				u.user_firstname,
				u.user_lastname,
				u.user_phone_country_prefix,
				u.user_phonenumber,
				u.user_affiliation
			FROM
				app_user u
			JOIN user_research_area ura ON u.user_id = ura.user_id
			WHERE 
				u.user_id NOT IN (SELECT user_id FROM super_user) AND
				u.user_id IN (SELECT user_id FROM reviewer WHERE submission_id = (SELECT submission_id FROM get_submission_period())) AND
				ura.area_id = @research_area_id
		""";
		try
		{

			using var cmd = _dataSource.CreateCommand(sql);
			cmd.Parameters.AddWithValue("research_area_id", researchAreaId);
			using NpgsqlDataReader reader = cmd.ExecuteReader();
			while (reader.Read())
			{
				reviewers.Add(new User()
				{
					Id = reader.GetGuid(0),
					Email = reader.GetString(1),
					FirstName = reader.GetString(2),
					LastName = reader.GetString(3),
					PhoneCountryCode = reader.GetString(4),
					PhoneNumber = reader.GetString(5),
					Affiliation = reader.GetString(6)
				});
			}

			return reviewers;
		}
		catch (PostgresException e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e, ExceptionFormats.NoStackTrace));
			return [];
		}
		catch (Exception e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e));
			return [];
		}
	}

	public List<Guid> GetAssignedReviewerIds(Guid articleId)
	{
		List<Guid> ids = [];
		const string sql =
			"""
			SELECT
				u.user_id
			FROM
				app_user u
			JOIN reviewer r ON u.user_id = r.user_id
			JOIN article_reviewer ar ON r.reviewer_id = ar.reviewer_id
			WHERE ar.article_id = @article_id;
			""";
		try
		{
			using var cmd = _dataSource.CreateCommand(sql);
			cmd.Parameters.AddWithValue("article_id", articleId);
			using NpgsqlDataReader reader = cmd.ExecuteReader();
			while (reader.Read())
				ids.Add(reader.GetGuid(0));
			return ids;
		}
		catch (PostgresException e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e, ExceptionFormats.NoStackTrace));
			return [];
		}
		catch (Exception e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e));
			return [];
		}

	}



	public List<User> GetReviewers()
	{
		List<User> reviewers = [];
		const string sql =
			"""
			SELECT
				user_id,
				user_email,
				user_firstname,
				user_lastname,
				user_phone_country_prefix,
				user_phonenumber,
				user_affiliation
			FROM
				app_user u
			WHERE 
				u.user_id NOT IN (SELECT user_id FROM super_user) AND
				u.user_id IN (SELECT user_id FROM reviewer WHERE submission_id = (SELECT submission_id FROM get_submission_period()))
		""";
		try
		{

			using var cmd = _dataSource.CreateCommand(sql);
			using NpgsqlDataReader reader = cmd.ExecuteReader();
			while (reader.Read())
			{
				reviewers.Add(new User()
				{
					Id = reader.GetGuid(0),
					Email = reader.GetString(1),
					FirstName = reader.GetString(2),
					LastName = reader.GetString(3),
					PhoneCountryCode = reader.GetString(4),
					PhoneNumber = reader.GetString(5),
					Affiliation = reader.GetString(6)
				});
			}

			return reviewers;
		}
		catch (PostgresException e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e, ExceptionFormats.NoStackTrace));
			return [];
		}
		catch (Exception e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e));
			return [];
		}
	}

	public bool CheckReviewer(Guid id)
	{
		const string sql = """
			SELECT
				reviewer.user_id
			FROM
				reviewer
			WHERE
				reviewer.user_id = @u_id AND submission_id = (SELECT submission_id FROM get_submission_period());
			""";
		try
		{
			using NpgsqlCommand cmd = _dataSource.CreateCommand(sql);
			cmd.Parameters.AddWithValue("u_id", id);
			using NpgsqlDataReader reader = cmd.ExecuteReader();

			Guid? result_id = null;
			if (reader.Read())
			{
				result_id = reader.GetGuid(0);
			}

			return result_id.HasValue;
		}
		catch (PostgresException e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e, ExceptionFormats.NoStackTrace));
			return false;
		}
		catch (Exception e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e));
			return false;
		}
	}
	public bool ReviewArticle(Guid reviewerId, Guid articleId, string commentString, bool isApproved)
	{

		const string sql = "CALL review_article(@reviewer_id, @article_id, @comment, @approved)";

		try
		{
			using NpgsqlConnection conn = _dataSource.OpenConnection();
			using NpgsqlTransaction transaction = conn.BeginTransaction();
			using NpgsqlCommand cmd = new(sql, conn, transaction);
			cmd.Parameters.AddWithValue("reviewer_id", reviewerId);
			cmd.Parameters.AddWithValue("article_id", articleId);
			cmd.Parameters.AddWithValue("comment", commentString);
			cmd.Parameters.AddWithValue("approved", isApproved);

			cmd.ExecuteNonQuery();
			transaction.Commit();

			return true;
		}
		catch (PostgresException e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e, ExceptionFormats.NoStackTrace));
			return false;
		}
		catch (Exception e)
		{
			_controller.ErrorMessage(() => AnsiConsole.WriteException(e));
			return false;
		}
	}

	public void Dispose() => _dataSource.Dispose();
	public Database(Controller controller, IConfiguration config)
	{
		_controller = controller;
		if (!int.TryParse(config["ResearchConference:Port"], out int port)) port = 5432;
		var connectionString = new NpgsqlConnectionStringBuilder
		{
			Username = config["ResearchConference:Username"],
			Password = config["ResearchConference:Password"],
			Host = config["ResearchConference:Host"],
			Port = port,
			Database = config["ResearchConference:Database"]
		};
		_dataSource = NpgsqlDataSource.Create(connectionString);
	}
	private readonly Controller _controller;
	private readonly NpgsqlDataSource _dataSource;
}
