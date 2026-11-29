using Godot;

public class Player : KinematicBody2D
{
    [Signal] public delegate void Fell();

    [Export] public float RunSpeed = 176;
    [Export] public float JumpSpeed = -256;
    [Export] public float JumpCutSpeed = -140;
    [Export] public float CoyoteTime = 0.1f;
    [Export] public float JumpBufferTime = 0.12f;
    [Export] public float JumpBufferDistance = 24;
    [Export] public int LedgeTolerance = 12;
    [Export] public float FallLimit = 750;

    public bool Running;
    public bool CanJump;

    private Vector2 _velocity;
    private bool _hasDoubleJumped = true;
    private float _coyoteTimer;
    private float _jumpBuffer;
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
        _coyoteTimer = 0;
        _jumpBuffer = 0;
        _spin.StopAll();
        _sprite.Rotation = 0;
    }

    private bool _jumpQueued;
    private bool _jumpHeld;

    public static Control IgnoreArea;

    public static bool IsPointerPress(InputEvent e, out Vector2 position)
    {
        position = Vector2.Zero;
        if (e is InputEventScreenTouch t && t.Pressed)
        {
            position = t.Position;
            return true;
        }
        if (e is InputEventMouseButton m && m.Pressed && m.ButtonIndex == (int)ButtonList.Left)
        {
            position = m.Position;
            return true;
        }
        return false;
    }

    public static bool IsJumpPress(InputEvent e)
    {
        if (IsPointerPress(e, out var pos))
        {
            if (IgnoreArea != null && IgnoreArea.IsVisibleInTree() && IgnoreArea.GetGlobalRect().HasPoint(pos))
            {
                return false;
            }
            return e is InputEventScreenTouch || e.IsActionPressed("jump");
        }
        return e.IsActionPressed("jump");
    }

    public override void _Input(InputEvent e)
    {
        if (IsJumpPress(e))
        {
            _jumpQueued = true;
            _jumpHeld = true;
        }
        else if (e.IsActionReleased("jump") || (e is InputEventScreenTouch t && !t.Pressed))
        {
            _jumpHeld = false;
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
        else if (CanJump)
        {
            if (IsOnFloor())
            {
                _coyoteTimer = CoyoteTime;
            }
            else
            {
                _coyoteTimer -= delta;
            }

            bool canGroundJump = _coyoteTimer > 0;
            if (jumpPressed)
            {
                if (canGroundJump)
                {
                    GroundJump();
                }
                else if (_hasDoubleJumped || IsNearGround())
                {
                    _jumpBuffer = JumpBufferTime;
                }
                else
                {
                    Jump();
                    _hasDoubleJumped = true;
                    Spin();
                }
            }
            else if (_jumpBuffer > 0 && canGroundJump)
            {
                GroundJump();
            }
        }
        _jumpBuffer = Mathf.Max(0, _jumpBuffer - delta);

        _velocity.x = Running ? RunSpeed : 0;
        if (!_jumpHeld && _velocity.y < JumpCutSpeed)
        {
            _velocity.y = JumpCutSpeed;
        }

        _velocity.y += _gravity * delta;
        _velocity = MoveAndSlide(_velocity, Vector2.Up);
        CorrectLedge(delta);
    }

    private void GroundJump()
    {
        Jump();
        _hasDoubleJumped = false;
        _coyoteTimer = 0;
        _jumpBuffer = 0;
    }

    private bool IsNearGround()
    {
        return _velocity.y > 0 && TestMove(GlobalTransform, new Vector2(0, JumpBufferDistance));
    }

    private void CorrectLedge(float delta)
    {
        if (!Running || _velocity.y < 0 || IsOnFloor() || !IsOnWall())
        {
            return;
        }

        var forward = new Vector2(RunSpeed * delta * 2, 0);
        for (int lift = 1; lift <= LedgeTolerance; lift++)
        {
            var raised = GlobalTransform.Translated(new Vector2(0, -lift));
            if (!TestMove(raised, forward))
            {
                GlobalPosition += new Vector2(0, -lift);
                _velocity.y = 0;
                return;
            }
        }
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
