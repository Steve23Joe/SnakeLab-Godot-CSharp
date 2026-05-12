using Godot;
using System.Collections.Generic;

public abstract partial class BaseSnakeMode : Node2D
{
	protected enum GameState
	{
		StartScreen,
		Playing,
		Paused,
		GameOver
	}

	protected enum FoodType
	{
		Normal,
		Golden
	}

	protected enum GameEndReason
	{
		Death,
		TimeUp,
		TargetReached
	}

	protected const int GridWidth = 20;
	protected const int GridHeight = 15;
	protected const int CellSize = 28;

	protected const float BaseMoveInterval = 0.14f;
	protected const float MinMoveInterval = 0.065f;
	protected const float SpeedDecreasePerLevel = 0.008f;
	protected const int ScorePerSpeedLevel = 8;

	protected const float ComboWindowSeconds = 3.0f;

	protected const float GoldenFoodChance = 0.22f;
	protected const float GoldenFoodLifetime = 5.0f;
	protected const int NormalFoodBaseScore = 1;
	protected const int GoldenFoodBaseScore = 5;

	protected readonly Vector2 BoardOrigin = new Vector2(40, 90);
	protected readonly RandomNumberGenerator Rng = new RandomNumberGenerator();
	protected readonly Vector2 SidePanelOrigin = new Vector2(640, 90);
	protected readonly Vector2 SidePanelSize = new Vector2(300, 420);



	protected readonly List<Vector2I> Snake = new List<Vector2I>();

	protected Vector2I Direction = new Vector2I(1, 0);
	protected Vector2I NextDirection = new Vector2I(1, 0);
	protected Vector2I Food;
	protected FoodType CurrentFoodType = FoodType.Normal;

	protected int Score = 0;
	protected int Combo = 0;
	protected int MaxCombo = 0;
	protected int FoodEatenCount = 0;

	protected float ComboTimer = 0f;
	protected float GoldenFoodTimer = 0f;

	protected GameState State = GameState.StartScreen;
	protected GameEndReason EndReason = GameEndReason.Death;

	protected Timer MoveTimer;
	protected Label ScoreLabel;
	protected Label MessageLabel;
	protected RichTextLabel SideInfoLabel;

	protected AudioStreamPlayer MenuMusicPlayer;
	protected AudioStreamPlayer GameMusicPlayer;
	protected AudioStreamPlayer EatSoundPlayer;

	protected virtual string ModeTitle => "SNAKE MODE";

	protected virtual string StartDescription =>
		"Press Enter / Space to Start\n\n" +
		"Move: Arrow Keys / WASD\n" +
		"Golden Bean: limited-time bonus food\n" +
		"Combo: eat quickly to gain score multiplier\n\n" +
		"Press M to return to menu";

	public override void _Ready()
	{
		Rng.Randomize();

		CreateUi();
		CreateMoveTimer();
		CreateAudioPlayers();

		ShowStartScreen();
	}

	public override void _Process(double delta)
	{
		if (State != GameState.Playing)
		{
			return;
		}

		float deltaTime = (float)delta;
		bool needUpdateUi = false;

		if (Combo > 0)
		{
			ComboTimer -= deltaTime;

			if (ComboTimer <= 0f)
			{
				Combo = 0;
				ComboTimer = 0f;
				needUpdateUi = true;
			}
		}

		if (CurrentFoodType == FoodType.Golden)
		{
			GoldenFoodTimer -= deltaTime;

			if (GoldenFoodTimer <= 0f)
			{
				SpawnFood(forceNormalFood: true);
				needUpdateUi = true;
				QueueRedraw();
			}
			else
			{
				needUpdateUi = true;
			}
		}

		OnModeProcess(deltaTime, ref needUpdateUi);

		if (needUpdateUi && State == GameState.Playing)
		{
			UpdateScoreLabel();
		}
	}

	protected virtual void OnModeProcess(float deltaTime, ref bool needUpdateUi)
	{
	}

	private void CreateUi()
	{
		ScoreLabel = new Label();
		ScoreLabel.Position = new Vector2(40, 20);
		ScoreLabel.Size = new Vector2(900, 56);
		ScoreLabel.AddThemeFontSizeOverride("font_size", 17);
		ScoreLabel.AddThemeColorOverride("font_color", new Color(0.95f, 0.95f, 0.95f));
		AddChild(ScoreLabel);

		MessageLabel = new Label();
		MessageLabel.Position = BoardOrigin + new Vector2(30, 90);
		MessageLabel.Size = new Vector2(GridWidth * CellSize - 60, 260);
		MessageLabel.HorizontalAlignment = HorizontalAlignment.Center;
		MessageLabel.VerticalAlignment = VerticalAlignment.Center;
		MessageLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		MessageLabel.AddThemeFontSizeOverride("font_size", 22);
		MessageLabel.AddThemeColorOverride("font_color", new Color(0.96f, 0.96f, 0.96f));
		MessageLabel.ZIndex = 10;
		AddChild(MessageLabel);

		SideInfoLabel = new RichTextLabel();
		SideInfoLabel.Position = SidePanelOrigin + new Vector2(18, 18);
		SideInfoLabel.Size = SidePanelSize - new Vector2(36, 36);
		SideInfoLabel.BbcodeEnabled = true;
		SideInfoLabel.ScrollActive = false;
		SideInfoLabel.FitContent = false;
		SideInfoLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		SideInfoLabel.AddThemeFontSizeOverride("normal_font_size", 15);
		SideInfoLabel.AddThemeColorOverride("default_color", new Color(0.90f, 0.90f, 0.92f));
		SideInfoLabel.AddThemeConstantOverride("line_separation", 6);
		SideInfoLabel.ZIndex = 6;
		AddChild(SideInfoLabel);
	}

	private void CreateMoveTimer()
	{
		MoveTimer = new Timer();
		MoveTimer.WaitTime = BaseMoveInterval;
		MoveTimer.Timeout += OnMoveTimerTimeout;
		AddChild(MoveTimer);
	}

	private void CreateAudioPlayers()
	{
		MenuMusicPlayer = CreateAudioPlayer("res://Audio/menu_bgm.wav", -10f);
		GameMusicPlayer = CreateAudioPlayer("res://Audio/game_bgm.wav", -12f);
		EatSoundPlayer = CreateAudioPlayer("res://Audio/eat_food.wav", -4f);

		MenuMusicPlayer.Finished += OnMenuMusicFinished;
		GameMusicPlayer.Finished += OnGameMusicFinished;
	}

	private AudioStreamPlayer CreateAudioPlayer(string filePath, float volumeDb)
	{
		AudioStreamPlayer player = new AudioStreamPlayer();

		AudioStream stream = GD.Load<AudioStream>(filePath);

		if (stream == null)
		{
			GD.PushWarning($"Audio file not found: {filePath}");
		}

		player.Stream = stream;
		player.VolumeDb = volumeDb;

		AddChild(player);

		return player;
	}

	private void OnMenuMusicFinished()
	{
		if (State == GameState.StartScreen || State == GameState.GameOver)
		{
			if (MenuMusicPlayer.Stream != null)
			{
				MenuMusicPlayer.Play();
			}
		}
	}

	private void OnGameMusicFinished()
	{
		if (State == GameState.Playing || State == GameState.Paused)
		{
			if (GameMusicPlayer.Stream != null)
			{
				GameMusicPlayer.Play();
			}
		}
	}

	protected void ShowStartScreen()
	{
		State = GameState.StartScreen;
		MoveTimer.Stop();

		ResetCommonData();
		OnModeReset();

		ScoreLabel.Text = "";
		MessageLabel.Visible = true;
		MessageLabel.Text =
			$"{ModeTitle}\n\n" +
			StartDescription;

		PlayMenuMusic();
		QueueRedraw();
	}

	protected virtual void OnModeReset()
	{
	}

	protected void StartNewGame()
	{
		State = GameState.Playing;

		ResetCommonData();
		OnModeReset();

		Vector2I start = new Vector2I(GridWidth / 2, GridHeight / 2);

		Snake.Add(start);
		Snake.Add(new Vector2I(start.X - 1, start.Y));
		Snake.Add(new Vector2I(start.X - 2, start.Y));

		Direction = new Vector2I(1, 0);
		NextDirection = new Vector2I(1, 0);

		MoveTimer.WaitTime = GetInitialMoveInterval();

		SpawnFood(forceNormalFood: true);
		UpdateScoreLabel();

		MessageLabel.Visible = false;

		PlayGameMusic();

		MoveTimer.Start();
		QueueRedraw();
	}

	protected virtual float GetInitialMoveInterval()
	{
		return BaseMoveInterval;
	}

	private void ResetCommonData()
	{
		Snake.Clear();

		Score = 0;
		Combo = 0;
		MaxCombo = 0;
		FoodEatenCount = 0;

		ComboTimer = 0f;
		GoldenFoodTimer = 0f;

		CurrentFoodType = FoodType.Normal;
		EndReason = GameEndReason.Death;
	}

	protected void PauseGame()
	{
		if (State != GameState.Playing)
		{
			return;
		}

		State = GameState.Paused;
		MoveTimer.Stop();

		MessageLabel.Visible = true;
		MessageLabel.Text =
			"PAUSED\n\n" +
			"Press P / Esc to Resume\n\n" +
			"Press R to Restart\n" +
			"Press M to Menu";

		UpdateScoreLabel();
		QueueRedraw();
	}

	protected void ResumeGame()
	{
		if (State != GameState.Paused)
		{
			return;
		}

		State = GameState.Playing;
		MessageLabel.Visible = false;

		MoveTimer.Start();

		UpdateScoreLabel();
		QueueRedraw();
	}

	protected void EndGame(GameEndReason reason)
	{
		EndReason = reason;
		State = GameState.GameOver;
		MoveTimer.Stop();

		ScoreLabel.Text =
			$"Mode: {ModeTitle}    Final Score: {Score}";
	
		MessageLabel.Visible = true;
		MessageLabel.Text = BuildResultText();

		UpdateSideInfoLabel();

		PlayMenuMusic();
		QueueRedraw();
	}

	protected virtual string BuildResultText()
	{
		return
			"GAME OVER\n\n" +
			$"Mode: {ModeTitle}\n" +
			$"Final Score: {Score}\n" +
			$"Max Combo: {MaxCombo}\n" +
			$"Food Eaten: {FoodEatenCount}\n\n" +
			"Press R / Enter / Space to Restart\n" +
			"Press M to Menu";
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event is not InputEventKey key)
		{
			return;
		}

		if (!key.Pressed || key.Echo)
		{
			return;
		}

		if (key.Keycode == Key.M)
		{
			ReturnToMainMenu();
			return;
		}

		if (State == GameState.StartScreen)
		{
			if (IsStartKey(key.Keycode))
			{
				StartNewGame();
			}

			return;
		}

		if (State == GameState.GameOver)
		{
			if (IsStartKey(key.Keycode) || key.Keycode == Key.R)
			{
				StartNewGame();
			}

			return;
		}

		if (State == GameState.Paused)
		{
			if (IsPauseKey(key.Keycode))
			{
				ResumeGame();
			}
			else if (key.Keycode == Key.R)
			{
				StartNewGame();
			}

			return;
		}

		if (State == GameState.Playing)
		{
			if (IsPauseKey(key.Keycode))
			{
				PauseGame();
				return;
			}

			HandleMovementInput(key.Keycode);
		}
	}

	private bool IsStartKey(Key key)
	{
		return key == Key.Enter ||
			   key == Key.KpEnter ||
			   key == Key.Space;
	}

	private bool IsPauseKey(Key key)
	{
		return key == Key.P ||
			   key == Key.Escape;
	}

	private void HandleMovementInput(Key key)
	{
		Vector2I desiredDirection = NextDirection;

		switch (key)
		{
			case Key.Up:
			case Key.W:
				desiredDirection = new Vector2I(0, -1);
				break;

			case Key.Down:
			case Key.S:
				desiredDirection = new Vector2I(0, 1);
				break;

			case Key.Left:
			case Key.A:
				desiredDirection = new Vector2I(-1, 0);
				break;

			case Key.Right:
			case Key.D:
				desiredDirection = new Vector2I(1, 0);
				break;

			case Key.R:
				StartNewGame();
				return;
		}

		bool isOppositeDirection =
			desiredDirection.X + Direction.X == 0 &&
			desiredDirection.Y + Direction.Y == 0;

		if (!isOppositeDirection)
		{
			NextDirection = desiredDirection;
		}
	}

	private void OnMoveTimerTimeout()
	{
		if (State != GameState.Playing)
		{
			return;
		}

		Direction = NextDirection;

		Vector2I newHead = Snake[0] + Direction;
		bool eatsFood = newHead == Food;

		if (IsOutOfBounds(newHead) || HitsSnakeBody(newHead, eatsFood))
		{
			EndGame(GameEndReason.Death);
			return;
		}

		Snake.Insert(0, newHead);

		if (eatsFood)
		{
			HandleEatFood();

			if (State != GameState.Playing)
			{
				return;
			}
		}
		else
		{
			Snake.RemoveAt(Snake.Count - 1);
		}

		ApplyDynamicSpeed();
		UpdateScoreLabel();
		QueueRedraw();
	}

	private void HandleEatFood()
	{
		FoodEatenCount++;

		UpdateCombo();

		int baseScore = CurrentFoodType == FoodType.Golden
			? GoldenFoodBaseScore
			: NormalFoodBaseScore;

		int multiplier = GetComboMultiplier();
		int scoreGain = baseScore * multiplier;

		Score += scoreGain;

		PlayEatSound();

		OnScoreChanged(scoreGain);

		if (State != GameState.Playing)
		{
			return;
		}

		SpawnFood();
	}

	protected virtual void OnScoreChanged(int scoreGain)
	{
	}

	private void UpdateCombo()
	{
		if (ComboTimer > 0f)
		{
			Combo++;
		}
		else
		{
			Combo = 1;
		}

		ComboTimer = ComboWindowSeconds;

		if (Combo > MaxCombo)
		{
			MaxCombo = Combo;
		}
	}

	protected int GetComboMultiplier()
	{
		if (Combo >= 20)
		{
			return 4;
		}

		if (Combo >= 10)
		{
			return 3;
		}

		if (Combo >= 5)
		{
			return 2;
		}

		return 1;
	}

	private void ApplyDynamicSpeed()
	{
		int speedLevel = Score / ScorePerSpeedLevel;
		float newWaitTime = BaseMoveInterval - speedLevel * SpeedDecreasePerLevel;

		if (newWaitTime < MinMoveInterval)
		{
			newWaitTime = MinMoveInterval;
		}

		MoveTimer.WaitTime = newWaitTime;
	}

	private bool IsOutOfBounds(Vector2I cell)
	{
		return cell.X < 0 ||
			   cell.X >= GridWidth ||
			   cell.Y < 0 ||
			   cell.Y >= GridHeight;
	}

	private bool HitsSnakeBody(Vector2I cell, bool includeTail)
	{
		int checkCount = includeTail ? Snake.Count : Snake.Count - 1;

		for (int i = 0; i < checkCount; i++)
		{
			if (Snake[i] == cell)
			{
				return true;
			}
		}

		return false;
	}

	protected void SpawnFood(bool forceNormalFood = false)
	{
		if (Snake.Count >= GridWidth * GridHeight)
		{
			EndGame(GameEndReason.TargetReached);
			return;
		}

		do
		{
			int x = Rng.RandiRange(0, GridWidth - 1);
			int y = Rng.RandiRange(0, GridHeight - 1);
			Food = new Vector2I(x, y);
		}
		while (Snake.Contains(Food));

		if (forceNormalFood)
		{
			CurrentFoodType = FoodType.Normal;
			GoldenFoodTimer = 0f;
			return;
		}

		bool shouldSpawnGoldenFood = Rng.Randf() < GoldenFoodChance;

		if (shouldSpawnGoldenFood)
		{
			CurrentFoodType = FoodType.Golden;
			GoldenFoodTimer = GoldenFoodLifetime;
		}
		else
		{
			CurrentFoodType = FoodType.Normal;
			GoldenFoodTimer = 0f;
		}
	}

	protected virtual string GetModeRuleText()
	{
		return "";
	}

	protected void UpdateScoreLabel()
	{
		string goldenText = CurrentFoodType == FoodType.Golden
			? $"    Golden: {GoldenFoodTimer:0.0}s"
			: "";

		string comboText = Combo > 0
			? $"Combo: {Combo} ({ComboTimer:0.0}s)"
			: "Combo: 0";

		string ruleText = GetModeRuleText();

		ScoreLabel.Text =
			$"Mode: {ModeTitle}    Score: {Score}    {comboText}    x{GetComboMultiplier()}\n" +
			$"Speed: {MoveTimer.WaitTime:0.000}s{goldenText}{ruleText}";

		UpdateSideInfoLabel();
	}

	protected void UpdateSideInfoLabel()
	{
		if (SideInfoLabel == null)
		{
			return;
		}

		SideInfoLabel.Text = GetSidePanelText();
	}

	protected virtual string GetSidePanelText()
	{
		return
			$"{ModeTitle}\n\n" +
			"Goal\n" +
			"- Eat beans to gain score.\n" +
			"- Keep combo by eating quickly.\n" +
			"- Golden beans give bonus score.\n\n" +
			"Current Stats\n" +
			$"- Score: {Score}\n" +
			$"- Combo: {Combo}\n" +
			$"- Max Combo: {MaxCombo}\n" +
			$"- Food Eaten: {FoodEatenCount}\n\n" +
			"Controls\n" +
			"- Move: WASD / Arrow Keys\n" +
			"- Pause: P / Esc\n" +
			"- Restart: R\n" +
			"- Menu: M";
	}

	public override void _Draw()
	{
		DrawBoard();
		DrawSidePanel();

		if (State == GameState.Playing ||
			State == GameState.Paused ||
			State == GameState.GameOver)
		{
			DrawFood();
			DrawSnake();
		}

		if (State == GameState.StartScreen ||
			State == GameState.Paused ||
			State == GameState.GameOver)
		{
			DrawScreenOverlay();
		}
	}

	private void DrawBoard()
	{
		Vector2 boardSize = new Vector2(GridWidth * CellSize, GridHeight * CellSize);

		DrawRect(
			new Rect2(BoardOrigin, boardSize),
			new Color(0.08f, 0.08f, 0.08f)
		);

		for (int x = 0; x <= GridWidth; x++)
		{
			Vector2 from = BoardOrigin + new Vector2(x * CellSize, 0);
			Vector2 to = BoardOrigin + new Vector2(x * CellSize, GridHeight * CellSize);
			DrawLine(from, to, new Color(0.18f, 0.18f, 0.18f), 1);
		}

		for (int y = 0; y <= GridHeight; y++)
		{
			Vector2 from = BoardOrigin + new Vector2(0, y * CellSize);
			Vector2 to = BoardOrigin + new Vector2(GridWidth * CellSize, y * CellSize);
			DrawLine(from, to, new Color(0.18f, 0.18f, 0.18f), 1);
		}
	}

	private void DrawSidePanel()
	{
		Rect2 panelRect = new Rect2(SidePanelOrigin, SidePanelSize);

		DrawRect(
			panelRect,
			new Color(0.08f, 0.09f, 0.14f)
		);

		DrawRect(
			panelRect,
			new Color(1f, 1f, 1f, 0.55f),
			filled: false,
			width: 2f
		);

		DrawLine(
			new Vector2(SidePanelOrigin.X + 16, SidePanelOrigin.Y + 56),
			new Vector2(SidePanelOrigin.X + SidePanelSize.X - 16, SidePanelOrigin.Y + 56),
			new Color(1f, 1f, 1f, 0.18f),
			1f
		);
	}

	private void DrawSnake()
	{
		for (int i = 0; i < Snake.Count; i++)
		{
			Vector2I cell = Snake[i];
			Vector2 position = CellToPixel(cell);

			Color color = i == 0
				? new Color(0.2f, 0.9f, 0.3f)
				: new Color(0.1f, 0.6f, 0.2f);

			DrawRect(
				new Rect2(position + new Vector2(2, 2), new Vector2(CellSize - 4, CellSize - 4)),
				color
			);
		}
	}

	private void DrawFood()
	{
		Vector2 position = CellToPixel(Food);

		if (CurrentFoodType == FoodType.Golden)
		{
			DrawRect(
				new Rect2(position + new Vector2(2, 2), new Vector2(CellSize - 4, CellSize - 4)),
				new Color(1.0f, 0.78f, 0.12f)
			);

			DrawRect(
				new Rect2(position + new Vector2(7, 7), new Vector2(CellSize - 14, CellSize - 14)),
				new Color(1.0f, 1.0f, 0.35f)
			);
		}
		else
		{
			DrawRect(
				new Rect2(position + new Vector2(4, 4), new Vector2(CellSize - 8, CellSize - 8)),
				new Color(0.9f, 0.2f, 0.2f)
			);
		}
	}

	private void DrawScreenOverlay()
	{
		Vector2 boardSize = new Vector2(GridWidth * CellSize, GridHeight * CellSize);

		DrawRect(
			new Rect2(BoardOrigin, boardSize),
			new Color(0f, 0f, 0f, 0.55f)
		);
	}

	private Vector2 CellToPixel(Vector2I cell)
	{
		return BoardOrigin + new Vector2(cell.X * CellSize, cell.Y * CellSize);
	}

	private void PlayMenuMusic()
	{
		if (GameMusicPlayer.Playing)
		{
			GameMusicPlayer.Stop();
		}

		if (!MenuMusicPlayer.Playing && MenuMusicPlayer.Stream != null)
		{
			MenuMusicPlayer.Play();
		}
	}

	private void PlayGameMusic()
	{
		if (MenuMusicPlayer.Playing)
		{
			MenuMusicPlayer.Stop();
		}

		if (!GameMusicPlayer.Playing && GameMusicPlayer.Stream != null)
		{
			GameMusicPlayer.Play();
		}
	}

	protected void StopAllMusic()
	{
		MenuMusicPlayer.Stop();
		GameMusicPlayer.Stop();
	}

	private void PlayEatSound()
	{
		if (EatSoundPlayer.Stream == null)
		{
			return;
		}

		EatSoundPlayer.Stop();
		EatSoundPlayer.Play();
	}

	protected void ReturnToMainMenu()
	{
		StopAllMusic();
		GetTree().ChangeSceneToFile("res://Scenes/MainMenu.tscn");
	}
}
