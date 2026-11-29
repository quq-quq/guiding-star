using ShadowTan.Core.Data;
using UnityEngine;

namespace ShadowTan.UI
{
    [CreateAssetMenu(menuName = "ShadowTan/UI/Menu Backdrop", fileName = "MenuBackdrop")]
    public sealed class MenuBackdropConfig : ScriptableObject
    {
        [Header("Камера; значения арт-превью")]
        [Tbd] public Vector3 cameraPosition = new Vector3(0, 0.4f, -17f);
        [Tbd] public Vector3 cameraTarget = new Vector3(0, 0, 0);
        [Tbd] public float fieldOfView = 43f;
        [Tbd] public float farClip = 160f;
        [Tbd, Tooltip("Длительность полного облёта, секунды")] public float orbitSeconds = 420f;
        [Tbd] public Color background = new Color(0.008f, 0.014f, 0.031f);

        [Header("Небесная сфера")]
        [Tbd] public Vector3 sphereCenter = new Vector3(4.1f, 0, 3f);
        [Tbd] public float sphereRadius = 4.2f;
        [Tbd] public float ringThickness = 0.035f;
        [Tbd] public int ringSegments = 192;
        [Tbd] public int tubeSegments = 6;
        [Tbd] public Vector3[] ringAngles =
        {
            new Vector3(0, 0, 18), new Vector3(68, 16, -28),
            new Vector3(12, 72, 14), new Vector3(38, -32, 72)
        };
        [Tbd] public Color bronze = new Color(0.52f, 0.40f, 0.23f);
        [Tbd] public Color starlight = new Color(0.62f, 0.65f, 0.73f);
        [Tbd] public Color poleLight = new Color(0.80f, 0.69f, 0.45f);
        [Tbd] public float poleSize = 0.075f;
        [Tbd] public int ticks = 72;
        [Tbd] public float tickLength = 0.10f;
        [Tbd] public float tickWidth = 0.008f;

        [Header("Объёмное звёздное поле")]
        [Tbd] public int randomSeed = 42;
        [Tbd] public int starCount = 650;
        [Tbd] public Vector3 starBounds = new Vector3(40, 28, 40);
        [Tbd] public Vector3 starCenter = Vector3.zero;
        [Tbd] public Vector2 starSize = new Vector2(0.009f, 0.036f);

        [Header("Постобработка HDRP")]
        [Tbd] public float exposure = 0f;
        [Tbd] public float vignetteIntensity = 0.35f;
        [Tbd] public float bloomIntensity = 0.15f;
        [Tbd] public float nearFocusStart = 1f;
        [Tbd] public float nearFocusEnd = 7f;
        [Tbd] public float farFocusStart = 27f;
        [Tbd] public float farFocusEnd = 85f;
        [Tbd] public Color lightColor = new Color(0.75f, 0.80f, 1f);
        [Tbd] public float lightIntensity = 0.5f;
        [Tbd] public Vector3 lightRotation = new Vector3(35, -25, 0);
    }
}
