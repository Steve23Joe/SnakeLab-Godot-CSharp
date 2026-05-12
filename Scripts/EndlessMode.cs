using Godot;

public partial class EndlessMode : BaseSnakeMode
{
	protected override string ModeTitle => "ENDLESS MODE";

	protected override string StartDescription =>
		"Press Enter / Space to Start\n\n" +
		"Move: Arrow Keys / WASD\n" +
		"Press M to return to menu";

	protected override string BuildResultText()
	{
		return
			"GAME OVER\n\n" +
			$"Final Score: {Score}\n" +
			$"Max Combo: {MaxCombo}\n" +
			$"Food Eaten: {FoodEatenCount}\n\n" +
			"R / Enter / Space : Retry\n" +
			"M : Menu";
	}

	protected override string GetSidePanelText()
	{
		return
			"[font_size=24][b][color=#7CFF8A]ENDLESS MODE[/color][/b][/font_size]\n\n" +

			"[font_size=17][b]Goal[/b][/font_size]\n" +
			"Keep the snake alive and push the score higher.\n" +

			"[font_size=17][b]Core Loop[/b][/font_size]\n" +
			"Eat → Grow → Faster → Less Space\n" +

			"[font_size=17][b]Scoring[/b][/font_size]\n" +
			"Normal Bean: [color=#FFD65A]+1[/color]\n" +
			"Golden Bean: [color=#FFD65A]+5[/color]\n" +
			"Combo Bonus: x2 / x3 / x4\n" +

			"[font_size=17][b]Run Focus[/b][/font_size]\n" +
			GetRunFocusText();
	}

	private string GetRunFocusText()
	{
		if (CurrentFoodType == FoodType.Golden)
		{
			return
				$"[color=#FFD65A][b]Golden bean active![/b][/color]\n" +
				$"Time left: {GoldenFoodTimer:0.0}s\n" +
				"Take it only if the route is safe.";
		}

		if (Combo >= 10)
		{
			return
				"[color=#7CFF8A][b]High combo![/b][/color]\n" +
				"Keep chaining beans for big score gains.";
		}

		if (Score >= 40)
		{
			return
				"[color=#FF8A5A][b]High speed zone.[/b][/color]\n" +
				"Plan turns early and avoid tight corners.";
		}

		if (Score >= 20)
		{
			return
				"[color=#FFD65A][b]Mid run pressure.[/b][/color]\n" +
				"Leave an escape route before chasing food.";
		}

		return
			"[color=#7CFF8A][b]Build safely.[/b][/color]\n" +
			"Grow the snake and prepare for faster movement.";
	}
}
