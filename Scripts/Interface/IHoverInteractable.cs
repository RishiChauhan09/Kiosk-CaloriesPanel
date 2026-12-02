using System.Collections;

public interface IHoverInteractable
{
    public bool IsHovering { get; set; }
    public float progressingTime { get; set; }
    void OnHoverEnter();
    void OnHoverExit();
    void OnHoverProgress(float normalizedProgress); // 0 to 1, for optional fill/feedback UI
    void OnHoverActivated();             // fires once dwell time completes (or grab, if you route it here too)
    public IEnumerator HoverEffect();
}