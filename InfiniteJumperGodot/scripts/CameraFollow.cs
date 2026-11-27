using Godot;

public class CameraFollow : Camera2D
{
    [Export] public NodePath Target;
    [Export] public float FollowSpeed = 1f;

    private Node2D _target;

    public override void _Ready()
    {
        _target = GetNode<Node2D>(Target);
    }

    public override void _Process(float delta)
    {
        Position = new Vector2(Position.x + (_target.Position.x - Position.x) * FollowSpeed * delta, 0);
    }

    public void Reset()
    {
        Position = Vector2.Zero;
    }
}
