using UI_Framework;

public sealed class ThrowingUnmountProbe : Component
{
    public int Unmounts;
    public override View Body() => UI.Text("throwing unmount");
    public override void OnUnmounted()
    {
        Unmounts++;
        throw new ArgumentException("unmount failure");
    }
}
