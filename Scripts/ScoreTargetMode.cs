using Godot;

public partial class ScoreTargetMode : BaseSnakeMode
{
	private const int TargetScore = 50;

	protected override string ModeTitle => "SCORE TARGET MODE";

	protected override string StartDescription =>
		"Press Enter / Space to Start\n\n" +
		$"Reach {TargetScore} score to clear the stage.\n\n" +
		"Move: Arrow Keys / WASD\n" +
		"Press M to return to menu";

	protected override float GetInitialMoveInterval()
	{
		return 0.13f;
	}

	protected override void OnScoreChanged(int scoreGain)
	{
		if (Score >= TargetScore)
		{
			EndGame(GameEndReason.TargetReached);
		}
	}

	protected override string GetModeRuleText()
	{
		return $"    Target: {Score}/{TargetScore}";
	}

	protected override string BuildResultText()
	{
		if (EndReason == GameEndReason.TargetReached)
		{
			return
				"STAGE CLEAR\n\n" +
				$"Final Score: {Score}\n" +
				$"Target: {TargetScore}\n" +
				$"Max Combo: {MaxCombo}\n\n" +
				"R / Enter / Space : Retry\n" +
				"M : Menu";
		}

		return
			"FAILED\n\n" +
			$"Final Score: {Score}\n" +
			$"Progress: {GetProgressPercent():0}%\n" +
			$"Need: {GetRemainingScore()} more\n\n" +
			"R / Enter / Space : Retry\n" +
			"M : Menu";
	}

	private int GetRemainingScore()
	{
		return Mathf.Max(TargetScore - Score, 0);
	}

	private float GetProgressPercent()
	{
		return Mathf.Clamp((float)Score / TargetScore * 100f, 0f, 100f);
	}

	private string GetProgressColor()
	{
		float progress = GetProgressPercent();

		if (progress >= 80f)
		{
			return "#7CFF8A";
		}

		if (progress >= 50f)
		{
			return "#FFD65A";
		}

		return "#FF8A5A";
	}

	private string GetProgressStatusText()
	{
		float progress = GetProgressPercent();

		if (progress >= 100f)
		{
			return "[color=#7CFF8A][b]TARGET REACHED![/b][/color]";
		}

		if (progress >= 80f)
		{
			return "[color=#7CFF8A][b]Almost there.[/b][/color]";
		}

		if (progress >= 50f)
		{
			return "[color=#FFD65A][b]Good pace.[/b][/color]";
		}

		return "[color=#FF8A5A][b]Build score quickly.[/b][/color]";
	}

	private string GetProgressBar()
	{
		int totalBlocks = 12;
		int filledBlocks = Mathf.RoundToInt(GetProgressPercent() / 100f * totalBlocks);
		filledBlocks = Mathf.Clamp(filledBlocks, 0, totalBlocks);

		string filled = new string('█', filledBlocks);
		string empty = new string('░', totalBlocks - filledBlocks);

		return filled + empty;
	}

	protected override string GetSidePanelText()
	{
		string progressColor = GetProgressColor();

		return
			"[font_size=24][b][color=#7CFF8A]SCORE TARGET[/color][/b][/font_size]\n\n" +

			"[font_size=17][b]Goal[/b][/font_size]\n" +
			$"Reach [color=#FFD65A]{TargetScore}[/color] score before crashing.\n" +

			"[font_size=17][b]Progress[/b][/font_size]\n" +
			$"[color={progressColor}]{GetProgressBar()}[/color]\n" +
			$"[color={progressColor}]{GetProgressPercent():0}%[/color] complete\n" +
			$"Need [color=#FFD65A]{GetRemainingScore()}[/color] more score\n" +

			"[font_size=17][b]Run Stats[/b][/font_size]\n" +
			$"Combo: [color=#7CFF8A]{Combo}[/color]\n" +
			$"Max Combo: {MaxCombo}\n" +
			$"Food Eaten: {FoodEatenCount}\n";
	}
}
