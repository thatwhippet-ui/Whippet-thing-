using UnityEngine;

/// <summary>
/// Basic planted-foot stabilizer.
/// Assign source foot bones from a Meta Movement retargeted skeleton and
/// separate target transforms used by the OSC sender.
/// This is a starting filter, not a replacement for a full-body IK solver.
/// </summary>
public class FootPlantLock : MonoBehaviour
{
    [System.Serializable]
    public class Foot
    {
        public string label = "Left";
        public Transform source;
        public Transform trackerTarget;
        [HideInInspector] public bool locked;
        [HideInInspector] public Vector3 plantedLocalPosition;
        [HideInInspector] public Quaternion plantedLocalRotation;
        [HideInInspector] public Vector3 previousLocalPosition;
        [HideInInspector] public float stillTime;
    }

    [Header("Tracking space (usually OVRCameraRig TrackingSpace)")]
    public Transform trackingSpace;

    [Header("Foot sources and OSC target transforms")]
    public Foot left = new Foot { label = "Left" };
    public Foot right = new Foot { label = "Right" };

    [Header("Plant detection")]
    [Tooltip("A foot moving slower than this is considered still (metres/second).")]
    [Range(0.005f, 0.25f)] public float stillSpeed = 0.045f;
    [Tooltip("How long the foot must be still before it plants.")]
    [Range(0.05f, 1f)] public float plantDelay = 0.18f;
    [Tooltip("Foot movement above this speed releases the plant.")]
    [Range(0.05f, 1f)] public float releaseSpeed = 0.16f;
    [Tooltip("How quickly an unplanted tracker follows the estimated foot.")]
    [Range(1f, 30f)] public float followSharpness = 14f;

    private void Start()
    {
        if (trackingSpace == null) trackingSpace = transform;
        InitializeFoot(left);
        InitializeFoot(right);
    }

    private void InitializeFoot(Foot foot)
    {
        if (foot.source == null || foot.trackerTarget == null || trackingSpace == null) return;
        Vector3 p = trackingSpace.InverseTransformPoint(foot.source.position);
        foot.previousLocalPosition = p;
        foot.trackerTarget.SetPositionAndRotation(foot.source.position, foot.source.rotation);
    }

    private void LateUpdate()
    {
        UpdateFoot(left);
        UpdateFoot(right);
    }

    private void UpdateFoot(Foot foot)
    {
        if (trackingSpace == null || foot.source == null || foot.trackerTarget == null) return;

        Vector3 sourceLocal = trackingSpace.InverseTransformPoint(foot.source.position);
        float dt = Mathf.Max(Time.deltaTime, 0.0001f);
        float speed = Vector3.Distance(sourceLocal, foot.previousLocalPosition) / dt;
        foot.previousLocalPosition = sourceLocal;

        if (!foot.locked)
        {
            foot.stillTime = speed <= stillSpeed ? foot.stillTime + dt : 0f;
            if (foot.stillTime >= plantDelay)
            {
                foot.locked = true;
                foot.plantedLocalPosition = sourceLocal;
                foot.plantedLocalRotation =
                    Quaternion.Inverse(trackingSpace.rotation) * foot.source.rotation;
            }
        }
        else if (speed >= releaseSpeed)
        {
            foot.locked = false;
            foot.stillTime = 0f;
        }

        if (foot.locked)
        {
            Vector3 worldPosition = trackingSpace.TransformPoint(foot.plantedLocalPosition);
            Quaternion worldRotation = trackingSpace.rotation * foot.plantedLocalRotation;
            foot.trackerTarget.SetPositionAndRotation(worldPosition, worldRotation);
        }
        else
        {
            float blend = 1f - Mathf.Exp(-followSharpness * dt);
            foot.trackerTarget.position =
                Vector3.Lerp(foot.trackerTarget.position, foot.source.position, blend);
            foot.trackerTarget.rotation =
                Quaternion.Slerp(foot.trackerTarget.rotation, foot.source.rotation, blend);
        }
    }

    public void ReleaseAll()
    {
        Release(left);
        Release(right);
    }

    private void Release(Foot foot)
    {
        foot.locked = false;
        foot.stillTime = 0f;
    }
}
