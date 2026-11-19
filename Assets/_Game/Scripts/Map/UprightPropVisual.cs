using UnityEngine;

/// <summary>
/// Keeps a 2D prop visual upright (Z-rotation 0) even when the parent room rotates.
/// Solves the issue where 2.5D/top-down pixel art sprites look inverted or sideways
/// when a room tile rotates during placement.
/// </summary>
[ExecuteAlways]
public class UprightPropVisual : MonoBehaviour
{
    [SerializeField] private bool lockWorldUpright = true;

    public bool LockWorldUpright
    {
        get => lockWorldUpright;
        set => lockWorldUpright = value;
    }

    private void LateUpdate()
    {
        if (lockWorldUpright)
        {
            AlignUpright();
        }
    }

    /// <summary>
    /// Instantly aligns this visual transform upright in world space (Euler Z = 0).
    /// </summary>
    public void AlignUpright()
    {
        Vector3 currentEuler = transform.eulerAngles;
        if (Mathf.Abs(Mathf.DeltaAngle(0f, currentEuler.z)) > 0.001f)
        {
            transform.eulerAngles = new Vector3(currentEuler.x, currentEuler.y, 0f);
        }
    }
}
