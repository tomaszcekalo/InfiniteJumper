using Godot;
using System.Collections.Generic;

public class Main : Node2D
{
	[Export] public PackedScene PlatformScene;
	[Export] public int PlatformCount = 9;
	[Export] public float PlatformSpacing = 251;
	[Export] public float PlatformOffset = 800;
	[Export] public float PlatformY = 512;
	[Export] public float FadeDuration = 2f;

	private static readonly Vector2 CoinOffset = new Vector2(-32, -32);
	private static readonly Vector2 BearOffset = new Vector2(-32, -48);

	private readonly List<Platform> _platforms = new List<Platform>();
	private Vector2 _lastPlatformPosition;
	private int _platformsPassed;
	private int _coins;
	private bool _playing;
	private bool _losing;

	private Node2D _world;
	private Player _player;
	private Coin _coin;
	private Bear _bear;
	private CameraFollow _camera;
	private ParallaxBackground _background;
	private Label _hud;
	private ColorRect _fade;
	private Label _startLabel;
	private Button _fullscreenButton;
	private Tween _fadeTween;
	private AudioStreamPlayer _music;
	private AudioStreamPlayer _startMusic;
	private AudioStreamPlayer _dieSound;
	private AudioStreamPlayer _coinSound;

	public override void _Ready()
	{
		_world = GetNode<Node2D>("World");
		_player = GetNode<Player>("World/Player");
		_coin = GetNode<Coin>("World/Coin");
		_bear = GetNode<Bear>("World/Bear");
		_camera = GetNode<CameraFollow>("Camera");
		_background = GetNode<ParallaxBackground>("Background");
		_hud = GetNode<Label>("Hud/HudLabel");
		_fade = GetNode<ColorRect>("Hud/Fade");
		_startLabel = GetNode<Label>("Hud/StartLabel");
		_fadeTween = GetNode<Tween>("FadeTween");
		_fullscreenButton = GetNode<Button>("Hud/FullscreenButton");
		_fullscreenButton.Visible = FullscreenSupported();
		Player.IgnoreArea = _fullscreenButton;
		_music = GetNode<AudioStreamPlayer>("Music");
		_startMusic = GetNode<AudioStreamPlayer>("StartMusic");
		_dieSound = GetNode<AudioStreamPlayer>("DieSound");
		_coinSound = GetNode<AudioStreamPlayer>("CoinSound");

		for (int i = 0; i < PlatformCount; i++)
		{
			var platform = (Platform)PlatformScene.Instance();
			_world.AddChild(platform);
			_platforms.Add(platform);
		}

		_player.Connect(nameof(Player.Fell), this, nameof(Lose));
		_bear.Connect(nameof(Bear.PlayerTouched), this, nameof(Lose));
		_coin.Connect(nameof(Coin.Collected), this, nameof(OnCoinCollected));
		_fadeTween.Connect("tween_all_completed", this, nameof(ResetGame));
		_music.Connect("finished", this, nameof(OnMusicFinished));
		_startMusic.Connect("finished", this, nameof(OnStartMusicFinished));

		ResetGame();
	}

	private static bool FullscreenSupported()
	{
		if (!OS.HasFeature("JavaScript"))
		{
			return false;
		}
		var result = JavaScript.Eval("!!(document.fullscreenEnabled || document.webkitFullscreenEnabled)");
		return result is bool b && b;
	}

	public override void _Input(InputEvent e)
	{
		if (_fullscreenButton.Visible && Player.IsPointerPress(e, out var pos)
			&& _fullscreenButton.GetGlobalRect().HasPoint(pos))
		{
			OS.WindowFullscreen = !OS.WindowFullscreen;
			GetTree().SetInputAsHandled();
			return;
		}

		if (!_playing && Player.IsJumpPress(e))
		{
			StartGame();
		}
	}

	public override void _Process(float delta)
	{
		if (Input.IsActionJustPressed("ui_cancel"))
		{
			GetTree().Quit();
		}

		RecyclePlatforms();

		if (_playing)
		{
			var time = System.TimeSpan.FromMilliseconds(OS.GetTicksMsec());
			_hud.Text = $"Platforms: {_platformsPassed}\nCoins: {_coins}\nTimer: {time.Hours:00}:{time.Minutes:00}:{time.Seconds:00}.{time.Milliseconds:000}";
		}
	}

	private void OnMusicFinished()
	{
		if (_playing)
		{
			_music.Play();
		}
	}

	private void OnStartMusicFinished()
	{
		if (!_playing)
		{
			_startMusic.Play();
		}
	}

	private void StartGame()
	{
		_playing = true;
		_player.Running = true;
		_player.CanJump = true;
		_startMusic.Stop();
		_music.Play();
		UpdateVisibility();
	}

	private void Lose()
	{
		if (_losing)
		{
			return;
		}
		_losing = true;
		_player.CanJump = false;
		_dieSound.Play();
		_fadeTween.InterpolateProperty(_fade, "modulate:a", 1f, 0f, FadeDuration);
		_fadeTween.Start();
	}

	private void OnCoinCollected()
	{
		_coins++;
		_coin.SetDeferred("position", _lastPlatformPosition + CoinOffset);
		_coinSound.Play();
	}

	private void RecyclePlatforms()
	{
		float cameraX = _camera.Position.x;
		foreach (var platform in _platforms)
		{
			if (platform.Position.x + platform.Size.x / 2 >= cameraX)
			{
				continue;
			}

			platform.Position = _lastPlatformPosition + new Vector2(PlatformSpacing, 0);
			_lastPlatformPosition = platform.Position;
			_platformsPassed++;

			if (_coin.Position.x < cameraX)
			{
				_coin.Position = platform.Position + CoinOffset;
			}
			if (_bear.Position.x < cameraX)
			{
				_bear.Position = platform.Position + BearOffset;
			}
		}
	}

	private void ResetGame()
	{
		_playing = false;
		_losing = false;
		_fadeTween.StopAll();
		_fade.Modulate = new Color(1, 1, 1, 0);

		_player.Running = false;
		_player.CanJump = false;
		_player.Reset();
		_camera.Reset();

		for (int i = 0; i < _platforms.Count; i++)
		{
			_platforms[i].Position = new Vector2(PlatformOffset + i * PlatformSpacing, PlatformY);
		}
		_lastPlatformPosition = _platforms[_platforms.Count - 1].Position;

		_coin.Position = new Vector2(-160, -160);
		_bear.Reset(new Vector2(1320, 220));
		_coins = 0;
		_platformsPassed = 0;

		_music.Stop();
		_startMusic.Play();
		UpdateVisibility();
	}

	private void UpdateVisibility()
	{
		_world.Visible = _playing;
		_background.Visible = _playing;
		_hud.Visible = _playing;
		_fade.Visible = _playing;
		_startLabel.Visible = !_playing;
	}
}
