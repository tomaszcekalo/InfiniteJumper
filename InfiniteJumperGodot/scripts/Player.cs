using Godot;

public class Player : KinematicBody2D
{
    [Signal] public delegate void Fell();

    [Export] public float RunSpeed = 176;
    [Export] public float JumpSpeed = -256;
    [Export] public float FallLimit = 750;

    public bool Running;
    public bool CanJump;

    private Vector2 _velocity;
    private bool _hasDoubleJumped = true;
    private float _gravity;
    private AnimatedSprite _sprite;
    private Tween _spin;
    private AudioStreamPlayer _jumpSound;

    public override void _Ready()
    {
        _gravity = System.Convert.ToSingle(ProjectSettings.GetSetting("physics/2d/default_gravity"));
        _sprite = GetNode<AnimatedSprite>("AnimatedSprite");
        _spin = GetNode<Tween>("Spin");
        _jumpSound = GetNode<AudioStreamPlayer>("JumpSound");
    }

    public void Reset()
    {
        Position = Vector2.Zero;
        _velocity = Vector2.Zero;
        _hasDoubleJumped = true;
        _spin.StopAll();
        _sprite.Rotation = 0;
    }

    private bool _jumpQueued;

    public static bool IsJumpPress(InputEvent e)
    {
        return e.IsActionPressed("jump") || (e is InputEventScreenTouch t && t.Pressed);
    }

    public override void _Input(InputEvent e)
    {
        if (IsJumpPress(e))
        {
            _jumpQueued = true;
        }
    }

    public override void _PhysicsProcess(float delta)
    {
        bool jumpPressed = _jumpQueued || Input.IsActionJustPressed("jump");
        _jumpQueued = false;

        if (Position.y > FallLimit && CanJump)
        {
            CanJump = false;
            EmitSignal(nameof(Fell));
        }
        else if (CanJump && jumpPressed)
        {
            if (IsOnFloor())
            {
                Jump();
                _hasDoubleJumped = false;
            }
            else if (!_hasDoubleJumped)
            {
                Jump();
                _hasDoubleJumped = true;
                Spin();
            }
        }

        _velocity.x = Running ? RunSpeed : 0;
        _velocity.y += _gravity * delta;
        _velocity = MoveAndSlide(_velocity, Vector2.Up);
    }

    private void Jump()
    {
        _velocity.y = JumpSpeed;
        _jumpSound.Play();
    }

    private void Spin()
    {
        _spin.InterpolateProperty(_sprite, "rotation", 0f, Mathf.Tau, 1f);
        _spin.Start();
    }
}
