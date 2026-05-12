using Godot;

public partial class CountdownMode : BaseSnakeMode
{
	private const float CountdownDuration = 60f;

	private const int OneStarScore = 10;
	private const int TwoStarScore = 20;
	private const int ThreeStarScore = 35;

	private float _timeRemaining = CountdownDuration;

	protected override string ModeTitle => "COUNTDOWN MODE";

	protected override string StartDescription =>
		"Press Enter / Space to Start\n\n" +
		"Score as much as possible in 60 seconds.\n\n" +
		"Move: Arrow Keys / WASD\n" +
		"Press M to return to menu";

	protected override void OnModeReset()
	{
		_timeRemaining = CountdownDuration;
	}

	protected override float GetInitialMoveInterval()
	{
		return 0.12f;
	}

	protected override void OnModeProcess(float deltaTime, ref bool needUpdateUi)
	{
		_timeRemaining -= deltaTime;

		if (_timeRemaining <= 0f)
		{
			_timeRemaining = 0f;
			EndGame(GameEndReason.TimeUp);
			return;
		}

		needUpdateUi = true;
	}

	protected override string GetModeRuleText()
	{
		// Top HUD is usually a normal Label, so do not use BBCode here.
		return $"    Time: {_timeRemaining:0.0}s";
	}

	protected override string BuildResultText()
	{
		int stars = GetStars();

		string title = EndReason == GameEndReason.TimeUp
			? "TIME UP"
			: "GAME OVER";

		return
			$"{title}\n\n" +
			$"Final Score: {Score}\n" +
			$"Stars: {GetStarText(stars)}\n" +
			$"Max Combo: {MaxCombo}\n\n" +
			"R / Enter / Space : Retry\n" +
			"M : Menu";
	}

	private int GetStars()
	{
		if (Score >= ThreeStarScore)
		{
			return 3;
		}

		if (Score >= TwoStarScore)
		{
			return 2;
		}

		if (Score >= OneStarScore)
		{
			return 1;
		}

		return 0;
	}

	private string GetStarText(int stars)
	{
		return stars switch
		{
			3 => "★★★",
			2 => "★★☆",
			1 => "★☆☆",
			_ => "☆☆☆"
		};
	}

	private int GetNextStarScore()
	{
		int stars = GetStars();

		if (stars == 0)
		{
			return OneStarScore;
		}

		if (stars == 1)
		{
			return TwoStarScore;
		}

		if (stars == 2)
		{
			return ThreeStarScore;
		}

		return ThreeStarScore;
	}

	private int GetScoreNeededForNextStar()
	{
		if (GetStars() >= 3)
		{
			return 0;
		}

		return Mathf.Max(GetNextStarScore() - Score, 0);
	}

	private string GetTimeColor()
	{
		if (_timeRemaining <= 10f)
		{
			return "#FF5A5A";
		}

		if (_timeRemaining <= 30f)
		{
			return "#FFD65A";
		}

		return "#7CFF8A";
	}

	private string GetTimeStatusText()
	{
		if (State == GameState.GameOver)
		{
			int stars = GetStars();

			if (stars >= 3)
			{
				return "[color=#7CFF8A][b]Excellent run![/b][/color]";
			}

			if (stars == 2)
			{
				return "[color=#FFD65A][b]Close to 3 stars.[/b][/color]";
			}

			if (stars == 1)
			{
				return "[color=#FFD65A][b]Good start. Push faster next run.[/b][/color]";
			}

			return "[color=#FF8A5A][b]Try building combo earlier.[/b][/color]";
		}

		if (_timeRemaining <= 10f)
		{
			return "[color=#FF5A5A][b]HURRY UP![/b][/color]";
		}

		if (_timeRemaining <= 30f)
		{
			return "[color=#FFD65A][b]Keep pushing.[/b][/color]";
		}

		return "[color=#7CFF8A][b]Build combo early.[/b][/color]";
	}

	private string GetStarTargetText()
	{
		return
			$"★☆☆  {OneStarScore}+\n" +
			$"★★☆  {TwoStarScore}+\n" +
			$"★★★  {ThreeStarScore}+";
	}

	private string GetCountdownBar()
	{
		int totalBlocks = 12;
		float ratio = Mathf.Clamp(_timeRemaining / CountdownDuration, 0f, 1f);
		int filledBlocks = Mathf.RoundToInt(ratio * totalBlocks);

		string filled = new string('█', filledBlocks);
		string empty = new string('░', totalBlocks - filledBlocks);

		return filled + empty;
	}

	protected override string GetSidePanelText()
	{
		if (State == GameState.GameOver)
		{
			return GetResultSidePanelText();
		}

		return GetPlayingSidePanelText();
	}

	private string GetPlayingSidePanelText()
	{
		return
			"[font_size=24][b][color=#FFD65A]COUNTDOWN[/color][/b][/font_size]\n\n" +

			"[font_size=17][b]Goal[/b][/font_size]\n" +
			"Score as much as possible in [color=#FFD65A]60s[/color].\n" +

			"[font_size=17][b]Time[/b][/font_size]\n" +
			$"[color={GetTimeColor()}]{GetCountdownBar()}[/color]\n" +
			$"[color={GetTimeColor()}]{_timeRemaining:0.0}s[/color] left\n" +

			"[font_size=17][b]Star Targets[/b][/font_size]\n" +
			$"{GetStarTargetText()}\n" +

			"[font_size=17][b]Current Run[/b][/font_size]\n" +
			$"Score: [color=#FFD65A]{Score}[/color]\n" +
			$"Stars: {GetStarText(GetStars())}\n" +
			$"Combo: [color=#7CFF8A]{Combo}[/color]\n" +

			"[font_size=17][b]Status[/b][/font_size]\n" +
			GetTimeStatusText();
	}

	private string GetResultSidePanelText()
	{
		int stars = GetStars();

		string nextGoalText = stars >= 3
			? "You reached the highest rating."
			: $"Need [color=#FFD65A]{GetScoreNeededForNextStar()}[/color] more for next star.";

		return
			"[font_size=24][b][color=#FFD65A]RESULT[/color][/b][/font_size]\n\n" +

			"[font_size=17][b]Final Rating[/b][/font_size]\n" +
			$"Stars: {GetStarText(stars)}\n" +
			$"Final Score: [color=#FFD65A]{Score}[/color]\n\n" +

			"[font_size=17][b]Run Stats[/b][/font_size]\n" +
			$"Max Combo: [color=#7CFF8A]{MaxCombo}[/color]\n" +
			$"Food Eaten: {FoodEatenCount}\n\n" +

			"[font_size=17][b]Next Goal[/b][/font_size]\n" +
			$"{nextGoalText}\n\n" +

			"[font_size=17][b]Action[/b][/font_size]\n" +
			"R / Enter / Space : Retry\n" +
			"M : Menu";
	}
}
