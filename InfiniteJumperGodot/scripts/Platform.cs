using Godot;

public class Platform : StaticBody2D
{
    [Export] public Vector2 Size = new Vector2(192, 32);

    public override void _Ready()
    {
        GetNode<CollisionShape2D>("CollisionShape2D").Shape = new RectangleShape2D { Extents = Size / 2 };
        var texture = GetNode<TextureRect>("TextureRect");
        texture.RectSize = Size;
        texture.RectPosition = -Size / 2;
    }
}
