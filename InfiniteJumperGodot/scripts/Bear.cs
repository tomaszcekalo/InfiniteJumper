using Godot;

public class Bear : KinematicBody2D
{
    [Signal] public delegate void PlayerTouched();

    private Vector2 _velocity;
    private float _gravity;

    public override void _Ready()
    {
        _gravity = System.Convert.ToSingle(ProjectSettings.GetSetting("physics/2d/default_gravity"));
        GetNode<Area2D>("HitBox").Connect("body_entered", this, nameof(OnBodyEntered));
    }

    public void Reset(Vector2 position)
    {
        Position = position;
        _velocity = new Vector2(0, 16);
    }

    public override void _PhysicsProcess(float delta)
    {
        _velocity.y += _gravity * delta;
        _velocity = MoveAndSlide(_velocity, Vector2.Up);
    }

    private void OnBodyEntered(Node body)
    {
        if (body is Player)
        {
            EmitSignal(nameof(PlayerTouched));
        }
    }
}
