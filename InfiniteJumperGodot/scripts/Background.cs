using Godot;

public class Background : ParallaxBackground
{
    [Export] public float CloudSpeed = 20;
    [Export] public float MountainSpeed = 40;

    private ParallaxLayer _clouds;
    private ParallaxLayer _mountains;

    public override void _Ready()
    {
        _clouds = GetNode<ParallaxLayer>("Clouds");
        _mountains = GetNode<ParallaxLayer>("Mountains");
    }

    public override void _Process(float delta)
    {
        _clouds.MotionOffset -= new Vector2(CloudSpeed * delta, 0);
        _mountains.MotionOffset -= new Vector2(MountainSpeed * delta, 0);
    }
}
