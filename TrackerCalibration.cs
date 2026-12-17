using UnityEngine;

/// <summary>
/// Simple height and yaw calibration helper.
/// Call Calibrate() from a UI button after the user stands neutrally.
/// </summary>
public class TrackerCalibration : MonoBehaviour
{
    public Transform trackingSpace;
    public Transform head;
    public Transform hip;
    public Transform leftFoot;
    public Transform rightFoot;

    [Min(0.8f)] public float userHeightMeters = 1.70f;
    public float hipHeightOffset = 0f;

    public void Calibrate()
    {
        if (trackingSpace == null || head == null) return;

        // Keep the current tracking origin, but record a simple height reference.
        userHeightMeters = Mathf.Clamp(head.position.y, 0.8f, 2.3f);
        if (hip != null)
            hipHeightOffset = hip.position.y - (userHeightMeters * 0.53f);

        Debug.Log("QuestLegTracker calibration recorded. Estimated height: " +
                  userHeightMeters.ToString("F2") + " m");
    }

    public void ResetCalibration()
    {
        hipHeightOffset = 0f;
        Debug.Log("QuestLegTracker calibration reset.");
    }
}
