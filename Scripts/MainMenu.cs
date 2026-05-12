using Godot;
using System.Collections.Generic;

public partial class MainMenu : Node2D
{
	private class ModePortal
	{
		public string Title;
		public string Subtitle;
		public string ScenePath;
		public Rect2I Area;
		public Color Color;
	}

	private const int GridWidth = 24;
	private const int GridHeight = 16;
	private const int CellSize = 32;

	private readonly Vector2 _boardOrigin = new Vector2(36, 96);
	private readonly List<Vector2I> _menuSnake = new List<Vector2I>();
	private readonly List<ModePortal> _portals = new List<ModePortal>();

	private Label _titleLabel;
	private Label _hintLabel;
	private Label _statusLabel;

	private AudioStreamPlayer _menuMusicPlayer;

	private bool _isChangingScene = false;

	public override void _Ready()
	{
		CreateUi();
		CreatePortals();
		CreateMenuSnake();
		CreateAudio();

		QueueRedraw();
	}

	private void CreateUi()
	{
		_titleLabel = new Label();
		_titleLabel.Text = "SNAKE LAB";
		_titleLabel.Position = new Vector2(36, 18);
		_titleLabel.Size = new Vector2(760, 36);
		_titleLabel.HorizontalAlignment = HorizontalAlignment.Center;
		_titleLabel.AddThemeFontSizeOverride("font_size", 32);
		AddChild(_titleLabel);

		_hintLabel = new Label();
		_hintLabel.Text = "Move with WASD / Arrow Keys. Enter a portal to choose a mode.";
		_hintLabel.Position = new Vector2(36, 58);
		_hintLabel.Size = new Vector2(760, 28);
		_hintLabel.HorizontalAlignment = HorizontalAlignment.Center;
		_hintLabel.AddThemeFontSizeOverride("font_size", 16);
		AddChild(_hintLabel);

		_statusLabel = new Label();
		_statusLabel.Text = "";
		_statusLabel.Position = new Vector2(36, 620);
		_statusLabel.Size = new Vector2(760, 32);
		_statusLabel.HorizontalAlignment = HorizontalAlignment.Center;
		_statusLabel.AddThemeFontSizeOverride("font_size", 18);
		AddChild(_statusLabel);
	}

	private void CreatePortals()
	{
		_portals.Clear();

		_portals.Add(new ModePortal
		{
			Title = "ENDLESS",
			Subtitle = "High Score Challenge",
			ScenePath = "res://Scenes/EndlessMode.tscn",
			Area = new Rect2I(2, 3, 8, 5),
			Color = new Color(0.18f, 0.38f, 0.85f)
		});

		_portals.Add(new ModePortal
		{
			Title = "COUNTDOWN",
			Subtitle = "60 Seconds / 1-3 Stars",
			ScenePath = "res://Scenes/CountdownMode.tscn",
			Area = new Rect2I(14, 3, 8, 5),
			Color = new Color(0.85f, 0.42f, 0.15f)
		});

		_portals.Add(new ModePortal
		{
			Title = "SCORE TARGET",
			Subtitle = "Reach Target Score",
			ScenePath = "res://Scenes/ScoreTargetMode.tscn",
			Area = new Rect2I(8, 10, 8, 5),
			Color = new Color(0.22f, 0.65f, 0.35f)
		});

		foreach (ModePortal portal in _portals)
		{
			CreatePortalLabel(portal);
		}
	}

	private void CreatePortalLabel(ModePortal portal)
	{
		Label label = new Label();

		label.Text = $"{portal.Title}\n{portal.Subtitle}";
		label.Position = CellToPixel(portal.Area.Position);
		label.Size = new Vector2(
			portal.Area.Size.X * CellSize,
			portal.Area.Size.Y * CellSize
		);

		label.HorizontalAlignment = HorizontalAlignment.Center;
		label.VerticalAlignment = VerticalAlignment.Center;
		label.AddThemeFontSizeOverride("font_size", 19);
		label.ZIndex = 5;

		AddChild(label);
	}

	private void CreateMenuSnake()
	{
		_menuSnake.Clear();

		Vector2I start = new Vector2I(GridWidth / 2, GridHeight / 2);

		_menuSnake.Add(start);
		_menuSnake.Add(new Vector2I(start.X - 1, start.Y));
		_menuSnake.Add(new Vector2I(start.X - 2, start.Y));
	}

	private void CreateAudio()
	{
		_menuMusicPlayer = new AudioStreamPlayer();
		AddChild(_menuMusicPlayer);

		string menuMusicPath = "res://Audio/menu_bgm.wav";

		if (ResourceLoader.Exists(menuMusicPath))
		{
			_menuMusicPlayer.Stream = GD.Load<AudioStream>(menuMusicPath);
			_menuMusicPlayer.VolumeDb = -10f;
			_menuMusicPlayer.Finished += OnMenuMusicFinished;
			_menuMusicPlayer.Play();
		}
	}

	private void OnMenuMusicFinished()
	{
		if (_menuMusicPlayer.Stream != null)
		{
			_menuMusicPlayer.Play();
		}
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

		Vector2I direction = Vector2I.Zero;

		switch (key.Keycode)
		{
			case Key.Up:
			case Key.W:
				direction = new Vector2I(0, -1);
				break;

			case Key.Down:
			case Key.S:
				direction = new Vector2I(0, 1);
				break;

			case Key.Left:
			case Key.A:
				direction = new Vector2I(-1, 0);
				break;

			case Key.Right:
			case Key.D:
				direction = new Vector2I(1, 0);
				break;

			case Key.R:
				CreateMenuSnake();
				_statusLabel.Text = "Menu snake reset.";
				QueueRedraw();
				return;
		}

		if (direction != Vector2I.Zero)
		{
			MoveMenuSnake(direction);
		}
	}

	private void MoveMenuSnake(Vector2I direction)
	{
		Vector2I newHead = _menuSnake[0] + direction;

		if (IsOutOfBounds(newHead))
		{
			_statusLabel.Text = "Wall blocked.";
			return;
		}

		_menuSnake.Insert(0, newHead);

		while (_menuSnake.Count > 4)
		{
			_menuSnake.RemoveAt(_menuSnake.Count - 1);
		}

		CheckPortalCollision(newHead);

		QueueRedraw();
	}

	private void CheckPortalCollision(Vector2I headCell)
	{
		foreach (ModePortal portal in _portals)
		{
			if (ContainsCell(portal.Area, headCell))
			{
				EnterPortal(portal);
				return;
			}
		}

		_statusLabel.Text = "";
	}

	private void EnterPortal(ModePortal portal)
	{
		if (_isChangingScene)
		{
			return;
		}

		_isChangingScene = true;

		GD.Print($"Trying to enter portal: {portal.Title}");
		GD.Print($"Target scene path: {portal.ScenePath}");

		_statusLabel.Text = $"Entering {portal.Title}...";

		if (_menuMusicPlayer != null && _menuMusicPlayer.Playing)
		{
			_menuMusicPlayer.Stop();
		}

		if (!ResourceLoader.Exists(portal.ScenePath))
		{
			_statusLabel.Text = $"Scene not found: {portal.ScenePath}";
			GD.PrintErr($"Scene not found: {portal.ScenePath}");

			_isChangingScene = false;

			if (_menuMusicPlayer != null && _menuMusicPlayer.Stream != null)
			{
				_menuMusicPlayer.Play();
			}

			return;
		}

		GD.Print($"Scene exists. Changing scene now: {portal.ScenePath}");

		Error error = GetTree().ChangeSceneToFile(portal.ScenePath);

		GD.Print($"ChangeSceneToFile result: {error}");

		if (error != Error.Ok)
		{
			_statusLabel.Text = $"Failed to enter scene: {portal.ScenePath}";
			GD.PrintErr($"Failed to change scene. Path: {portal.ScenePath}, Error: {error}");

			_isChangingScene = false;

			if (_menuMusicPlayer != null && _menuMusicPlayer.Stream != null)
			{
				_menuMusicPlayer.Play();
			}
		}
	}

	private bool ContainsCell(Rect2I rect, Vector2I cell)
	{
		return cell.X >= rect.Position.X &&
			   cell.X < rect.Position.X + rect.Size.X &&
			   cell.Y >= rect.Position.Y &&
			   cell.Y < rect.Position.Y + rect.Size.Y;
	}

	private bool IsOutOfBounds(Vector2I cell)
	{
		return cell.X < 0 ||
			   cell.X >= GridWidth ||
			   cell.Y < 0 ||
			   cell.Y >= GridHeight;
	}

	public override void _Draw()
	{
		DrawBoard();
		DrawPortals();
		DrawMenuSnake();
	}

	private void DrawBoard()
	{
		Vector2 boardSize = new Vector2(GridWidth * CellSize, GridHeight * CellSize);

		DrawRect(
			new Rect2(_boardOrigin, boardSize),
			new Color(0.07f, 0.07f, 0.08f)
		);

		for (int x = 0; x <= GridWidth; x++)
		{
			Vector2 from = _boardOrigin + new Vector2(x * CellSize, 0);
			Vector2 to = _boardOrigin + new Vector2(x * CellSize, GridHeight * CellSize);
			DrawLine(from, to, new Color(0.16f, 0.16f, 0.18f), 1);
		}

		for (int y = 0; y <= GridHeight; y++)
		{
			Vector2 from = _boardOrigin + new Vector2(0, y * CellSize);
			Vector2 to = _boardOrigin + new Vector2(GridWidth * CellSize, y * CellSize);
			DrawLine(from, to, new Color(0.16f, 0.16f, 0.18f), 1);
		}
	}

	private void DrawPortals()
	{
		foreach (ModePortal portal in _portals)
		{
			Rect2 portalRect = CellAreaToRect(portal.Area);

			DrawRect(
				portalRect,
				new Color(portal.Color.R, portal.Color.G, portal.Color.B, 0.72f)
			);

			DrawRect(
				portalRect,
				new Color(1f, 1f, 1f, 0.85f),
				filled: false,
				width: 3f
			);
		}
	}

	private void DrawMenuSnake()
	{
		for (int i = 0; i < _menuSnake.Count; i++)
		{
			Vector2I cell = _menuSnake[i];
			Vector2 position = CellToPixel(cell);

			Color color = i == 0
				? new Color(0.25f, 1.0f, 0.35f)
				: new Color(0.1f, 0.65f, 0.25f);

			DrawRect(
				new Rect2(
					position + new Vector2(3, 3),
					new Vector2(CellSize - 6, CellSize - 6)
				),
				color
			);
		}

		DrawRect(
			new Rect2(
				CellToPixel(_menuSnake[0]) + new Vector2(8, 8),
				new Vector2(CellSize - 16, CellSize - 16)
			),
			new Color(0.85f, 1.0f, 0.85f)
		);
	}

	private Rect2 CellAreaToRect(Rect2I area)
	{
		return new Rect2(
			CellToPixel(area.Position),
			new Vector2(area.Size.X * CellSize, area.Size.Y * CellSize)
		);
	}

	private Vector2 CellToPixel(Vector2I cell)
	{
		return _boardOrigin + new Vector2(cell.X * CellSize, cell.Y * CellSize);
	}
}
